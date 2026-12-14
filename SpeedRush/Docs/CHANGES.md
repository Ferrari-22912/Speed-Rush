# Modified and new files

## New
* `Assets/Scripts/Config/` - CarConfiguration, RaceConfiguration, AIConfiguration (+ AIOpponentSettings), AudioConfiguration,
  CameraConfiguration, GameConfiguration, TrackConfiguration
* `Assets/GameSettings/` - CarConfiguration, RaceConfiguration, AIConfiguration, AudioConfiguration, CameraConfiguration,
  GameConfiguration, Track_City, Track_Mountain, Track_Desert (.asset)
* `Assets/Editor/SpeedRushSetup.cs`, `SpeedRushValidator.cs`, `SpeedRushInspectors.cs`
* `README.md`, `Docs/*.md`

## Modified scripts
CarController, CarDamage, CameraFollow, CarAudio, AudioManager, AICarController, RaceManager, RaceUIManager, GameManager,
TrackSelectionManager, ResultsManager, MainMenuManager, PrefabSpawner, WaypointPath, RepairPickup, RuntimeUI.

## Modified data
* `PlayerCar.prefab`, `AICar.prefab` - CarController -> CarConfiguration asset
* All 3 gameplay scenes - RaceManager (old hard-coded AI arrays/laps/time removed, Track Configuration assigned),
  CameraFollow -> CameraConfiguration
* All 6 scenes - AudioManager -> AudioConfiguration
* Preview PNGs live in `Assets/Resources/Previews/` (used by the safety-net UI)

## Test status (honest)
Checked here (no Unity available): YAML syntax of every scene/prefab/asset, every GUID reference resolves, no duplicate GUIDs,
all new fields in assets match the C# field names, default values equal the originals, C# reviewed by hand for Unity 2018.2 /
C# 4 compatibility.
**NOT run here:** compilation, Play Mode, the six scenes, Windows build, the one-click setup. Run
SpeedRush > Validate > Validate All Scenes after opening the project and report any Console error.

## Visual upgrade (latest)
* New `Assets/Scripts/Config/VisualUpgradeConfiguration.cs` + `Assets/Resources/VisualUpgradeConfiguration.asset`
  (all new settings in one Inspector asset).
* New `Assets/Scripts/LoadingScreen.cs` (branded async loading overlay).
* Modified: `CarProfile.cs` (7 BMW series cars, 7 body styles, category + stats), `CarVisualBuilder.cs`
  (style proportions, night car colours, headlights, configurable brake lights, imported-model hook),
  `EnvironmentEnhancer.cs` (street light pooling, road clearance, spacing/scale/colour config),
  `CarController.cs` (optional stat application, off by default), `MainMenuManager.cs` (stats card,
  showroom turntable), `GameManager.cs` (loading screen on scene change).
* No scene or prefab was modified. Full report: `Docs/VISUAL_UPGRADE.md`.
* Compiled against the Unity 2018.2.9f1 assemblies: OK. Play Mode / build not run (no Unity here).
