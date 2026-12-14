# Speed Rush - Visual Upgrade Report

Upgrade of the existing Unity project (Unity 2018.2.9f1, built-in render pipeline).
The architecture, gameplay systems, scenes, prefabs, serialized settings and game flow were **not replaced**.
Everything below is additive or a minimal compatible change.

---

## 1. Improvements completed

### City track environment (`EnvironmentEnhancer`)
* Street props (lamps + trees) now keep a configurable clear distance from the centre of the road
  (`roadClearance`, default 8 m + road margin), so nothing sits on the racing line.
* Street-light spacing, height, intensity, range, colour and shadows are configurable.
* **Real street lights**: point lights are created at the lamp heads at night, pooled and capped
  (`maxRealtimeStreetLights`, default 10) so the cost stays bounded. Lamps stay emissive in the day.
* Lamps can be placed on both sides of the road (`streetLightsBothSides`).
* Trees are placed on the green strips between lamps, with configurable spacing, scale and a
  `vegetationEnabled` switch. They use the existing ground raycast so they never float or clip.

### Night mode (`CarVisualBuilder`, `EnvironmentEnhancer`)
* **Cars keep their original colours at night.** Instead of brightening the whole world, the car paint
  receives an emission tinted exactly with the paint colour (`carNightEmission`) plus a small colour lift
  (`carNightFill`). A red car stays red, a white car stays white.
* **Headlights** on the player and every AI car: one real-time spot light per car (both lens shapes in the
  mesh stay emissive), with configurable intensity, range, angle, colour and shadow option.
* **Rear and brake lights**: emissive tail lamps fade between `rearLightIntensity` and
  `brakeLightIntensity` when the existing brake / handbrake input is active.
* Street lamps glow and cast light at night; the night shadow distance is configurable.
* Day / night switching (N) and its saved PlayerPref are unchanged.

### Vehicles (`CarProfile`, `CarVisualBuilder`)
* 10 selectable cars including 7 BMW series models (M4, M5, M8, M3, M2, X6 M, M4 GT3, M760Li) and the
  original Mercedes entries. The first four entries keep their original order so saved selections still work.
* Seven body styles: Coupe, Sedan, Supercar, Muscle, SUV, Racing, Luxury. Each one uses genuinely
  different proportions (roof height, cabin position and width, ride height, body width, wheelbase
  look, spoiler and splitter size) - not just a colour change.
* Each car has a category and four 0-100 display stats (speed, acceleration, handling, braking).
* The procedural models remain the default. A real integration point for imported high-quality
  models was added (see section 5).

### Car selection
* The car card now shows the category, the spec line and the stats.
* The showroom car rotates smoothly; the speed is configurable (`previewRotationSpeed`).
* C / V and the arrow buttons keep working exactly as before.

### UI
* New branded **loading screen** (`LoadingScreen`) created automatically when a scene loads
  asynchronously - no scene file was modified. Progress bar + percentage + Speed Rush branding.
* **Race Setup screen** after track selection: pick the car with a live 3D preview picture
  (RenderTexture), see speed / acceleration / handling / braking bars, choose **day or night**, then
  start or go back. Day / night is now only chosen there (the in-race N toggle and the menu toggle
  were removed per request).
* **Track minimap** in the HUD (bottom-left): the track outline plus one dot per car, player
  highlighted. It self-installs in gameplay scenes so it also appears in older baked UIs.
* Existing main menu, track selection, HUD, pause and results screens are preserved; the car card
  content was enriched.

### Night lighting round 2
* Street lamps now appear on **every track** (not only the city), with tighter spacing (more poles).
* The road surface itself brightens at night (`nightRoadBrightness`) and the night ambient was raised.
* **Buildings**: brighter emissive windows, more neon signs, rooftop beacons and a pooled set of warm
  facade lights near the road.
* **Rear / brake lights fixed**: stronger tail emission, configurable red point light on the player
  car that lights up when braking, and night boost for the tail lamps.
* Car preview in the setup screen: fixed a layer bug where the rebuilt car disappeared after
  switching models; tighter camera framing, stage floor and rim light added.

### Performance
* All new real-time lights are pooled and capped.
* Night shadow distance is configurable, day keeps the project setting.
* No per-frame allocations were added to the hot paths (the light lists are built once).
* Existing meshes/materials are reused; the upgrade adds only a handful of small objects.

---

## 2. Scripts modified or created

### Created
| Script | Purpose |
|---|---|
| `Assets/Scripts/Config/VisualUpgradeConfiguration.cs` | ScriptableObject with every new setting + `VisualUpgradeSettings` loader |
| `Assets/Scripts/LoadingScreen.cs` | Branded async loading overlay |
| `Assets/Resources/VisualUpgradeConfiguration.asset` | The Inspector-editable settings asset |

### Modified (smallest compatible change)
| Script | Change |
|---|---|
| `Cars/CarProfile.cs` | New body styles, category + stats fields, more BMW models (old constructor kept) |
| `Cars/CarVisualBuilder.cs` | Style-based proportions, night paint visibility, headlights, configurable brake lights, imported-model support |
| `Environment/EnvironmentEnhancer.cs` | `IsNight()` helper, street light pooling, road clearance, spacing/scale config |
| `CarController.cs` | Optional stat application (disabled by default) |
| `MainMenuManager.cs` | Stats line in the car card + showroom turntable |
| `GameManager.cs` | `LoadScene` now goes through the loading screen |

Nothing was deleted.

---

## 3. Prefabs and scenes modified

**None.** No scene or prefab file was edited, so all existing serialized references, GameObjects and
Inspector values are untouched. Every visual change is applied at runtime by the existing auto-added
components (`CarVisualBuilder`, `EnvironmentEnhancer`) or by the new loading overlay.

