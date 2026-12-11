# Speed Rush

Speed Rush is a 3D arcade racing game built with **Unity 2018.2.9f1** and **C#** for Windows.
Race against three AI opponents on three different tracks, pass every checkpoint in order and
finish first while managing your car's damage and the race timer.

This project was developed for the course **Game Programming Using Unity**.

## Features

- **3 race tracks** with their own environments and difficulty: City, Mountain and Desert
- **Race against 3 AI opponents** over 3 laps, each with its own speed, braking and lane settings
- **Ordered checkpoint system** with lap counting and live race positions
- **Vehicle physics** using `Rigidbody` + 4 `WheelCollider`s: acceleration, braking, reverse,
  speed-sensitive steering, traction control and handbrake drifting
- **Damage and health system** - collisions with barriers, cones and other cars hurt the car;
  repair pickups restore health
- **Full HUD**: speed, gear, lap counter, race position, timer and health bar
- **Race flow**: main menu, track selection, 3-2-1-GO countdown, pause menu, restart,
  win/lose conditions and a results screen
- **Animations and audio**: countdown pop, finish-flag wave, pickup bob, plus engine, drift,
  collision, checkpoint, pickup, win/lose and menu sounds
- **Inspector-configurable settings** through ScriptableObject assets - tune cars, AI, race
  rules, audio and camera without editing code

## Technologies Used

| Technology | Purpose |
|---|---|
| Unity 2018.2.9f1 | Game engine |
| C# | All gameplay, UI and configuration scripts |
| Unity UI + TextMeshPro | Menus, HUD and results screens |
| Rigidbody / WheelCollider physics | Car handling and collisions |
| Unity Animator | Countdown, flag and pickup animations |
| Git + GitHub | Version control |

## Controls

| Key | Action |
|---|---|
| W / Up Arrow | Accelerate |
| S / Down Arrow | Brake / reverse |
| A / D or Left / Right Arrow | Steer |
| Space | Handbrake (drift) |
| Esc | Pause / resume |
| Enter / mouse | Menus |

## How to Play

1. Start at the **Main Menu** and choose **Play**.
2. Pick a track on the **Track Selection** screen.
3. After the countdown, complete **3 laps**, passing every checkpoint in order.
4. Finish in 1st place to win. The race is lost if the AI finishes first, the timer runs out
   or your car is destroyed.
5. Use the pause menu or the results screen to **restart** or return to the menu.

## Running the Windows Build

The repository root contains the ready-to-run Windows build:

- `SpeedRush.exe`
- `SpeedRush_Data/`
- `UnityPlayer.dll`
- `Mono/`
- `UnityCrashHandler64.exe`

Double-click **`SpeedRush.exe`**. The Unity Editor is not required.

> Keep all build files together in the same folder - the game will not start if `SpeedRush_Data`
> or `UnityPlayer.dll` are moved away from the executable.

## Opening the Unity Project

1. Open the `SpeedRush/` folder with **Unity 2018.2.9f1**.
2. If the setup dialog appears, press **Run Setup** (or use **SpeedRush > Setup > Run Full Setup**).
   This builds the UI canvases, groups the gameplay objects and adds every scene to Build Settings.
3. Open `SpeedRush/Assets/Scenes/MainMenu.unity` and press **Play**.
4. To create the Windows build: **File > Build Settings**, choose **PC, Mac & Linux Standalone**
   (Windows), add the scenes and press **Build**.

The project still runs without the setup step - the UI is created in code as a fallback.

## Screenshots

Track previews used in the track selection screen:

| City | Mountain | Desert |
|---|---|---|
| ![City track](SpeedRush/Assets/Resources/Previews/Preview_City.png) | ![Mountain track](SpeedRush/Assets/Resources/Previews/Preview_Mountain.png) | ![Desert track](SpeedRush/Assets/Resources/Previews/Preview_Desert.png) |

Gameplay screenshots are included in the project report (`Speed_Rush_Report.pdf`).

## Project Structure

```
SpeedRush.exe, SpeedRush_Data/, UnityPlayer.dll, Mono/   Windows build
SpeedRush/                                               Unity project
  Assets/
    Scenes/             MainMenu, TrackSelection, Gameplay, Gameplay_Desert,
                        Gameplay_Mountain, Results
    Scripts/            29 runtime C# scripts (cars, race, AI, UI, audio, config)
    Prefabs/            8 reusable prefabs (cars, checkpoints, finish gate, pickups,
                        barriers, cone)
    Animations/         countdown, flag and pickup animations + controllers
    Audio/              11 music / sound-effect clips
    GameSettings/       ScriptableObject configuration assets
    Resources/Previews/ Track preview images
    Textures/, UI/      Road, checker and UI textures
  Documentation/        Project report and LinkedIn showcase draft
  Docs/                 Settings guide and how-to guides
Speed_Rush_Report.docx / .pdf                           Project report
```

## Documentation

- `SpeedRush/Documentation/Project_Report.md` - project report including the CCPC mapping
- `Speed_Rush_Report.pdf` - exported report
- `SpeedRush/Docs/SETTINGS_GUIDE.md` - where to change every important setting
- `SpeedRush/Docs/ADD_NEW_AI.md` - add, remove or tune AI opponents
- `SpeedRush/Docs/ADD_NEW_TRACK.md` - add a new track
- `SpeedRush/README.md` - Inspector-configurable edition notes

## Acknowledgements

- Built with Unity 2018.2.9f1.
- No third-party assets: models, materials and audio are generated in-project.
