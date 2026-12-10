using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click project setup (menu: SpeedRush > Setup).
///  - Bake UI: creates the Canvas / buttons / texts of every scene as real, saved Hierarchy objects.
///  - Organize Hierarchy: groups gameplay scene objects (Lighting, Track, Obstacles, ...).
///  - Sync Build Settings: puts all scenes listed in the GameConfiguration into Build Settings.
/// Editor-only code: nothing here runs in the built game.
/// </summary>
public static class SpeedRushSetup
{
    public const string GameConfigPath = "Assets/GameSettings/GameConfiguration.asset";

    public static readonly string[] AllScenePaths =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/TrackSelection.unity",
        "Assets/Scenes/Gameplay.unity",
        "Assets/Scenes/Gameplay_Mountain.unity",
        "Assets/Scenes/Gameplay_Desert.unity",
        "Assets/Scenes/Results.unity"
    };

    // First entry = group name, the rest = root objects that are moved inside the group.
    static readonly string[][] GroupMap = new string[][]
    {
        new string[] { "Lighting", "Directional Light" },
        new string[] { "Track", "Road" },
        new string[] { "Obstacles", "BarriersRed", "BarriersWhite", "ConePoints" },
        new string[] { "RepairPickups", "PickupPoints" },
        new string[] { "Camera", "Main Camera" },
        new string[] { "Environment", "Decor" }
    };

    // ------------------------------------------------------------------ menu commands

    [MenuItem("SpeedRush/Setup/Run Full Setup (Bake UI + Organize + Build Settings)", false, 1)]
    public static void RunFullSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Speed Rush Setup", "Please stop Play Mode first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string originalScene = SceneManager.GetActiveScene().path;
        int uiBuilt = 0, organized = 0, missing = 0;
        try
        {
            for (int i = 0; i < AllScenePaths.Length; i++)
            {
                string path = AllScenePaths[i];
                if (!File.Exists(path)) { Debug.LogWarning("Speed Rush Setup: scene not found: " + path); missing++; continue; }
                EditorUtility.DisplayProgressBar("Speed Rush Setup", path, (float)i / AllScenePaths.Length);
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                bool changed = false;
                if (BakeUiInActiveScene()) { uiBuilt++; changed = true; }
                if (SceneManager.GetActiveScene().name.StartsWith("Gameplay") && OrganizeActiveGameplayScene()) { organized++; changed = true; }
                if (changed) EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            RuntimeUI.ButtonWirer = null;
        }

        SyncBuildSettings();
        if (!string.IsNullOrEmpty(originalScene) && File.Exists(originalScene)) EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);

        string msg = "UI baked into " + uiBuilt + " scene(s).\nHierarchy organized in " + organized + " gameplay scene(s).\nBuild Settings updated.";
        if (missing > 0) msg += "\n" + missing + " scene(s) were not found - see the Console.";
        msg += "\n\n(Scenes that already contained their UI/groups were left unchanged.)";
        EditorUtility.DisplayDialog("Speed Rush Setup finished", msg, "OK");
    }

    [MenuItem("SpeedRush/Setup/Bake UI Into Current Scene", false, 2)]
    public static void BakeUiCurrentSceneMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetActiveScene();
        try
        {
            if (BakeUiInActiveScene()) { EditorSceneManager.MarkSceneDirty(scene); Debug.Log("Speed Rush: UI created in scene '" + scene.name + "'. Save the scene (Ctrl+S)."); }
            else Debug.Log("Speed Rush: scene '" + scene.name + "' already has its UI (or does not need one).");
        }
        finally { RuntimeUI.ButtonWirer = null; }
    }

    [MenuItem("SpeedRush/Setup/Organize Gameplay Hierarchy (Current Scene)", false, 3)]
    public static void OrganizeCurrentSceneMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.name.StartsWith("Gameplay")) { Debug.LogWarning("Speed Rush: open a Gameplay scene first."); return; }
        if (OrganizeActiveGameplayScene()) { EditorSceneManager.MarkSceneDirty(scene); Debug.Log("Speed Rush: hierarchy organized. Save the scene (Ctrl+S)."); }
        else Debug.Log("Speed Rush: nothing to organize - the scene is already grouped.");
    }

    [MenuItem("SpeedRush/Setup/Sync Build Settings From Game Configuration", false, 4)]
    public static void SyncBuildSettingsMenu() { SyncBuildSettings(); }

    // ------------------------------------------------------------------ baking

    /// <summary>Creates the UI of the active scene (if missing) and stores button clicks as persistent listeners.</summary>
    static bool BakeUiInActiveScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        RuntimeUI.ButtonWirer = delegate (Button b, UnityAction a) { UnityEventTools.AddVoidPersistentListener(b.onClick, a); };
        bool built;
        try { built = RuntimeUI.BuildForScene(scene.name); }
        finally { RuntimeUI.ButtonWirer = null; }

        if (built && scene.name == "TrackSelection")
        {
            TrackSelectionManager m = Object.FindObjectOfType<TrackSelectionManager>();
            GameConfiguration cfg = AssetDatabase.LoadAssetAtPath<GameConfiguration>(GameConfigPath);
            if (m != null && cfg != null) m.gameConfiguration = cfg;
        }
        if (built) EditorSceneManager.MarkSceneDirty(scene);
        return built;
    }

    // ------------------------------------------------------------------ hierarchy

    static GameObject FindRoot(Scene scene, string name)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++) if (roots[i].name == name) return roots[i];
        return null;
    }

    static bool OrganizeActiveGameplayScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool changed = false;
        for (int e = 0; e < GroupMap.Length; e++)
        {
            string[] entry = GroupMap[e];
            GameObject group = FindRoot(scene, entry[0]);
            List<GameObject> toMove = new List<GameObject>();
            for (int j = 1; j < entry.Length; j++)
            {
                GameObject g = FindRoot(scene, entry[j]);
                if (g != null && g != group) toMove.Add(g);
            }
            if (toMove.Count == 0) continue;

            if (group == null)
            {
                group = new GameObject(entry[0]);
                group.transform.position = Vector3.zero;
                group.transform.rotation = Quaternion.identity;
            }
            for (int k = 0; k < toMove.Count; k++) toMove[k].transform.SetParent(group.transform, true);
            changed = true;
        }
        if (changed) EditorSceneManager.MarkSceneDirty(scene);
        return changed;
    }

    // ------------------------------------------------------------------ build settings

    public static string FindScenePath(string sceneName)
    {
        string[] guids = AssetDatabase.FindAssets(sceneName + " t:Scene");
        for (int i = 0; i < guids.Length; i++)
        {
            string p = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (Path.GetFileNameWithoutExtension(p) == sceneName) return p;
        }
        return null;
    }

    public static void SyncBuildSettings()
    {
        GameConfiguration cfg = AssetDatabase.LoadAssetAtPath<GameConfiguration>(GameConfigPath);
        List<string> names = new List<string>();
        names.Add(cfg != null ? cfg.mainMenuScene : "MainMenu");
        names.Add(cfg != null ? cfg.trackSelectionScene : "TrackSelection");
        if (cfg != null && cfg.tracks != null)
        {
            for (int i = 0; i < cfg.tracks.Count; i++) if (cfg.tracks[i] != null) names.Add(cfg.tracks[i].sceneName);
        }
        names.Add(cfg != null ? cfg.resultsScene : "Results");

        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
        List<string> added = new List<string>();
        for (int i = 0; i < names.Count; i++)
        {
            if (string.IsNullOrEmpty(names[i]) || added.Contains(names[i])) continue;
            string path = FindScenePath(names[i]);
            if (path == null) { Debug.LogWarning("Speed Rush: scene '" + names[i] + "' was not found in the project."); continue; }
            list.Add(new EditorBuildSettingsScene(path, true));
            added.Add(names[i]);
        }
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("Speed Rush: Build Settings now contain " + list.Count + " scene(s): " + string.Join(", ", added.ToArray()));
    }
}

