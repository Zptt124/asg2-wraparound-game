# LOOPBOUND | The Last Inspector

Open the wraparound folder in Unity 2022.3.62f1. Open Assets/Scenes/MainMenu.unity and press Play. The menu and in-game art are constructed at runtime. The Scene view intentionally retains the team's editable blockouts and colliders.

## Playing

- Start Game begins in Calibration Room. Level Select opens all three sectors.
- A/D or Left/Right to move. Space/W to jump. Hold R for 0.6 seconds to restart the sector.
- Escape or P pauses. Music and sound effect sliders work from both Settings screens. B toggles music. M toggles the master output.
- Watch Demo uses the real player controller. Move or jump to take control.
- Cross either screen edge to wrap without losing height. Collect the key in each of the first two sectors. In Sync Hub activate A, ride the lift and shuttle, collect B and jump without horizontal input on the return trip.
- The game fits a 16:9 playfield between two HUD strips. Resizing the window leaves the wrap boundaries fixed.

## Integration notes

The enabled scenes are MainMenu, Level01, Level02, Level03 and Ending. The sample Template and standalone Level01Demo remain separate. The presentation is scoped to the five enabled scenes by the Loopbound component on each Main Camera. LoopStage.cs places visual layers on the existing collision geometry. Keep the deck object names in sync with LoopStage.Decks if the layout changes. Laser timing comes from the actual hazard scripts. LoopRoutes.cs contains the demo controller steps at the default 50 Hz physics rate.

The menu, HUD, settings, pause, help, credits, sector clear and ending use a native Unity Canvas. LoopAudio.cs manages two streaming music channels and a pool of sound effects. Art, audio and the credits shown in game are under Assets/Loopbound/Resources/Loopbound. The presentation uses assets exported from the team's English Settings preview. The original CSS and JavaScript are not needed to run the project.

## Verification

Build Windows x86_64 using File > Build Settings. Launch normally for interactive play. For a scripted run start LOOPBOUND.exe with the optional -loopbound-check argument from a writable directory. This captures screenshots in LoopboundChecks in the working directory, runs the demo through the real levels and exits. Inspect the player log for CHECK FINISHED and any warnings. Use a fresh folder for each capture run.

See [asset credits](wraparound/Assets/Loopbound/Resources/Loopbound/Credits.txt) for author names, source links, modifications and AI disclosure.
