#!/usr/bin/env python3
"""CLI contracts using synthetic metrics only; no Unity or device access."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

SCRIPT = Path(__file__).resolve().parents[1] / "metrics-summary.py"


def event(kind, payload, second=0, build="test-build"):
    return {"ts": f"2026-11-21T12:00:{second:02d}.0000000Z", "kind": kind,
            "build": build, "payload": json.dumps(payload), "metricsValid": False}


class MetricsSummaryTests(unittest.TestCase):
    def run_summary(self, files):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            for name, rows in files.items():
                path = root / name
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(rows if isinstance(rows, str) else
                                "".join(json.dumps(row) + "\n" for row in rows))
            def hashes():
                return {str(p.relative_to(root)): hashlib.sha256(p.read_bytes()).hexdigest()
                        for p in root.rglob("*") if p.is_file()}
            before = hashes()
            result = subprocess.run([sys.executable, str(SCRIPT), str(root)],
                                    capture_output=True, text=True)
            self.assertEqual(before, hashes(), "backup bytes or file set changed")
            return result

    def test_recorded_values_and_exact_joins(self):
        rows = [event("match-start", {"matchId": "m1"}),
                event("shot-opportunity-order", {"launchId": 1, "attemptId": "a", "opportunity": "Volley"}),
                event("shot", {"LaunchId": 1, "AttemptId": "a", "ContactStep": 5,
                               "Applied": True, "Result": "Perfect", "Reason": "applied"}),
                event("fatigue", {"human": {"Minimum": 60, "End": 65, "AfterRecovery": 70},
                                  "rival": {"Minimum": 80, "End": 85, "AfterRecovery": 90}}),
                event("rally-point", {"winner": "Human", "server": "Rival", "causal": [
                    {"player": "Human", "launchId": 1, "attemptId": "a", "contactStep": 5}]}),
                event("match-end", {"matchId": "m1", "durationSeconds": 12.25,
                                    "result": "win", "abandoned": False}, 20)]
        result = self.run_summary({"metrics-one.jsonl": rows})
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("Inicios de partido: 1; cierres normales: 1; abandonos: 0; sin cierre: 0", result.stdout)
        self.assertIn("12.25 s", result.stdout)
        self.assertIn("Perfectos: 100.00 % (1/1", result.stdout)
        self.assertIn("Voleas humanas: 100.00 % (1/1", result.stdout)
        self.assertIn("1:H", result.stdout)
        self.assertIn("Perfect=1", result.stdout)
        self.assertIn("Aplicación: aplicado=1", result.stdout)
        self.assertIn("60.00", result.stdout)
        self.assertIn("metricsValid=false: 6", result.stdout)

    def test_missing_values_are_not_inferred_and_files_are_isolated(self):
        result = self.run_summary({
            "metrics-a.jsonl": [event("match-start", {"matchId": "m"}),
                                event("shot-opportunity-order", {"launchId": 1, "attemptId": "a", "opportunity": "Volley"})],
            "metrics-b.jsonl": [event("shot", {"LaunchId": 1, "AttemptId": "a", "ContactStep": 5,
                                              "Applied": True, "Result": "Valid", "Reason": "applied"}),
                                event("rally-point", {"winner": "Rival", "server": "Rival", "causal": []}, 30)]})
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("sin cierre: 1", result.stdout)
        self.assertIn("Voleas humanas: no registrado", result.stdout)
        self.assertIn("Duración: no registrado", result.stdout)
        self.assertIn("Energía: no registrado", result.stdout)
        self.assertIn("Repeticiones: no registrado.", result.stdout)
        self.assertIn("Sin traza de devolución: 1", result.stdout)
        self.assertIn("sin modalidad registrada: 1/1", result.stdout)

    def test_unity_seven_digit_timestamps_remain_exact_in_report(self):
        first = event("launch", {})
        first["ts"] = "2026-11-21T12:00:00.1234567Z"
        last = event("launch", {})
        last["ts"] = "2026-11-21T12:00:00.1234569Z"
        result = self.run_summary({"metrics-a.jsonl": [first, last]})
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn(first["ts"] + " — " + last["ts"], result.stdout)

    def test_denominators_exclude_failures_and_show_missing_modes(self):
        rows = [event("shot-opportunity-order", {"launchId": 1, "attemptId": "a", "opportunity": "Volley"}),
                event("shot", {"LaunchId": 1, "AttemptId": "a", "ContactStep": 5,
                               "Applied": True, "Result": "Perfect", "Reason": "applied"}),
                event("shot", {"LaunchId": 2, "AttemptId": "b", "ContactStep": 5,
                               "Applied": True, "Result": "Valid", "Reason": "applied"}),
                event("shot", {"LaunchId": 3, "AttemptId": "c", "ContactStep": 5,
                               "Applied": False, "Result": "Failed", "Reason": "after-k-out"}),
                event("shot-order", {"LaunchId": 3, "AttemptId": "c", "Result": "Perfect"}),
                event("shot", {"LaunchId": 4, "AttemptId": "", "ContactStep": 5,
                               "Applied": True, "Result": "Valid", "Reason": "rival-contact"})]
        result = self.run_summary({"metrics-a.jsonl": rows})
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("Perfectos: 50.00 % (1/2", result.stdout)
        self.assertIn("Perfectos: 0.00 % (0/1", result.stdout)
        self.assertIn("Voleas humanas: 100.00 % (1/1", result.stdout)
        self.assertIn("sin modalidad registrada: 1/2", result.stdout)

    def test_pre_install_selection_avoids_double_counting(self):
        row = event("match-start", {"matchId": "m"})
        result = self.run_summary({"backup-before-install/metrics/metrics-a.jsonl": [row],
                                   "after-install/metrics/metrics-a.jsonl": [row, row]})
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("Inicios de partido: 1;", result.stdout)

    def test_build_breakdown_uses_only_events_from_that_build(self):
        contact = {"LaunchId": 1, "AttemptId": "a", "ContactStep": 5,
                   "Applied": True, "Reason": "applied"}
        trace = {"player": "Human", "launchId": 1, "attemptId": "a", "contactStep": 5}
        rows = [
            event("match-start", {"matchId": "finished"}, build="build-a"),
            event("match-end", {"matchId": "finished", "abandoned": False,
                                "durationSeconds": 12.25}, 20, "build-a"),
            event("match-start", {"matchId": "split"}, 21, "build-a"),
            event("shot-opportunity-order", {"launchId": 1, "attemptId": "a",
                                             "opportunity": "Volley"}, 22, "build-a"),
            event("shot", dict(contact, Result="Perfect"), 23, "build-a"),
            event("shot", dict(contact, LaunchId=2), 24, "build-a"),
            event("shot", dict(contact, LaunchId=3, Applied=False, Result="Perfect"), 25, "build-a"),
            event("rally-point", {"winner": "Human", "server": "Rival", "causal": [trace]}, 26, "build-a"),
            event("fatigue", {"human": {"Minimum": 60, "End": 65}}, 27, "build-a"),
            event("match-end", {"matchId": "split", "abandoned": True}, 50, "build-b"),
            event("shot", dict(contact, Result="Valid"), 51, "build-b"),
            event("rally-point", {"winner": "Rival", "server": "Rival", "causal": [trace]}, 52, "build-b"),
            event("rally-point", {"winner": "None"}, 53),
        ]
        del rows[-1]["build"]
        result = self.run_summary({"metrics-mixed.jsonl": rows})
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("## Desglose por build", result.stdout)
        sections = dict(section.split("\n", 1) for section in result.stdout.split("\n### ")[1:])
        self.assertEqual(list(sections), ["build-a", "build-b", "no registrado"])

        first, second, missing = (sections[build] for build in ("build-a", "build-b", "no registrado"))
        self.assertIn("| Partidos | Inicios 2; cierres normales 1; abandonos 0; sin cierre 1 |", first)
        self.assertIn("| Duración | Mediana 12.25 s (n=1); sin duración registrada 1/2 |", first)
        self.assertIn("| Perfectos del humano | 100.00 % (1/1); sin calidad registrada 1/2 |", first)
        self.assertIn("| Voleas humanas | 100.00 % (1/1); sin modalidad registrada 1/2 |", first)
        self.assertIn("| Puntos | 1; Human=1 |", first)
        self.assertIn("calidad Perfect=1; modalidad Volley=1", first)
        self.assertIn("mínimo 60.00 (n=1); mediana inicial no registrado; mediana final 65.00 (n=1)", first)

        self.assertIn("| Partidos | Inicios 0; cierres normales 0; abandonos 1; sin cierre 0 |", second)
        self.assertIn("| Duración | no registrado; sin duración registrada 1/1 |", second)
        self.assertIn("| Perfectos del humano | 0.00 % (0/1); sin calidad registrada 0/1 |", second)
        self.assertIn("| Voleas humanas | no registrado; sin modalidad registrada 1/1 |", second)
        self.assertIn("| Puntos | 1; Rival=1 |", second)
        self.assertIn("calidad Valid=1; modalidad no registrado", second)
        self.assertIn("| Energía | no registrado |", second)
        self.assertIn("| Puntos | 1; None=1 |", missing)
        self.assertIn("| Puntos con servidor no registrado | 1 |", missing)

    def test_replays_use_only_recorded_events_and_group_by_build(self):
        rows = [
            event("replay", {"opened": True, "kind": "best", "skipped": False, "slow": True}, 1, "build-a"),
            event("replay", {}, 2, "build-a"),
            event("replay", {"opened": True, "kind": "longest", "skipped": True, "slow": False}, 3, "build-b"),
            event("replay", {"kind": "other", "skipped": 0, "slow": "true"}, 4, "build-b"),
            event("menu", {"kind": "best", "skipped": False, "slow": True}, 5, "build-legacy"),
        ]
        result = self.run_summary({"metrics-mixed.jsonl": rows})
        self.assertEqual(result.returncode, 0, result.stderr)
        summary, breakdown = result.stdout.split("\n## Desglose por build", 1)
        self.assertIn("Repeticiones: Eventos registrados 4; vistas hasta el final 1; saltadas o cortadas 1; "
                      "resultado no registrado 2; con cámara lenta manual (botón) 1; sin dato de cámara lenta 2; "
                      "mejor punto 1; rally más largo 1; tipo no registrado 2.", summary)
        self.assertIn("La cámara lenta automática del golpe final no queda registrada en la línea `replay`", summary)
        self.assertIn("«no registrado» no equivale a «cero repeticiones vistas»", summary)
        self.assertIn("La línea `replay` se contrastó con `main` fc2a790", summary)
        sections = dict(section.split("\n", 1) for section in breakdown.split("\n### ")[1:])
        self.assertIn("| Repeticiones | Eventos registrados 2; vistas hasta el final 1; saltadas o cortadas 0; "
                      "resultado no registrado 1; con cámara lenta manual (botón) 1; sin dato de cámara lenta 1; "
                      "mejor punto 1; rally más largo 0; tipo no registrado 1 |", sections["build-a"])
        self.assertIn("| Repeticiones | Eventos registrados 2; vistas hasta el final 0; saltadas o cortadas 1; "
                      "resultado no registrado 1; con cámara lenta manual (botón) 0; sin dato de cámara lenta 1; "
                      "mejor punto 0; rally más largo 1; tipo no registrado 1 |", sections["build-b"])
        self.assertIn("| Repeticiones | no registrado |", sections["build-legacy"])

    def test_replays_without_build_stay_in_not_recorded_section(self):
        rows = [
            event("replay", {"opened": True, "kind": "best", "skipped": False, "slow": True}, 1),
            event("replay", {"opened": True, "kind": "longest", "skipped": True, "slow": False}, 2, ""),
        ]
        del rows[0]["build"]
        result = self.run_summary({"metrics-nobuild.jsonl": rows})
        self.assertEqual(result.returncode, 0, result.stderr)
        _, breakdown = result.stdout.split("\n## Desglose por build", 1)
        sections = dict(section.split("\n", 1) for section in breakdown.split("\n### ")[1:])
        self.assertEqual(["no registrado"], list(sections))
        self.assertIn("| Repeticiones | Eventos registrados 2; vistas hasta el final 1; saltadas o cortadas 1; "
                      "resultado no registrado 0; con cámara lenta manual (botón) 1; sin dato de cámara lenta 0; "
                      "mejor punto 1; rally más largo 1; tipo no registrado 0 |", sections["no registrado"])

    def test_corrupt_or_ambiguous_input_fails_without_partial_report(self):
        for files in ({"metrics-a.jsonl": '{"payload":'},
                      {"first/metrics/metrics-a.jsonl": [event("launch", {})],
                       "second/metrics/metrics-b.jsonl": [event("launch", {})]}):
            with self.subTest(files=list(files)):
                result = self.run_summary(files)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(result.stdout, "")
                self.assertIn("Error:", result.stderr)


if __name__ == "__main__":
    unittest.main()
