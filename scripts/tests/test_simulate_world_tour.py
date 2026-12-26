"""Deterministic contracts for the offline World Tour model."""
from importlib import util
from pathlib import Path
import unittest

spec = util.spec_from_file_location("tour", Path(__file__).resolve().parents[1] / "simulate-world-tour.py")
tour = util.module_from_spec(spec)
spec.loader.exec_module(tour)
STAGE = tour.Stage("club", 1, 0, "Seven", (.56, .74, .88), ("Perfects", 3), ("Conceded", 2))
FINAL = STAGE._replace(id="final", legacy=2)
NEXT = STAGE._replace(id="abroad", legacy=0, gate=4)


class WorldTourSimulationTests(unittest.TestCase):
    def test_match_score_without_cap_and_streak_across_games(self):
        def play(fmt, results):
            return tour.score(fmt, iter(c == "H" for c in results).__next__)

        self.assertEqual(play("Seven", "HR" * 15 + "RR"), (False, 15, 17, 1))
        self.assertEqual(play("Eleven", "H" * 11), (True, 11, 0, 11))
        self.assertEqual(play("BestOfThree", "RRRRRRR" + "H" * 14), (True, 14, 7, 14))

    def test_exact_score_probabilities(self):
        for fmt in ("Seven", "Eleven", "BestOfThree"):
            self.assertAlmostEqual(tour.win_probability(.5, fmt), .5)
            self.assertAlmostEqual(tour.win_probability(.35, fmt) + tour.win_probability(.65, fmt), 1)
        self.assertAlmostEqual(tour.win_probability(.56, "Seven"), .683052, places=6)
        self.assertAlmostEqual(tour.win_probability(.24, "BestOfThree"), .000616, places=6)

    def test_objectives_are_conditional_on_winning_and_inclusive(self):
        stats = {"Perfects": 3, "Conceded": 2}
        self.assertEqual(tour.cups(STAGE, True, stats), 7)
        self.assertEqual(tour.cups(STAGE, False, stats), 0)
        self.assertEqual(tour.cups(STAGE, True, dict(stats, Perfects=2)), 5)
        self.assertEqual(tour.cups(STAGE, True, dict(stats, Conceded=3)), 3)
        with self.assertRaises(ValueError):
            tour.cups(STAGE._replace(mastery=("Unknown", 1)), True, stats)

    def test_replays_do_not_farm_the_gate_and_mastery_is_optional(self):
        attempts = iter([3, 1, 1, 0, 5, 7])
        result = tour.journey([STAGE, FINAL, NEXT], lambda i, n: (next(attempts), 10), extra=0)
        self.assertTrue(result["done"])
        self.assertEqual(result["plays"], 6)
        self.assertEqual(result["gate_plays"], 3)
        self.assertEqual(result["cups"], 7)
        self.assertFalse(result["mastered"])

    def test_enough_cups_never_skips_champion_and_stalled_runs_count(self):
        result = tour.journey([STAGE, FINAL, NEXT._replace(gate=3)],
                              lambda i, n: (7 if i == 0 else 0, 7), budget=5)
        self.assertEqual(result["plays"], 5)
        self.assertFalse(result["done"])
        self.assertEqual(result["cups"], 3)

    def test_migration_keeps_access_and_awards_no_unmeasured_objectives(self):
        result = tour.journey([STAGE, FINAL, NEXT], lambda i, n: (7, 7), migrated=2)
        self.assertEqual(result["plays"], 1)
        self.assertEqual(result["gate_plays"], 0)
        self.assertEqual(result["cups"], 5)
        self.assertTrue(result["mastered"])
        self.assertEqual(result["extra"], 2)

    def test_legacy_waiver_removes_one_per_win_but_keeps_a_secondary_cup(self):
        # One historic cup plus three from FINAL opens a nominal five-cup gate.
        result = tour.journey([STAGE, FINAL, NEXT._replace(gate=5)],
                              lambda i, n: (7, 7), migrated=1)
        self.assertEqual(result["gate_plays"], 0)
        # Two wins alone are insufficient even with the waiver.
        result = tour.journey([STAGE, FINAL, NEXT._replace(gate=3)],
                              lambda i, n: (7 if n else 1, 7), migrated=1)
        self.assertEqual(result["gate_plays"], 1)

    def test_duplicate_secondary_cup_cannot_be_farmed(self):
        result = tour.journey([STAGE, FINAL, NEXT._replace(gate=5)], lambda i, n: (3, 8), budget=9)
        self.assertEqual(result["cups"], 4)
        self.assertEqual(result["gate_plays"], 7)
        self.assertFalse(result["done"])

    def test_migration_tracks_original_opponent_after_inserting_a_destination(self):
        # The new destination has a real gate. The old opponent stays open.
        calls = []

        def play(index, number):
            calls.append(index)
            return (3 if index == 0 else 1), 7

        result = tour.journey([STAGE, NEXT._replace(gate=2), FINAL._replace(gate=5)],
                              play, migrated=1, budget=3, extra=0)
        self.assertEqual(calls, [0, 1, 2])
        self.assertTrue(result["done"])

    def test_real_catalog_has_no_impossible_gate(self):
        stages = tour.load()
        self.assertGreater(len(stages), 16)
        for i, stage in enumerate(stages):
            self.assertTrue(0 <= stage.gate <= 3 * i)
        result = tour.journey(stages, lambda i, n: (7, 7))
        self.assertEqual(result["plays"], len(stages))
        self.assertTrue(result["mastered"])
