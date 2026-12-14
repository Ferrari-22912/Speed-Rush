using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Makes sure the HUD minimap exists in gameplay scenes - including scenes baked by an older
/// build where the minimap was not part of the saved UI yet. It keeps retrying until the HUD
/// canvas is available, then adds the map once and goes quiet.
/// </summary>
public class HudUpgradeBootstrap : MonoBehaviour
{
    static HudUpgradeBootstrap instance;
    float timer;
    bool _warnedMissingUi;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (instance != null) return;
        GameObject go = new GameObject("Hud Upgrade Bootstrap");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HudUpgradeBootstrap>();
        Debug.Log("HudUpgradeBootstrap: active.");
    }

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 0.5f;

        // Detect a gameplay scene by its RaceManager instead of a scene name,
        // so it also works for scenes baked by older builds with other names.
        if (FindObjectOfType<RaceManager>() == null) return;
        if (FindObjectOfType<RaceMinimap>() != null) return;

        RaceUIManager ui = FindObjectOfType<RaceUIManager>();
        if (ui == null)
        {
            if (!_warnedMissingUi)
            {
                _warnedMissingUi = true;
                Debug.Log("HudUpgradeBootstrap: HUD not found yet in '" + SceneManager.GetActiveScene().name + "' - will retry.");
            }
            return; // HUD not created yet - try again next tick
        }

        RuntimeUI.BuildMinimap(ui.transform);
        Debug.Log("HudUpgradeBootstrap: minimap added to the HUD.");
    }
}
