#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Editor ma Play dabane par hamesha MainMenu scene se game shuru hota hai (chahe koi bhi scene khula ho).
/// Menu: SpeedRush > Always Play From Main Menu se on/off kar sakte hain.</summary>
[InitializeOnLoad]
public static class PlayFromMainMenu
{
    const string PrefKey = "SpeedRush_PlayFromMainMenu";
    const string MenuPath = "SpeedRush/Always Play From Main Menu";
    const string ScenePath = "Assets/Scenes/MainMenu.unity";

    static PlayFromMainMenu() { EditorApplication.delayCall += Apply; }

    static bool Enabled { get { return EditorPrefs.GetBool(PrefKey, true); } }

    static void Apply()
    {
        SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        EditorSceneManager.playModeStartScene = (Enabled && scene != null) ? scene : null;
    }

    [MenuItem(MenuPath)]
    static void Toggle() { EditorPrefs.SetBool(PrefKey, !Enabled); Apply(); }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate() { Menu.SetChecked(MenuPath, Enabled); return true; }
}
#endif
