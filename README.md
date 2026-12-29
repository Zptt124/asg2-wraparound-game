# LOOPBOUND | The Last Inspector

**[Game Website](https://zptt124.github.io/asg2-wraparound-game/)** · **[Play Online](https://zptt124.github.io/asg2-wraparound-game/play/)** · **[Download for Windows](https://github.com/Zptt124/asg2-wraparound-game/releases/download/v0.2.0/LOOPBOUND-Windows-x64.zip)**

A single-player 2D puzzle platformer for SWE 305. Guide Pip through three sectors to restore power to Luma City. Crossing either side of the playfield brings Pip back at the opposite edge at the same height. Use the wrap routes to collect keys, power the lift and return with both cores.

[Background composition studies](ArtSources/BackgroundStudies/) — Five layered Krita sketches based on the finished game scenes.

## Play

Unpack the entire Windows build and run `Loopbound.exe` beside its data folder and supporting files. **Start Game** plays the introduction. **Level Select** opens any sector directly. **Watch Demo** plays the route using the same movement controller. Move, jump or hold R to take over.

| Input | Action |
| --- | --- |
| A / D or Left / Right | Move |
| Space, W or Up | Jump |
| Hold R for 0.6 seconds | Restart the sector, including while paused. Release early to cancel. |
| Esc or P | Pause / resume. The Restart Level button acts immediately. |
| Enter | Continue from the results screen |
| 1 / 2 / 3 | Choose a sector on Level Select |
| B / M | Toggle music / mute all audio |
| F11 | Toggle fullscreen |

Teal scanners are safe, amber warns of activation and red is dangerous. Jump over live grates and arcs. A glowing checkpoint marks the recovery location. Damage keeps the timer running. A full restart clears the current sector's timer, checkpoints, wraps and resets. On the return shuttle, release horizontal input and jump over the low beam.

The fastest time and highest rank are independent local records. S requires zero resets and at most 25, 50 or 85 seconds respectively. A allows up to two resets and 1.5 times the S limit. Other completions earn B. A sector started in Watch Demo stays unranked even after takeover. After taking control, restart the sector or enter the next one to earn records. Uninterrupted demos and automated checks never save scores or clear flags.

## Open and build

1. Install **Unity 2022.3.62f1** with Windows desktop build support. Add the `wraparound/` directory in Unity Hub and allow packages and assets to import.
2. Open `Assets/Scenes/MainMenu.unity` and press Play. The presentation is assembled at runtime. Use the Game view to inspect the finished art and HUD.
3. In File > Build Settings, select Windows, Mac, Linux Standalone, Windows, Intel 64-bit. Keep the enabled scenes in this order: **MainMenu → Level01 → Level02 → Level03 → Ending**.
4. Build into a fresh directory as `Loopbound.exe`. Distribute the whole directory. `Assets/Scenes/Template.unity` and `Assets/Level01/Level01Demo.unity` are development scenes only and must stay out of the build.

Alternatively, close the editor and build from the repository root in PowerShell. Adjust the editor path to your installation.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe'
$out = New-Item -ItemType Directory -Path "Builds/Win64-$(Get-Date -Format yyyyMMdd-HHmmss)"
& $unity -batchmode -quit -projectPath "$PWD/wraparound" -buildWindows64Player "$out/Loopbound.exe" -logFile "$out/build.log" | Out-Null
```

## Player checks

Use the build directory above as `$out`. Run each check in a separate empty working directory. Keep the window open until the player exits.

```powershell
$player = Join-Path $out 'Loopbound.exe'
$common = '-screen-width 1280 -screen-height 818 -screen-fullscreen 0 -loopbound-check'
$run = New-Item -ItemType Directory -Path "$out-campaign"
$cp = New-Item -ItemType Directory -Path "$out-respawn"
Start-Process $player -WorkingDirectory $run.FullName -ArgumentList "$common -report-frames -logFile campaign.log" -Wait
Start-Process $player -WorkingDirectory $cp.FullName -ArgumentList "$common -check-respawns -logFile respawn.log" -Wait
```

Check `campaign.log` for three clears and `CHECK FINISHED wraps=12 resets=0 errors=0`. Review `ReportFrames/` for the HUD, credits and results. Adding `-layout-frames` to the campaign command produces additional `Layout-*` UI previews at three render sizes with temporary sample scores. These previews are not player records. Check `respawn.log` for eight recovery/restart pairs and `RECOVERY FINISHED errors=0`. Normal launches do not run the checks.

## Repository map

- `wraparound/Assets/Scenes/` — campaign scenes and the development template.
- `wraparound/Assets/Scripts/` — player, level flow, wrapping and sector mechanics.
- `wraparound/Assets/Loopbound/` — presentation, hazards, HUD, audio, demo route, checks and runtime resources.
- `wraparound/Assets/StreamingAssets/` — files shipped with the player, including cinematics.
- `wraparound/Assets/Prefabs/`, `Art/`, `Sprites/`, `Audio/` and `UI/` — shared project assets.
- `wraparound/ProjectSettings/` and `wraparound/Packages/` — project configuration and package versions.
- `ArtSources/` — source artwork outside the Unity project.
