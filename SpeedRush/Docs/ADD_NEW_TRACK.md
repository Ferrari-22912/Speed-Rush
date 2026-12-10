# Add a new track

1. Duplicate a gameplay scene (e.g. `Gameplay_Desert.unity`) and rename it, e.g. `Gameplay_Snow.unity`.
2. Edit the road, waypoints (`Waypoints`), checkpoints (`CheckpointPoints`), grid (`GridPoints`), obstacles and pickups.
   Then drag the objects into the matching lists on `RaceManager` / `WaypointPath` and press **Validate Setup**.
3. Create the track asset: Project window > Create > Speed Rush > Track Configuration. Set Display Name, Scene Name
   (exactly the scene name), Difficulty, Preview Image, and the Race / AI Configuration assets.
4. Open `Assets/GameSettings/GameConfiguration`, add the new Track Configuration to **Tracks**, press **Sync Build Settings**.
5. On the new scene's `RaceManager` set **Track Configuration** to the new asset.
6. If the new scene has no HUD yet, run SpeedRush > Setup > Bake UI Into Current Scene (only needed for scenes that
   were not duplicated from an already-baked gameplay scene).

Track Selection reads the list at runtime, so no C# change is needed.