/// <summary>Offers the one-click setup the first time the project is opened (only if a scene still lacks its UI).</summary>
[InitializeOnLoad]
public static class SpeedRushFirstRun
{
    static SpeedRushFirstRun() { EditorApplication.delayCall += Check; }

    static string PrefKey { get { return "SpeedRush_SetupPrompted_" + Application.dataPath.GetHashCode(); } }

    static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (EditorPrefs.GetBool(PrefKey, false)) return;
        if (!NeedsSetup()) { EditorPrefs.SetBool(PrefKey, true); return; }

        EditorPrefs.SetBool(PrefKey, true);
        bool run = EditorUtility.DisplayDialog("Speed Rush - one-time setup",
            "The menu / HUD screens are not stored in the scenes yet.\n\n" +
            "Run the setup now? It creates all Canvas objects in the Hierarchy (editable in Scene View), organizes the gameplay scenes and updates Build Settings.\n\n" +
            "You can also run it later from the menu: SpeedRush > Setup > Run Full Setup.",
            "Run Setup", "Later");
        if (run) SpeedRushSetup.RunFullSetup();
    }

    static bool NeedsSetup()
    {
        string menuGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/MainMenuManager.cs");
        if (string.IsNullOrEmpty(menuGuid)) return false;
        string path = "Assets/Scenes/MainMenu.unity";
        if (!File.Exists(path)) return false;
        return !File.ReadAllText(path).Contains(menuGuid);
    }
}
