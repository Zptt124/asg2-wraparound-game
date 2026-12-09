# Level 1 validation - 9 December 2026

**Final result: PASS.** Generated both scenes and built the Windows x64 Mono demo
with Unity **2022.3.62f1 (4af31df58517)**. The standalone executable completed three
full route repetitions on the local Windows computer.

- 28 passing checks: exact version; locked exit; left/right wrapping while level,
  rising and falling; key pickup; retry restoring key/state; blocked ground-return
  shortcut; stopped physics while paused; key, grounded return landing and required
  crossings on each complete route.
- Nine grounded stair landings checked at their intended positions, across the
  three repetitions. An underside/ceiling contact does not count as a landing.
- Five actual in-game HUD screenshots and a video of the final run were captured.
- The lowest stair has clearance for the unchanged shared player collider. The
  existing shared movement, wrap, key and door scripts/prefabs were not changed.

These automated checks inject the shared controller's input queue. Retry is
checked through `LevelFlow.RestartLevel()` and pause through game time. This does
not certify physical-keyboard operation, all UI buttons, a second/lab computer,
audio balance or the eventual three-level integration.

The integration `Level01` scene requires the team to supply `Level02` and add it
to the final Build Settings. The independent `Level01Demo` scene deliberately
completes locally so this level can be reviewed before that handoff exists.

The game/demo additions were prepared with Codex assistance. The requesting
student reported lecturer permission; no unaided-contribution claim is made.
Shared components and existing teammate robot artwork retain their attribution
and are described in `LEVEL01_HANDOFF.md`.
