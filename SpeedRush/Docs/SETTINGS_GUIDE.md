# Where to change what (no code needed)

| I want to change... | Open this | Field |
|---|---|---|
| Race time limit (600 -> 300 s) | `Assets/GameSettings/RaceConfiguration` | Time Limit Seconds (0 = no limit) |
| Number of laps | `RaceConfiguration` | Total Laps |
| Countdown length / GO! time | `RaceConfiguration` | Countdown Start Delay / From / Step Seconds / Go Display Seconds |
| Win / lose messages | `RaceConfiguration` | Result Messages |
| Car top speed, motor torque | `CarConfiguration` | Max Speed Kmh, Max Motor Torque |
| Braking, handbrake | `CarConfiguration` | Brake Torque, Handbrake Torque |
| Steering | `CarConfiguration` | Max Steer Angle, Steer Speed, High Speed Steer Factor |
| Drift feel | `CarConfiguration` | Drift Sideways Stiffness, Drift Yaw Assist ... |
| Front / rear wheel friction | `CarConfiguration` | tick Override Wheel Friction, then Front/Rear Sideways Stiffness |
| Downforce, traction control | `CarConfiguration` | Downforce, Traction Slip Limit |
| Damage, health, impact limits | select **PlayerCar** (or AICar) prefab -> `CarDamage` | Max Health, Minor/Major Damage, Min/Major Impact Speed, Collision Cooldown, Damage Multiplier |
| Repair amount / respawn time | `RepairPickup` prefab (or the object in the scene) | Heal Amount, Respawn Time |
| Barrier / cone damage | the object with `Obstacle` | Damage Multiplier, Slowdown Strength |
| Camera distance / height / FOV | `CameraConfiguration` | Distance, Height, Base Fov, Max Fov, smoothing |
| Music / effect clips and volumes | `AudioConfiguration` | clips and volume sliders |
| Volume step in Settings screen | MainMenu scene -> `Menu Canvas` -> `MainMenuManager` | Volume Step |
| Menu text, colors, sizes, positions, fonts | Hierarchy (after setup): `Menu Canvas > ...` | normal `Text` / `Image` / `RectTransform` fields |
| HUD layout | Gameplay scene -> `HUD Canvas` | HUD, Countdown, PausePanel objects |
| Results texts / colours | Results scene -> `Results Canvas` | `ResultsManager` fields + the Text objects |
| Checkpoint positions / order | Gameplay scene -> `CheckpointPoints` children + `RaceManager > Checkpoint Points` list | move objects; element 0 = finish line |
| Starting grid | `GridPoints` children + `RaceManager > Grid Points` | element 0 = player |
| AI path | `Waypoints` object (`WaypointPath`) | move waypoint objects; use the buttons in its Inspector |
| Obstacle / pickup spawn points | `BarriersRed`, `BarriersWhite`, `ConePoints`, `PickupPoints` (`PrefabSpawner`) | add a child object = new spawn point |
| Night car brightness / colour visibility | `Assets/Resources/VisualUpgradeConfiguration` | Car Night Emission, Car Night Fill |
| Headlights (intensity, range, angle, colour, shadows) | `VisualUpgradeConfiguration` | Headlights section |
| Brake / rear light intensity | `VisualUpgradeConfiguration` | Rear Lights and Brake Lights |
| Street light spacing / height / intensity / range / colour / shadows | `VisualUpgradeConfiguration` | Street Lights - City |
| Tree spacing / scale / road clearance | `VisualUpgradeConfiguration` | City Vegetation |
| Max real-time street lamps, night shadow distance | `VisualUpgradeConfiguration` | Performance |
| Showroom car rotation speed | `VisualUpgradeConfiguration` | Car Selection UI |
| Apply car stats to driving (optional) | `VisualUpgradeConfiguration` | Gameplay Integration (off by default) |
| Import a real 3D car model | `VisualUpgradeConfiguration` | Imported Vehicle Models |
| Building facade lights (count, intensity, range, colour) | `VisualUpgradeConfiguration` | Building Lights |
| Night road brightness | `VisualUpgradeConfiguration` | Performance > Night Road Brightness |
| Race-day / night choice | Track Selection scene -> Race Setup panel -> TOGGLE button (or N there) | PlayerPrefs `speedrush.night` |
| Minimap look (size, colours, dot size, refresh) | Gameplay scene -> `HUD Canvas` -> `Minimap` -> `RaceMinimap` | every field |
| Car preview camera / stage | Track Selection scene -> `TrackSelection Canvas` -> `TrackSelectionManager` | Car Preview Camera / Stage |

## Editor tools (menu **SpeedRush**)
* Setup > Run Full Setup / Bake UI Into Current Scene / Organize Gameplay Hierarchy / Sync Build Settings
* Validate > Validate Current Scene / Prefabs And Configuration Assets / All Scenes
* Inspector buttons: RaceManager (Validate Setup, Validate Checkpoint Order, Preview AI Configuration, Find Missing References),
  CarController (Reset Values To Original Defaults), WaypointPath, PrefabSpawner, AIConfiguration, GameConfiguration.

## Notes
* The pause panel is switched off by the game when the scene starts, and the Main Menu shows only the main panel. In the
  Scene View all panels are visible so you can edit them.
* Scene-specific objects (waypoints, checkpoints, grid) cannot be stored in a project asset, so they stay in each scene.