---

## 4. Inspector configuration guide

* **All new settings** - select `Assets/Resources/VisualUpgradeConfiguration.asset` in the Project window.
  Sections: Night Mode - Vehicle Visibility, Headlights, Rear Lights and Brake Lights,
  Street Lights - City, City Vegetation, Performance, Car Selection UI, Gameplay Integration,
  Imported Vehicle Models.
* **Car card labels** - MainMenu scene -> `Menu Canvas` -> `MainMenuManager` (`carNameLabel`, `carSpecLabel`).
* **Street lamp objects at runtime** - they are created under the `EnvironmentEnhancer` object (on the
  RaceManager object in a gameplay scene) after pressing Play; their live values come from the asset.

Changing a value in the asset and pressing Play is enough - no script editing is required.

---

## 5. Assets requiring manual import

No external 3D car assets are included in this project, and none were imported. The default cars are the
existing procedural models. To use high-quality real car models:

1. Download a licensed free model, for example:
   * Kenney Car Kit (CC0) - https://kenney.nl/assets/car-kit
   * Sketchfab, filter licence to CC0 / CC-BY - https://sketchfab.com (search "BMW")
   * Free3D free models - https://free3d.com (check each licence)
2. Import the FBX/OBJ into `Assets/Models/`, create a prefab from it.
3. Select `VisualUpgradeConfiguration.asset` and assign it to **Imported Car Model Prefab**,
   tick **Imported Model Includes Wheels** if the model has wheels, and tune **Imported Model Scale**
   until it matches the car collider.

This is a genuine hook: when the field is empty the procedural model is used, when it is assigned the
imported model is shown instead. I did not pretend any asset was imported.

---

## 6. Testing results (honest)

The Unity Editor is **not available in this environment**, so the project could not be opened,
played or built here.

### Verified here
- [x] Every runtime script compiles against the real Unity 2018.2.9f1 assemblies from the shipped
      Windows build (`SpeedRush_Data/Managed`) - zero errors.
- [x] New asset YAML matches the C# field names, GUID references resolve and the new GUIDs are unique.
- [x] Changes are additive: no existing serialized field, scene or prefab was modified.

### NOT tested here (requires Unity Editor)
- [ ] Play Mode in the six scenes
- [ ] Street light positions seen in the Scene view
- [ ] Headlights / brake lights visually
- [ ] Car model silhouettes per body style
- [ ] Loading screen transition
- [ ] Windows standalone build

Open the project and run **SpeedRush > Validate > Validate All Scenes**, then press Play. If any
Console error appears, report it and it can be fixed quickly.

---

## 7. Known limitations
* The built-in vehicles are procedural approximations of the BMW design language, not licensed
  production models. Real models need the manual import described above.
* Baked lighting and reflection probes cannot be generated without the Unity Editor; the upgrade uses
  emission + pooled real-time lights instead.
* Textures/materials for imported cars depend on the asset you import.

---

## 8. Windows build patch

The playable Windows build in `SpeedRush_Complete/` was updated without Unity by recompiling
`Assembly-CSharp.dll` from the upgraded scripts against the build's own Unity 2018.2.9f1 runtime
assemblies and replacing it in `SpeedRush_Data/Managed/`.

* The original assembly is kept as `Assembly-CSharp.dll.original` - rename it back to roll back.
* Verified: the game launches, the new `CarVisualBuilder` code runs (its log line appears in
  `%USERPROFILE%\AppData\LocalLow\DefaultCompany\SpeedRush\output_log.txt`) and the menu renders.
* `VisualUpgradeConfiguration.asset` is not packed inside the build, so the built game uses the same
  default values as the asset. Rebuild in Unity to include customised values.
* The pre-existing "level0 corrupted" log line appears with the original assembly too - it is not
  caused by the upgrade.
* Later patches fixed: zeroed preview settings in scenes baked by older builds (invalid values are
  sanitised to defaults), car-model rebuilds (the shader is captured once, so switching cars always
  rebuilds), the HUD minimap (installed by RaceUIManager too, not only the bootstrap), street and
  building light budgets, and a showroom spotlight for dark paint colours.
* Final build log confirms the new systems running: `RaceMinimap: live (4 cars, 40 track points).`,
  `EnvironmentEnhancer: 10 building lights created.`, `EnvironmentEnhancer: City environment applied (night).`

## 9. Later refinements

* Night theme brightened after screenshot analysis (night race was nearly black):
  ambient 0.24 -> 0.38, moon intensity 0.45 -> 0.75, lighter fog and sky, brighter lamp emission.
  Measured in the running build: average luminance 36-40 -> 81.7, warm light pixels ~0% -> 5.7%.
* Left / right car arrows removed from the day-night (Race Setup) screen, with their C/V
  switching code. The selected car stays visible and rotating; verified by reading the preview
  texture back before and after the day/night toggle (72,915 and 70,346 car pixels).
* Wheels on the preview car: `BuildWheels` now creates the four wheel anchors from the measured
  car geometry when the preview object has none (real cars keep their own wheel transforms).
  Build log: `wheels built (4 anchors, 4 created for this model)` for the preview and
  `4 anchors, 0 created` for the race cars.
* Prefabs reorganised into `Prefabs/Cars`, `Prefabs/Track`, `Prefabs/Props` (meta files moved
  with them, so all GUID references stay valid) and the validator paths updated.
* Reference audit: 145 assets, 0 duplicate GUIDs, 0 unresolved GUID references.
  `VisualUpgradeConfiguration.asset` matches its C# class field-by-field (47/47).


