using UnityEditor;
using UnityEngine;

// Custom Inspectors: the normal fields plus helpful buttons. Editor-only.

[CustomEditor(typeof(RaceManager))]
public class RaceManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        RaceManager rm = (RaceManager)target;
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Effective Settings", EditorStyles.boldLabel);
        RaceConfiguration race = rm.raceConfiguration;
        if (race == null && rm.trackConfiguration != null) race = rm.trackConfiguration.raceConfiguration;
        AIConfiguration ai = rm.aiConfiguration;
        if (ai == null && rm.trackConfiguration != null) ai = rm.trackConfiguration.aiConfiguration;
        string raceText = race != null
            ? "Race rules from '" + race.name + "': " + race.totalLaps + " laps, time limit " + race.timeLimitSeconds + " s. (Edit that asset to change them.)"
            : "No Race Configuration found - default rules (3 laps, 600 s) will be used.";
        string aiText = ai != null
            ? "AI from '" + ai.name + "': " + ai.EnabledCount + " enabled opponent(s). (Edit that asset to add or change them.)"
            : "No AI Configuration found - the race will have no AI opponents.";
        EditorGUILayout.HelpBox(raceText + "\n" + aiText, MessageType.Info);

        EditorGUILayout.LabelField("Tools", EditorStyles.boldLabel);
        if (GUILayout.Button("Validate Setup")) SpeedRushValidator.ValidateRaceManagerButton(rm);
        if (GUILayout.Button("Validate Checkpoint Order")) SpeedRushValidator.ValidateCheckpointOrderButton(rm);
        if (GUILayout.Button("Preview AI Configuration")) SpeedRushValidator.PreviewAI(ai, rm);
        if (GUILayout.Button("Find Missing References")) SpeedRushValidator.FindMissingReferences(rm);
        if (ai != null && GUILayout.Button("Select AI Configuration Asset")) Selection.activeObject = ai;
        if (race != null && GUILayout.Button("Select Race Configuration Asset")) Selection.activeObject = race;
    }
}

[CustomEditor(typeof(WaypointPath))]
public class WaypointPathEditor : Editor
{
    public override void OnInspectorGUI()
    {
        WaypointPath path = (WaypointPath)target;
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Waypoints are normal objects: select one in the Hierarchy and move it in the Scene View. The AI drives them in list order, then returns to the first.", MessageType.Info);

        if (GUILayout.Button("Collect Child Objects As Waypoints"))
        {
            Undo.RecordObject(path, "Collect Waypoints");
            path.CollectChildWaypoints();
            EditorUtility.SetDirty(path);
        }
        if (GUILayout.Button("Add Waypoint At End"))
        {
            Vector3 pos = path.transform.position;
            Quaternion rot = path.transform.rotation;
            if (path.transform.childCount > 0)
            {
                Transform last = path.transform.GetChild(path.transform.childCount - 1);
                pos = last.position + last.forward * 10f;
                rot = last.rotation;
            }
            GameObject go = new GameObject("WP_" + path.transform.childCount);
            Undo.RegisterCreatedObjectUndo(go, "Add Waypoint");
            go.transform.SetParent(path.transform, true);
            go.transform.position = pos;
            go.transform.rotation = rot;
            Undo.RecordObject(path, "Add Waypoint");
            path.CollectChildWaypoints();
            EditorUtility.SetDirty(path);
            Selection.activeGameObject = go;
        }
        if (GUILayout.Button("Validate Waypoints"))
        {
            int bad = 0;
            if (path.waypoints != null) for (int i = 0; i < path.waypoints.Length; i++) if (path.waypoints[i] == null) { bad++; Debug.LogError("[Speed Rush] Waypoint element " + i + " is empty.", path); }
            if (path.Count < 3) { bad++; Debug.LogError("[Speed Rush] At least 3 waypoints are needed.", path); }
            if (bad == 0) Debug.Log("[Speed Rush] Waypoint path OK: " + path.Count + " waypoints.");
        }
    }
}

