# Level 1 validation - 20 December 2026 (V2 Expansion)

**Final result: PASS.** Rebuilt `Assets/Scenes/Level01.unity` and `Assets/Level01/Level01Demo.unity`
from `feature/loopbound-hazard-prefabs` using Unity **2022.3.62f1 (4af31df58517)**, and ran
the full Windows x64 Mono LOOPBOUND campaign verification (`Loopbound.exe -loopbound-check`).

## Verified Results

- **Full campaign smoke test (`-loopbound-check`)**: **ExitCode 0, 0 errors**.
  - `MainMenu` -> `Level01` (Watch Demo) -> `Level02` (Watch Demo) -> `Level03` (Watch Demo) -> `Ending` all completed cleanly.
  - Level 01 Watch Demo cleared in **15.38 s** with **3 wraps**, **0 resets**, and **0 errors** (jumping over H1 `ElectrifiedFloor`, collecting the key on `P03`, completing wraps `W1`, `W2`, `W3`, waiting for H2 `SecurityScanner` on `P10`, and reaching the exit on `P11`).
- **Physics & Anti-Bypass Verification**:
  - Normal vertical step deltas `≤ 1.35 U` (within `≤ 1.55 U` standard); full headroom clearance `≥ 3.32 U` (above `≥ 2.95 U` standard).
  - Direct jumps `P01 -> P02` (8.0 U), `P01 -> P03` (5.0 U at `+1.35 U`), and all multi-tier skips are mathematically blocked under unchanged shared player physics (`moveSpeed = 6`, `jumpSpeed = 9.5`, `gravityScale = 2.3`).
- **Scope Integrity**:
  - `Level02.unity`, `Level03.unity`, shared movement/wrap/key/exit scripts, UI, and `ProjectSettings.asset` remain unchanged.
  - In-game screenshots captured (`Level01.png`, `Key1.png`, `Clear1.png`) confirming vertical camera framing, seamless upward background extension, fixed HUD, and both hazard prefabs.

## Scope & Attribution Disclosure

- Automated verification drove the shared `PlayerController2D` input queue via `LoopRoutes.Steps[0]` (`-loopbound-check`). Physical-keyboard feel, manual fall-recovery edge cases, and lab/second-machine performance should still be spot-checked interactively.
- This V2 Level 01 expansion was prepared with AI assistance (lecturer permission previously reported by the student on 9 December 2026). Shared hazard prefabs (`ElectrifiedFloor`, `SecurityScanner`) and LOOPBOUND art/audio retain their original team and CC0 / CC BY 3.0 attributions.
