# Add, remove or tune AI opponents

1. In the Project window open `Assets/GameSettings/AIConfiguration`.
2. In the Inspector increase **Opponents > Size** (or press **Add Opponent (copy of the last one)**).
3. Fill the new element:
   * **Enabled** - untick to skip without deleting
   * **Ai Name**, **Car Prefab** (empty = the RaceManager's default AI prefab)
   * **Grid Position** - which `GridPoints` slot (1, 2, 3...; 0 is the player)
   * **Max Speed Kmh, Acceleration, Braking, Steering Sensitivity, Lane Offset, Corner Speed Factor**
   * **Waypoint Path Index** - 0 = main path, 1.. = `RaceManager > Extra Waypoint Paths`
   * **Car Color**, **Difficulty** (label)
4. In each gameplay scene make sure `GridPoints` has enough children and that `RaceManager > Grid Points` lists them
   (a 4th AI needs 5 grid points in total). If a slot is missing the AI is skipped and a warning explains why.
5. Press **Preview AI Configuration** on the RaceManager to print the list, or **Validate Setup** to check it.

The RaceManager spawns every enabled entry and registers it for position tracking, damage, laps and AI navigation.
Original opponents: Easy (100 km/h, lane -2.5), Medium (122, +2.5), Hard (142, 0).
