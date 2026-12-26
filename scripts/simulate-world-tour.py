#!/usr/bin/env python3
"""Seeded point-level World Tour model. See docs/validation/2026-12-25-world-tour-balance.md."""
import argparse
import hashlib
import json
import math
from pathlib import Path
import random
from statistics import mean, median
from typing import NamedTuple

CATALOG = Path(__file__).resolve().parents[1] / "Assets/SquashClash/Runtime/Resources/WorldTour.json"
# Point share proxies. Newcomer: 22 Dec curve. Middle/high: 11 Dec deep shots
# (sigma 110 / power .85). Hard extrapolates the newcomer Medium -> Hard gap.
ANCHORS = {
    "Easy": {"Fondista": (.56, .743, .882), "Definidor": (.56, .726, .829), "Completo": (.58, .783, .926)},
    "Medium": {"Fondista": (.35, .582, .782), "Definidor": (.35, .469, .732), "Completo": (.36, .564, .791)},
    "Hard": {"Fondista": (.18, .412, .612), "Definidor": (.31, .429, .692), "Completo": (.19, .394, .621)}
}
# Residual relative to style and level. Includes the original boss precision.
RESIDUAL = {"None": 0, "Mover": .01, "OwnsTheT": .03, "MidcourtAttacker": .01,
            "FrontAttacker": .02, "Volleyer": .01, "Reader": -.02, "Marathoner": -.05, "Champion": .05}
METRICS = {"Perfects", "Volleys", "BoastWinners", "ForehandPoints", "BackhandPoints", "Conceded", "PointStreak"}
FORMATS = {"Seven": (7, 1), "Eleven": (11, 1), "BestOfThree": (7, 2)}
SECONDS_PER_POINT = 14.87
# Initial skill index, assumed gain per complete match, ceiling. Only player learning.
PROFILES = {"Principiante": (0, .03, 1.4), "Intermedio": (1, .015, 1.6), "Experto": (2, 0, 2)}


class Stage(NamedTuple):
    id: str
    legacy: int
    gate: int
    format: str
    skill: tuple
    technical: tuple
    mastery: tuple


def load(path=CATALOG):
    data = json.loads(path.read_text(encoding="utf-8"))
    profiles = {p["id"]: p for p in data["profiles"]}
    stages = []
    for destination in data["tours"]:
        gate = destination["requiredCups"]
        if (not stages and gate != 0) or (stages and not len(stages) < gate < 3 * len(stages)):
            raise ValueError("Unreachable gate: " + destination["id"])
        for item in destination["stages"]:
            p = profiles[item["profile"]]
            skill = tuple(x + RESIDUAL[p["persona"]] for x in ANCHORS[p["level"]][p["style"]])
            goals = [(item[k]["metric"], item[k]["target"]) for k in ("technical", "mastery")]
            if any(metric not in METRICS for metric, _ in goals) or item["format"] not in FORMATS:
                raise ValueError("Unsupported stage: " + item["id"])
            stages.append(Stage(item["id"], item.get("legacy", 0), gate, item["format"], skill, *goals))
            gate = 0  # Inside each destination only the previous win counts.
    return stages


def win_probability(p, fmt):
    """Exact under iid points. At deuce only two equal outcomes in a row close the game."""
    n, games = FORMATS[fmt]
    q = 1 - p
    win = sum(math.comb(n - 1 + i, i) * p**n * q**i for i in range(n - 1))
    win += math.comb(2*n - 2, n - 1) * (p*q)**(n - 1) * p*p / (p*p + q*q)
    return win if games == 1 else win * win * (3 - 2 * win)


def score(fmt, point):
    target, games = FORMATS[fmt]
    wins = losses = human = rival = streak = best = 0
    while wins < games and losses < games:
        a = b = 0
        while (a < target and b < target) or abs(a - b) < 2:
            if point():
                a += 1
                streak += 1
                if streak > best:
                    best = streak
            else:
                b += 1
                streak = 0
        human += a
        rival += b
        wins += a > b
        losses += b > a
    return wins == games, human, rival, best


def cups(stage, won, stats):
    if not won:
        return 0
    mask = 1
    for bit, (metric, target) in ((2, stage.technical), (4, stage.mastery)):
        if metric not in METRICS:
            raise ValueError(metric)
        if (stats[metric] <= target if metric == "Conceded" else stats[metric] >= target):
            mask |= bit
    return mask


