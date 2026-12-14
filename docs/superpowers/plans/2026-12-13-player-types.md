# Player Types Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the four player types play differently through six visible attributes, and show them as a 0–100 radar in the player picker and the match setup.

**Architecture:** One pure source, `PlayerTraits.For(PlayerProfile)`, turns the six ratings into multipliers. RallySim and RallyDirector apply it to the human only: movement settings, fatigue cost, the striker arm (power vector, stretch/jam scale), the volley sprint, and the recovery speed. The reference profile returns the exact identity everywhere. A `Painter2D` radar element draws the six ratings.

**Tech Stack:** Unity 6000.3, C#, UI Toolkit, NUnit EditMode/PlayMode via `scripts/test.sh`.

**Spec:** `docs/superpowers/specs/2026-12-13-player-types-design.md`

## Global Constraints

- Code, identifiers and commits in English; documentation in Spanish.
- Never modify `DefaultPreset.json`, `RallyParams` fields or defaults, ShotSolver, BoastSolver, P2 physics, SimulationKey, ClockMap/SimClock, ContactContract, timing. No hash in AGENTS §5 may change.
- The rival never receives traits. Practice/drills stay neutral.
- Reference profile (`all-round`) or `null` ⇒ bit-for-bit identical results (arrays returned as the same instance where the code already does so).
- TDD: write the RED test, run it and see it fail by assertion, commit it, then implement. `scripts/test.sh editmode|playmode [filter]`, Unity lock `until mkdir /Users/rafaallendes/sc-unity.lock 2>/dev/null; do sleep 20; done` … `rmdir /Users/rafaallendes/sc-unity.lock`. One Unity at a time.
- No Codex. Commits end with `Co-Authored-By: Claude Sonnet <noreply@anthropic.com>` (implementer's model).
- Coefficients (spec §4), with `o = (rating − 50) / 50`: Speed 0.30; Endurance 0.60 (cost × (1 − 0.60·o)); Power 0.15 (speed fraction); Control 0.60 (stretch/jam × (1 − 0.60·o)); Volley 0.80 (sprint extra × (1 + 0.80·o), floor 1); Positioning 0.40 (recovery max speed × (1 + 0.40·o)).

## Review Focus

1. Reference profile is bit-for-bit identical in a full RallySim match (shots, energies, steps) — easy to break with a float `× 1f` that still changes rounding or with a new vector added at zero.
2. A volley sprint extra that goes below 1 for low Volley ratings (must floor at 1, never slower than walking).
3. Recovery speed multiplier must only act in `BodyPhase.Recovering`; leaking into Approaching would double-count Speed.
4. Fatigue cost multiplier must cover movement, strong-shot and volley costs, but never recovery (quiet or between points).
5. Radar on iPhone SE (375×667) in match setup: no scroll, no clipped labels; the picker radar must not overlap the 3D player or the arrows.

---

### Task 1: PlayerTraits and catalog values

**Files:**
- Create: `Assets/SquashClash/Core/Players/PlayerTraits.cs`
- Modify: `Assets/SquashClash/Editor/PlayerSelection/Players.v1.json` and its StreamingAssets copy (find with `find Assets -name Players.v1.json`)
- Test: `Assets/SquashClash/Tests/EditMode/Players/PlayerTraitsTests.cs`

**Interfaces:**
- Produces: `public readonly struct PlayerTraits { float SpeedFactor, EnduranceCostFactor, PowerFraction, ControlFactor, VolleySprintFactor, RecoveryFactor; bool IsNeutral; static PlayerTraits Neutral; static PlayerTraits For(PlayerProfile p); MoveSettings Movement(MoveSettings baseline); float Sprint(float sprint); }` — `Sprint(s)` returns `s` unchanged when neutral, otherwise `max(1, 1 + (s − 1)·VolleySprintFactor)`. `Movement` returns `baseline` itself when neutral. `PlayerTraits.Axes` static array of the six `PlayerAttribute` values in display order (Speed, Endurance, Power, Control, Volley, Positioning).

- [ ] **Step 1:** Tests: `Reference_IsNeutral` (For(all-round) and For(null) give IsNeutral, all factors exactly 1 or 0); `Fondista_Values` (SpeedFactor 1.15, EnduranceCostFactor 0.58, PowerFraction −0.06, VolleySprintFactor 0.6, within 1e-5); `Definidor_Values` (PowerFraction 0.09, VolleySprintFactor 1.48, RecoveryFactor 0.76, EnduranceCostFactor 1.30); `Estratega_Values` (ControlFactor 0.64, RecoveryFactor 1.16, SpeedFactor 0.91); `Catalog_SixAxesSumTo300` for every player; `Sprint_FloorsAtOne`.
- [ ] **Step 2:** Run, see RED by assertion, commit.
- [ ] **Step 3:** Implement; set the six ratings per spec §5 in both JSON copies; rewrite identity/strength/weakness (Spanish) per spec §5 and the English strings wherever the catalog text is localized.
- [ ] **Step 4:** GREEN, commit.

### Task 2: Apply traits to the human in RallySim and RallyDirector

**Files:**
- Modify: `Core/Rally/Fatigue.cs` (`FatigueState` gets an optional `double costFactor = 1` applied to movement, strong and volley costs only), `Core/Shot/FatigueArm.cs` (add `PowerFraction` and `ControlFactor`-derived fields; `Active` includes them; default struct = no effect), `Core/Shot/CausalQuality.cs` (`ApplyFatigue`: stretch/jam scale by `(1+PositionGain)·control`, add vector `"player-power"` when `PowerFraction != 0`; unchanged instance when nothing applies), `Core/Rally/PlayerBody.cs` (recovery factor applied to max speed only in `Recovering`), `Core/Rally/RallySim.cs`, `Runtime/Rally/RallyDirector.cs`, `Core/Players/PlayerTrials.cs` (delegate to `PlayerTraits.Movement`).
- Test: `Tests/EditMode/Players/PlayerTraitsMatchTests.cs`

**Interfaces:**
- Consumes: `PlayerTraits` from Task 1.
- Produces: `RallySim.ForPlayer(RallyContext context, IRallyBrain human, IRallyBrain rival, PlayerProfile profile)` (replaces or wraps `ForMobilityTrial`); `FatigueArm WithPlayer(in PlayerTraits t)`.

- [ ] **Step 1:** Tests for spec §8 criteria 1–6: reference vs no-profile full match identical (compare every `ReceptionLog` contact step, shot velocity and both energies); Fondista ends a fixed 10-point sim with more human energy than Definidor (same seed and bots); same contact input → Definidor solution speed > Completo > Fondista (unless vCap clamps — choose an input below the cap); same stretched body → Estratega `|DeltaHeight|` of stretch < Completo; volley offer S′ ordering on a fixed trajectory; recovery steps to the T Estratega < Completo.
- [ ] **Step 2:** RED, commit.
- [ ] **Step 3:** Implement. RallyDirector: compute traits once per match from the same profile it already resolves (`matchPlayerProfile`), apply to human movement (replacing `PlayerTrials.MovementFor`), human `FatigueState`, `HumanStrikerArm` (both preview and authoritative), human volley sprint (wrap `HumanVolleySprintAt` result with `traits.Sprint`), human body recovery factor. Rival untouched.
- [ ] **Step 4:** GREEN; run full EditMode once; commit.

### Task 3: Radar in the picker and the match setup

**Files:**
- Create: `Runtime/Players/TraitRadar.cs` (`VisualElement`, `Painter2D`, ratings 0–100, optional labels, reference hexagon at 50)
- Modify: `Runtime/Menu/PlayerPicker.cs`, `Runtime/Menu/FirstRunFlow.MatchSetup.cs`, the menu USS, `LocStrings` (six axis names, es/en)
- Test: `Tests/PlayMode/.../ZTraitRadarTests.cs`, extend `ZDeviceCapture` for picker and match setup per player

**Interfaces:**
- Produces: `TraitRadar(bool labels)`, `void Show(PlayerProfile p)`; names `picker-radar`, `match-setup-radar`; label elements `trait-<axis>-value` with the number as text.

- [ ] **Step 1:** Tests: picker shows six values that match the catalog for each player while browsing; match setup radar updates on the arrows; on 375×667 and 402×874 the match setup layer has no overflow (all buttons inside the safe area) and the picker radar does not overlap `picker-prev`/`picker-next`.
- [ ] **Step 2:** RED, commit.
- [ ] **Step 3:** Implement; replace the picker lines that describe effects that no longer exist; keep identity, strength, weakness. Follow the Cobre visual identity already in the menu USS.
- [ ] **Step 4:** GREEN, captures for es at 402×874 and 375×667, commit.

### Task 4: Gates and spec note

- [ ] Full EditMode, full PlayMode, `scripts/check-release.sh`, and `scripts/autoqa.sh mvp` (PASS, level 1) on the final head, each with the Unity lock. Record counts and verify no hash in AGENTS §5 changed (`RivalAiTests`, `ServeTests`, `ServeReceptionMarginTests` pass unchanged; `git diff origin/main -- '*DefaultPreset.json' '*RallyParams.cs'` empty).
- [ ] Add §10 «Implementación» to the spec with results, deviations and any skipped item.
