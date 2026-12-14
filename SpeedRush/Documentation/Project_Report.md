# Speed Rush - Project Report
## 1. Title and Introduction
Speed Rush, 3D arcade racing game, Unity 2018.2.9f1, C#, Windows PC. Course: Game Programming Using Unity.
## 2. Game Concept and Objectives
Race 3 AI cars for 3 laps, pass checkpoints in order, avoid damage, finish 1st.
## 3. Gameplay and Controls
W/Up accelerate, S/Down brake/reverse, A/D steer, Space handbrake drift, Esc pause. 3-2-1-GO countdown.
## 4. Screenshots
*[Insert your own screenshots: Main Menu, Track Selection, Gameplay, Pause, Results.]*
## 5. Major Scripts
CarController (WheelCollider physics), PlayerCarController (input), CarDamage (health/collision), AICarController + WaypointPath (AI), RaceManager (countdown, timer, laps, positions, win/lose, restart, spawning), RacerProgress + CheckpointTrigger (ordered checkpoints), CameraFollow, AudioManager + CarAudio, RaceUIManager / MainMenuManager / TrackSelectionManager / ResultsManager (UI), PrefabSpawner, RepairPickup, Obstacle, GameManager, GameInput, CarVisualBuilder + CarMeshFactory (procedural BMW/Mercedes-inspired sports-car visuals), CarProfile/CarCatalog (garage, saved car selection), HudEnhancements (HCI feedback, accessibility, high-contrast HUD), EnvironmentEnhancer + EnvironmentTheme + SkyDome + BuildingEnhancer + VegetationEnhancer + RoadEnhancer (per-track lighting, sky, detailed buildings, natural vegetation, doubled road width), MenuAnimation (menu title pulse and button hover).
## 6. Mechanics
Acceleration/braking, steering, handbrake drift, checkpoints and laps, AI racing, collision damage, speed/position tracking, win/lose, repair pickups, car selection (C/V, saved in PlayerPrefs), high-contrast HUD (H), lap/repair toast feedback and damage vignette, environment enhancement (sky, fog, lighting, detailed buildings, vegetation), doubled road width with widened barriers and gates, day/night mode (N) with an animated transition.
## 7. GameObjects, Prefabs, Physics
8 prefabs. Rigidbody (1200 kg) + 4 WheelColliders per car. Collisions: car-barrier, car-AI, car-cone. Physic materials for car and barriers.
## 8. CCPC Mapping
| CCPC | Problem | Solution | Evidence |
|---|---|---|---|
| CCPC2 Depth of analysis | AI must follow curved tracks | Waypoint steering + corner speed control | AICarController.cs, WaypointPath.cs |
| CCPC3 Depth of knowledge | Stable vehicle physics | Rigidbody + WheelCollider torque/brake/steer, traction control, drift friction | CarController.cs |
| CCPC8 Interdependence | Player, AI, laps, UI, audio, states connected | RaceManager coordinates all systems | Scripts + gameplay |

The HCI design (usability heuristics, accessibility, feedback) is documented separately in `Docs/HCI_DESIGN.md`.
## 9. Testing Summary (fill after you test)
| Test | Result |
|---|---|
| Menu buttons / scenes load | ☐ |
| Driving, brake, drift | ☐ |
| AI laps, checkpoints, lap counter | ☐ |
| Damage, pause, restart, win/lose | ☐ |
| Audio and animations | ☐ |
| Windows build runs | ☐ |
## 10. References
Unity 2018.2 documentation. Audio generated in code; no third-party assets.