def match(stage, rng, skill, shift, contacts):
    lo = min(1, int(skill))
    share = stage.skill[lo] + (skill - lo) * (stage.skill[lo + 1] - stage.skill[lo])
    share = min(.98, max(.02, share + shift))
    won, human, rival, streak = score(stage.format, lambda: rng.random() < share)
    points = human + rival
    if not won:
        return 0, points

    def hits(n, p):
        return sum(rng.random() < p for _ in range(n))

    stats = {"Conceded": rival, "PointStreak": streak}
    for metric, _ in (stage.technical, stage.mastery):
        if metric == "Perfects":
            stats[metric] = hits(points * contacts, .24 + .13 * skill)
        elif metric == "Volleys":
            stats[metric] = hits(points * contacts, .07 + .08 * skill)
        elif metric == "BoastWinners":
            stats[metric] = hits(human, .04 + .04 * skill)
        elif metric in ("ForehandPoints", "BackhandPoints") and metric not in stats:
            sides = [rng.random() for _ in range(human)]
            stats["ForehandPoints"] = sum(x < .30 for x in sides)
            stats["BackhandPoints"] = sum(.30 <= x < .90 for x in sides)
    return cups(stage, True, stats), points


def journey(stages, play, migrated=0, budget=120, extra=40):
    """Advance to each champion, revisit only for gates, then try optional mastery."""
    n = len(stages)
    masks = [int(0 < s.legacy <= migrated) for s in stages]
    attempts, replays, gates = [0] * n, [0] * n, [0] * n
    plays = points = losses = 0
    # Match the importer by legacy number, even if a new tour was inserted.
    inherited = {0}
    if migrated:
        start = 0
        last = max(s.legacy for s in stages)
        after_la = False
        for i, stage in enumerate(stages):
            if stage.gate:
                start = i
                if after_la:
                    inherited.add(i)
                    after_la = False
            if 0 < stage.legacy <= migrated + 1:
                inherited.add(start)
                if stage.legacy == last == migrated:
                    after_la = True
    total = sum(masks)

    def retry(stop):
        # Prefer two missing cups, then the least retried stage, then the earliest.
        return min((j for j in range(stop) if masks[j] != 7),
                   key=lambda j: (masks[j] != 1, replays[j], j))

    first_wins = masks.copy()
    for i, stage in enumerate(stages):
        required = max(i + 1, stage.gate - migrated) if stage.gate and i not in inherited else 0
        while not masks[i] and plays < budget:
            blocked = total < required
            if blocked:
                gates[i] += 1
                j = retry(i)
                replays[j] += 1
            else:
                j = i
                attempts[i] += 1
            mask, count = play(j, plays)
            if not blocked:
                first_wins[i] = mask
            total += bin(mask & ~masks[j]).count("1")
            masks[j] |= mask
            plays += 1
            points += count
            losses += mask == 0
    done = all(masks)
    optional = 0
    while done and optional < extra and not all(m == 7 for m in masks):
        j = retry(n)
        replays[j] += 1
        mask, _ = play(j, plays + optional)
        masks[j] |= mask
        optional += 1
    return dict(done=done, plays=plays, points=points, losses=losses, cups=total,
                gate_plays=sum(gates), gates=gates, attempts=attempts, first_wins=first_wins,
                mastered=all(m == 7 for m in masks), extra=optional)


def simulate(stages, profile, runs, seed, migrated=0, shift=0, contacts=2, extra=40):
    start, gain, maximum = profile
    rows = []
    for i in range(runs):
        rng = random.Random(seed + i)
        rows.append(journey(stages, lambda j, k: match(stages[j], rng, min(maximum, start + gain*k),
                                                       shift, contacts), migrated=migrated, extra=extra))
    return rows


def percentile(rows, key, q=.5):
    values = sorted(r[key] for r in rows)
    return values[math.ceil(len(values) * q) - 1] if values else "—"


