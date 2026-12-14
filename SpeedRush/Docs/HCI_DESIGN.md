# Speed Rush - HCI Design Notes

This document explains how Human-Computer Interaction (HCI) principles are applied in Speed Rush.
Every item below maps to something implemented in the project, not just planned.

## 1. User goals

| User | Goal | How the game supports it |
|---|---|---|
| New player | Understand what to do quickly | Controls hint on the HUD, "Press Play" flow, countdown, visible lap/position/health |
| Returning player | Drive the car they like | Car selection on the Track Selection screen, remembered in PlayerPrefs |
| Player with colour-vision deficiency | Read health without relying on green/red | Health is always shown as a percentage; **H** switches to a high-contrast cyan/orange palette |
| Competitive player | Know exactly how the race is going | Live timer, position, lap counter, gear, lap-complete toasts with lap time |
| Player who made a mistake | Recover quickly | Pause -> Restart / Main Menu; results screen with Restart |

## 2. Nielsen's 10 usability heuristics

| Heuristic | Implementation in Speed Rush |
|---|---|
| 1. Visibility of system status | HUD shows speed, gear, lap (`LAP 0/3` = completed laps), position, timer, health bar + `%`. A red vignette grows when the car is damaged and flashes on impact. A toast announces lap completion, final lap, race completion and repairs. |
| 2. Match between system and the real world | Real car names (BMW M4/M5, Mercedes-AMG GT 63 S / C63 S), km/h speed, gear numbers (`R` when reversing), racing terms ("FINAL LAP", "RACE COMPLETE"), engine/drift audio. |
| 3. User control and freedom | Pause (Esc), resume, restart, return to main menu at any time; car choice can be changed with **C / V** before starting; high-contrast mode can be toggled with **H**. |
| 4. Consistency and standards | Same keys everywhere: WASD/arrows to drive, Space for handbrake, Esc for pause, Enter/mouse in menus. HUD text uses the same colours and shadow style on every element. |
| 5. Error prevention | Cars cannot drive during the countdown (`canDrive = false`); checkpoints must be crossed in order, so skipping one does not silently count; `RaceManager.ValidateSetup()` logs a clear error for every missing reference instead of failing mysteriously. |
| 6. Recognition rather than recall | Controls are printed on the HUD and again on the pause screen; the selected car and `[C / V]` hint are shown on the Track Selection screen; track name and difficulty are always visible. |
| 7. Flexibility and efficiency of use | Keyboard and mouse both work; quick restart from pause or results; ScriptableObject settings allow tuning without touching code. |
| 8. Aesthetic and minimalist design | HUD information is grouped in the corners (lap/position/time top, speed bottom-right, health bottom-left, map-free clean layout) instead of covering the road. |
| 9. Help users recognize, diagnose and recover from errors | Explicit status messages (`RACE WON`, `RACE LOST`, `TIME EXPIRED`, `VEHICLE DESTROYED`), results screen with position/time/laps, restart button, and console validation errors for broken scene setup. |
| 10. Help and documentation | `README.md`, `Docs/SETTINGS_GUIDE.md`, `Docs/ADD_NEW_AI.md`, `Docs/ADD_NEW_TRACK.md` and the project report with CCPC mapping. |

## 3. Shneiderman's 8 golden rules (short mapping)

1. **Strive for consistency** - same controls and visual language in all six scenes.
2. **Enable frequent users to use shortcuts** - C/V to change car, H for contrast, Esc to pause.
3. **Offer informative feedback** - toasts, damage vignette, audio cues, live HUD values.
4. **Design dialogs to yield closure** - countdown -> race -> results; lap toast closes each lap.
5. **Prevent errors** - ordered checkpoints, input disabled before GO, setup validation.
6. **Permit easy reversal of actions** - restart race, back to menu, car selection remembered.
7. **Support internal locus of control** - pause at any time, player decides when to restart.
8. **Reduce short-term memory load** - controls and car identity stay on screen.

## 4. Accessibility

- Information is never encoded by colour alone: health is a bar **and** a percentage, lights are backed by shapes, toasts are text.
- **High-contrast mode (H)**: switches the health bar to cyan/orange and highlights the lap and speed text. The choice is stored in `PlayerPrefs`.
- All HUD text uses a dark drop shadow so it stays readable over bright track backgrounds.
- Countdown uses large text with both words and colour.
- Controls are visible instead of requiring memorisation.

## 5. Feedback design

- **Immediate**: speed, gear, position and health update every frame; collision flash + sound.
- **Short-term**: lap-complete toast with the lap time; repair toast with the amount healed.
- **Long-term**: results screen with finishing position, total time and completed laps.

## 6. Car identity and selection

The garage (`CarCatalog`) contains four cars:

| Car | Body style |
|---|---|
| BMW M4 Competition | Coupe |
| BMW M5 Competition | Sedan |
| Mercedes-AMG GT 63 S | Coupe |
| Mercedes-AMG C63 S | Sedan |

The player cycles them with **C / V** on the Track Selection screen. The choice persists between sessions
(`PlayerPrefs`), and the HUD repeats the car name and spec line so the player always knows what they are driving.

## 7. Known limitations / future work

- No formal usability test with external participants has been run yet.
- Key remapping, subtitles for audio cues and a reduced-motion option are possible next steps.
- The car models are procedural, brand-inspired shapes (no official manufacturer assets).
