# Level 1 - Calibration Room (V2 Vertical Expansion)

Use **Unity 2022.3.62f1 (4af31df58517)** and open the `wraparound/` project.

## Scene ownership

- Integration scene: `Assets/Scenes/Level01.unity`.
- Standalone review scene: `Assets/Level01/Level01Demo.unity`.
- Level-specific tools and optional demo scripts: `Assets/Level01/`.
- Minimal shared LOOPBOUND support:
  - `Assets/Loopbound/LoopStage.cs`: Y-axis-only vertical camera follow (30%–60% deadzone, zero movement on single-screen levels), seamless upward background tiling, and automatic deck rendering for new solid platforms. Level 02 and Level 03 are unchanged.
  - `Assets/Loopbound/LoopRoutes.cs`: Updated `Steps[0]` (Level 01 Watch Demo route only; Level 02 and Level 03 routes untouched).

## V2 Layout Summary (1.6 screens, 11 platforms, 2 hazards, 3 wraps)

- **Bottom (P01–P03)**: Spawn on right end of `P01 Left ground`, jump left over **H1 `ElectrifiedFloor`** (`Always`, ~1.20 U wide), wrap left (**W1**) onto `P02 Right ground`, climb to `P03 Key platform` to collect the maintenance key (which activates **H2**). The 8.0 U gap between `P01` and `P02` and 5.3 U gap to `P03` prevent bypassing H1/W1.
- **Middle (P04–P08)**: Staggered climb (`dy = 1.35 U` per step, headroom `≥ 3.32 U`) across `P04` and `P05`, jump-wrap left (**W2**) onto `P06`, climb through `P07` to `P08 Left W3 launch`.
- **Upper (P09–P11)**: Jump-wrap left (**W3**) onto `P09 Right W3 landing` (safe observation deck), jump to `P10 Scanner deck` and wait for **H2 `SecurityScanner`** (`AfterKey`, Safe 3.0 s / Warning 1.0 s / Danger 1.2 s) to clear, then jump the final gap onto `P11 Left exit deck` to reach the exit door (hidden above the initial viewport on spawn).

The integration scene points the shared `LevelFlow` to `Level02`. The final team
build must contain `Level02` in Build Settings. Until then, use the standalone
demo scene to review completion; it deliberately leaves the next scene empty and
shows a local completion panel. Its pause/HUD/retry wrapper is separate from the
team's shared menu/UI work and is not attached to the integration scene.

## Shared components

The level reuses the existing `PrototypePlayer`, `LevelFlow`, `LevelKey` and
`LevelExit` prefabs, with their existing controller and screen-wrap scripts.
Shared movement, jump, collision and wrap parameters are unchanged.
The level adds a brief cyan boundary flash and quiet, generated wrap/key tones;
these are level-local cues, not a replacement for the team's final audio work.

Robot PNGs and `.meta` files are reused unchanged from the team's
`Character-and-Scene-Components` commit
`7209981d0b8e92868c3c0b2bf29024f63da32f0c`. The visual adapter reads velocity to
select those existing idle, run and jump frames. It does not replace the shared
player state or physics. These images are teammate artwork, not a new personal
art contribution. No individual GameDev or DMT assets are included.

Use a **16:9 Game view**, matching the shared prototype. Review the robot's visual
size against its unchanged collider before any global art/physics changes.

## Rebuild the scenes or demo

In the exact Editor version:

1. Choose **Team > Level 1 > Generate review scenes**. This replaces only the two
   generated Level 1 scenes; save a copy first if either has hand edits.
2. Open either scene and press Play.
3. Choose **Team > Level 1 > Build Windows demo** for a standalone Windows build.
   `LEVEL01_BUILD_PATH` can override the output executable path.

The demo build menu applies a local product/window/Mono preset. Keep those local
Player Settings changes out of the team PR; the supplied integration source
retains the team's original Project Settings.

Controls: A/D or arrows to move; Space/W to jump; R to retry. The standalone demo
also provides Esc pause, continue, retry and completion controls.

## Verification

The optional `-level01-autotest` argument runs the demo's physics/controller
integration checks and three full route attempts. `LEVEL01_EVIDENCE_DIR` controls
the result, screenshot and frame output directory. The runner injects the shared
controller's private input queue; this is not a physical-keyboard test. Without
the flag, it is inert. Actual run results are supplied separately after testing;
the presence of a test runner alone does not demonstrate a pass.

## Assistance and attribution

This Level 1 implementation and test tooling were prepared with Codex assistance.
On 9 December 2026, the requesting student reported lecturer permission for
AI-assisted implementation. That permission was not independently verified.
Preserve truthful attribution and describe personal learning/testing accurately;
do not claim the work was completed without assistance.