def report(stages, runs, seed):
    def run(name, route=stages, **settings):
        return simulate(route, PROFILES[name], runs, seed, **settings)

    def table(title, columns):
        print("\n### " + title + "\n")
        print("| " + columns + " |")
        print("|" + "---|" * (columns.count("|") + 1))

    def rate(flags):
        values = list(flags)
        return f"{100 * mean(values):.1f}%" if values else "—"

    def pair(rows, key):
        return f"{percentile(rows, key)} / {percentile(rows, key, .9)}"

    def summary(rows):
        return (f"{rate(r['gate_plays'] > 0 for r in rows)} | {pair(rows, 'gate_plays')} | "
                f"{rate(r['done'] for r in rows)}")

    profiles = {name: run(name) for name in PROFILES}
    table("Recorrido hasta el último campeón",
          "Perfil | Terminan | Partidos P50 / P90 | Repetidos P50 | Derrotas | Minutos P50 / P90 | Copas P50 "
          "| Dominan con ≤40 más | Extra P50 hasta dominar")
    for name, rows in profiles.items():
        complete = [r for r in rows if r["done"]]
        mastered = [r for r in complete if r["mastered"]]
        for r in complete:
            r["time"] = round(r["points"] * SECONDS_PER_POINT / 60)
            r["repeat"] = r["plays"] - len(stages)
        defeat = sum(r["losses"] for r in rows) / sum(r["plays"] for r in rows)
        print(f"| {name} | {rate(r['done'] for r in rows)} | {pair(complete, 'plays')} | "
              f"{percentile(complete, 'repeat')} | {defeat:.1%} | {pair(complete, 'time')} | "
              f"{percentile(complete, 'cups')} | {rate(r['mastered'] for r in complete)} | "
              f"{percentile(mastered, 'extra')} |")

    table("Al derrotar a cada campeón",
          "Etapa final | Perfil | Partidos acumulados P50 | Copas del destino P50 | "
          "Todas las copas del destino | Repiten para abrir el siguiente")
    starts = [0] + [i for i, s in enumerate(stages) if s.gate]
    for start, end in zip(starts, starts[1:] + [len(stages)]):
        for name, rows in profiles.items():
            reached = [r for r in rows if r["first_wins"][end - 1]]
            if not reached:
                continue
            games = [sum(r["attempts"][:end]) + sum(r["gates"][:end]) for r in reached]
            local = [sum(bin(m).count("1") for m in r["first_wins"][start:end]) for r in reached]
            maximum = 3 * (end - start)
            blocked = rate(r["gates"][end] > 0 for r in reached) if end < len(stages) else "—"
            print(f"| {end} | {name} | {median(games):g} | {median(local):g}/{maximum} | "
                  f"{rate(c == maximum for c in local)} | {blocked} |")

    table("Victoria al primer intento y objetivos en la primera victoria",
          "Etapa | Novato fijo¹ | Principiante | Intermedio | Experto | Técnica² | Dominio²")
    for i, stage in enumerate(stages):
        rates = [rate(r["attempts"][i] == 1 and r["first_wins"][i] != 0 for r in rows if r["attempts"][i])
                 for rows in profiles.values()]
        wins = [r["first_wins"][i] for r in profiles["Intermedio"] if r["first_wins"][i]]
        fixed = win_probability(stage.skill[0], stage.format)
        print(f"| {i+1} `{stage.id}` | {fixed:.4%} | {' | '.join(rates)} | "
              f"{rate(bool(x & 2) for x in wins)} | {rate(bool(x & 4) for x in wins)} |")

    table("Comparación de requisitos y contactos",
          "Copas | Contactos por punto | Perfil | Repiten por copas | Partidos por copas P50 / P90 | Terminan")
    beginner, middle, expert = PROFILES
    for shift in (-1, 0, 1):
        route = [s._replace(gate=max(i + 1, min(3*i - 1, s.gate + shift))) if s.gate else s
                 for i, s in enumerate(stages)]
        gates = " / ".join(str(s.gate) for s in route if s.gate)
        for contacts in (2, 1):
            for name in (beginner, middle, expert):
                rows = profiles[name] if shift == 0 and contacts == 2 else run(name, route, contacts=contacts, extra=0)
                print(f"| {gates} | {contacts} | {name} | {summary(rows)} |")

    table("Partidas migradas, perfil intermedio",
          "Victorias previas | Repiten por copas | Partidos por copas P50 / P90 | Terminan")
    for previous in range(1, max(s.legacy for s in stages) + 1):
        print(f"| {previous} | {summary(run(middle, migrated=previous, extra=0))} |")

    table("Riesgo si la habilidad se estanca o se sobreestima",
          "Escenario | Etapas ganadas P50 | Repiten por copas | Partidos por copas P50 / P90 | Terminan")
    for name in (beginner, middle):
        level = PROFILES[name][0]
        for label, rows in (("sin aprender", simulate(stages, (level, 0, level), runs, seed, extra=0)),
                            ("con aprendizaje y −5 pp", run(name, shift=-.05, extra=0))):
            wins = median(sum(bool(mask) for mask in r["first_wins"]) for r in rows)
            print(f"| {name} {label} | {wins:g} | {summary(rows)} |")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--runs", type=int, default=1000)
    parser.add_argument("--seed", type=int, default=20261225)
    parser.add_argument("--catalog", type=Path, default=CATALOG)
    args = parser.parse_args()
    if args.runs < 1:
        parser.error("--runs must be positive")
    catalog = load(args.catalog)
    digest = hashlib.sha256(args.catalog.read_bytes()).hexdigest()[:12]
    print(f"Catálogo `{digest}` · {len(catalog)} etapas · {len(catalog)*3} copas · "
          f"{args.runs} recorridos por escenario · semilla {args.seed}.")
    report(catalog, args.runs, args.seed)
