# Speed Rush - Inspector-Configurable Edition (Unity 2018.2.9f1)

Gameplay is unchanged. What changed: every important setting now lives in the Inspector, in the Hierarchy, or in
ScriptableObject assets under `Assets/GameSettings/`. No C# editing is needed to tune the game, add AI opponents or add tracks.

## First time opening the project
1. Open the project in **Unity 2018.2.9f1** and wait for the import to finish.
2. A dialog offers the one-time setup. Press **Run Setup** (or use the menu **SpeedRush > Setup > Run Full Setup**).
   It does three things and saves the scenes:
   * creates the menu / HUD / results Canvas objects as **real objects in the Hierarchy** (editable in the Scene View),
   * groups the gameplay scene objects (Lighting, Track, Obstacles, RepairPickups, Camera, Environment),
   * puts every scene listed in `GameConfiguration` into Build Settings.
3. Press Play. The game always starts from MainMenu (toggle: SpeedRush > Always Play From Main Menu).

If you skip the setup the game still runs: the UI is then created in code when each scene loads (a safety net).

## Configuration assets (`Assets/GameSettings`)
| Asset | What it controls | Used by |
|---|---|---|
| `CarConfiguration` | speed, torque, brakes, steering, drift, traction, downforce, flip recovery | `CarController` on PlayerCar + AICar prefabs |
| `RaceConfiguration` | laps, **time limit**, countdown, results delay, result messages | `TrackConfiguration` -> `RaceManager` |
| `AIConfiguration` | the list of AI opponents | `TrackConfiguration` -> `RaceManager` |
| `AudioConfiguration` | all clips + volumes (saved player volumes stay in PlayerPrefs) | `AudioManager`, `CarAudio` |
| `CameraConfiguration` | follow distance/height, smoothing, FOV | `CameraFollow` |
| `GameConfiguration` | scene names + the track list | Track Selection |
| `Track_City / Track_Mountain / Track_Desert` | name, scene, difficulty, preview, race + AI assets | Track Selection, `RaceManager` |

The three tracks share the same Car / Race / AI / Audio / Camera assets, as in the original game. To give one track different
rules, duplicate the asset (Ctrl+D), edit it and assign it in that track's `TrackConfiguration`.

Rule of thumb: **if a Configuration asset is assigned, it wins over the same-named fields on the component.**
All defaults equal the original game values.

## Documents
* `Docs/SETTINGS_GUIDE.md` - where to change every important setting
* `Docs/ADD_NEW_AI.md` - add / remove / tune AI opponents
* `Docs/ADD_NEW_TRACK.md` - add a track
* `Docs/CHANGES.md` - list of modified and new files, and honest test status
* `Docs/VISUAL_UPGRADE.md` - visual upgrade report (cars, night lighting, street lights, performance, manual asset import)

## Visual upgrade settings
All new visual settings (night car visibility, headlights, brake lights, street lights, vegetation,
performance caps, showroom rotation, optional imported car models) live in one Inspector asset:
`Assets/Resources/VisualUpgradeConfiguration.asset`. No scene or prefab was changed by the upgrade.