[CustomEditor(typeof(PrefabSpawner))]
public class PrefabSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        PrefabSpawner sp = (PrefabSpawner)target;
        DrawDefaultInspector();

        int markers = sp.GetMarkers().Count;
        int count = sp.spawnCount > 0 ? Mathf.Min(sp.spawnCount, markers) : markers;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(markers + " spawn point(s) found, " + count + " object(s) will be spawned.\nTo add one, create a child object under this spawner (or use the button below).", MessageType.Info);

        if (GUILayout.Button("Add Spawn Point (child object)"))
        {
            GameObject go = new GameObject("Spawn_" + sp.transform.childCount);
            Undo.RegisterCreatedObjectUndo(go, "Add Spawn Point");
            go.transform.SetParent(sp.transform, false);
            Vector3 p = sp.transform.position;
            if (SceneView.lastActiveSceneView != null) p = SceneView.lastActiveSceneView.pivot;
            go.transform.position = p;
            Selection.activeGameObject = go;
        }
        if (GUILayout.Button("Use Child Objects As Spawn Points List"))
        {
            Undo.RecordObject(sp, "Collect Spawn Points");
            sp.spawnPoints = new Transform[sp.transform.childCount];
            for (int i = 0; i < sp.spawnPoints.Length; i++) sp.spawnPoints[i] = sp.transform.GetChild(i);
            EditorUtility.SetDirty(sp);
        }
        if (GUILayout.Button("Clear Spawn Points List (use children automatically)"))
        {
            Undo.RecordObject(sp, "Clear Spawn Points");
            sp.spawnPoints = new Transform[0];
            EditorUtility.SetDirty(sp);
        }
    }
}

[CustomEditor(typeof(CarController))]
public class CarControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        CarController car = (CarController)target;
        DrawDefaultInspector();

        EditorGUILayout.Space();
        if (car.configuration != null)
            EditorGUILayout.HelpBox("A Car Configuration asset is assigned: its values replace the fields below when the game starts. Edit the asset '" + car.configuration.name + "' to tune the car.", MessageType.Warning);

        if (GUILayout.Button("Reset Values To Original Defaults"))
        {
            if (EditorUtility.DisplayDialog("Reset car values", "Reset every tuning value on this CarController to the original game defaults?\n(Wheel references are not changed.)", "Reset", "Cancel"))
            {
                Undo.RecordObject(car, "Reset Car Values");
                car.ResetToDefaultValues();
                EditorUtility.SetDirty(car);
            }
        }
        if (GUILayout.Button("Validate Wheel References"))
        {
            bool ok = car.frontLeft != null && car.frontRight != null && car.rearLeft != null && car.rearRight != null;
            bool meshes = car.frontLeftMesh != null && car.frontRightMesh != null && car.rearLeftMesh != null && car.rearRightMesh != null;
            if (!ok) Debug.LogError("[Speed Rush] A WheelCollider reference is empty.", car);
            if (!meshes) Debug.LogWarning("[Speed Rush] A wheel mesh reference is empty.", car);
            if (ok && meshes) Debug.Log("[Speed Rush] Wheel references OK.", car);
        }
    }
}

[CustomEditor(typeof(AIConfiguration))]
public class AIConfigurationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        AIConfiguration cfg = (AIConfiguration)target;
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Change the list size, or press the button below, to add opponents. The RaceManager spawns every enabled entry. Each needs a free Grid Point in the scene (Grid Position 1, 2, 3...).", MessageType.Info);

        if (GUILayout.Button("Add Opponent (copy of the last one)"))
        {
            Undo.RecordObject(cfg, "Add AI Opponent");
            AIOpponentSettings n = new AIOpponentSettings();
            if (cfg.opponents.Count > 0)
            {
                AIOpponentSettings last = cfg.opponents[cfg.opponents.Count - 1];
                if (last != null)
                {
                    n.carPrefab = last.carPrefab; n.difficulty = last.difficulty; n.maxSpeedKmh = last.maxSpeedKmh;
                    n.acceleration = last.acceleration; n.braking = last.braking; n.steeringSensitivity = last.steeringSensitivity;
                    n.laneOffset = last.laneOffset; n.cornerSpeedFactor = last.cornerSpeedFactor; n.waypointPathIndex = last.waypointPathIndex;
                    n.carColor = last.carColor; n.gridPosition = last.gridPosition + 1;
                }
            }
            n.aiName = "AI Racer " + (cfg.opponents.Count + 1);
            cfg.opponents.Add(n);
            EditorUtility.SetDirty(cfg);
        }
        if (GUILayout.Button("Preview Opponents (Console)")) SpeedRushValidator.PreviewAI(cfg, null);
    }
}

[CustomEditor(typeof(GameConfiguration))]
public class GameConfigurationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        GameConfiguration cfg = (GameConfiguration)target;
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("To add a track: create the gameplay scene, create a Track Configuration (Assets > Create > Speed Rush), add it to the list above, then press 'Sync Build Settings'.", MessageType.Info);
        if (GUILayout.Button("Validate Tracks")) SpeedRushValidator.ValidateGameConfigurationButton(cfg);
        if (GUILayout.Button("Sync Build Settings")) SpeedRushSetup.SyncBuildSettings();
    }
}
