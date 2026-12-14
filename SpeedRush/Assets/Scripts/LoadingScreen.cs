using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Branded loading overlay shown while the next scene loads asynchronously.
/// It is created by GameManager.LoadScene, lives in its own DontDestroyOnLoad canvas
/// (so no scene file has to change) and destroys itself when the scene is ready.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    static LoadingScreen instance;

    Canvas canvas;
    RectTransform fill;
    Text statusText;
    AsyncOperation op;
    float shown;
    float minShowTime = 0.35f;
    float shownTime;

    public static void Begin(string sceneName)
    {
        if (instance != null) return;

        GameObject go = new GameObject("Loading Screen");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<LoadingScreen>();
        instance.Build(sceneName);

        instance.op = SceneManager.LoadSceneAsync(sceneName);
        if (instance.op == null)
        {
            // Scene not found for async loading - fall back to the original synchronous load.
            Destroy(go);
            instance = null;
            SceneManager.LoadScene(sceneName);
        }
    }

    void Build(string sceneName)
    {
        GameObject canvasGo = new GameObject("Loading Canvas");
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject bg = NewRect("Background", canvas.transform, 0f, 0f, 1f, 1f);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.015f, 0.025f, 0.055f, 1f);

        GameObject stripe = NewRect("Stripe", canvas.transform, 0.5f - 0.09f, 0.518f, 0.5f + 0.09f, 0.522f);
        stripe.AddComponent<Image>().color = new Color(0.10f, 0.50f, 0.95f, 1f);

        GameObject title = NewRect("Title", canvas.transform, 0.2f, 0.545f, 0.8f, 0.68f);
        Text titleText = title.AddComponent<Text>();
        titleText.font = font;
        titleText.text = "SPEED RUSH";
        titleText.fontSize = 96;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;

        GameObject sub = NewRect("Subtitle", canvas.transform, 0.2f, 0.50f, 0.8f, 0.545f);
        Text subText = sub.AddComponent<Text>();
        subText.font = font;
        subText.text = "LOADING  ·  " + (sceneName ?? "").ToUpperInvariant();
        subText.fontSize = 34;
        subText.alignment = TextAnchor.MiddleCenter;
        subText.color = new Color(0.3f, 0.95f, 1f, 1f);

        GameObject barBg = NewRect("Bar Background", canvas.transform, 0.32f, 0.435f, 0.68f, 0.455f);
        barBg.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.10f);

        GameObject barFill = NewRect("Bar Fill", canvas.transform, 0.32f, 0.435f, 0.32f, 0.455f);
        Image fillImg = barFill.AddComponent<Image>();
        fillImg.color = new Color(0.10f, 0.55f, 0.95f, 1f);
        fill = barFill.GetComponent<RectTransform>();

        GameObject status = NewRect("Status", canvas.transform, 0.2f, 0.39f, 0.8f, 0.43f);
        statusText = status.AddComponent<Text>();
        statusText.font = font;
        statusText.text = "0%";
        statusText.fontSize = 28;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = new Color(0.75f, 0.8f, 0.9f, 1f);
    }

    static GameObject NewRect(string name, Transform parent, float x0, float y0, float x1, float y1)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(x0, y0);
        r.anchorMax = new Vector2(x1, y1);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        return go;
    }

    void Update()
    {
        if (op == null) return;
        shownTime += Time.unscaledDeltaTime;

        float target = Mathf.Clamp01(op.progress / 0.9f);
        shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 2.5f);

        if (fill != null)
        {
            Vector2 max = fill.anchorMax;
            max.x = Mathf.Lerp(0.32f, 0.68f, shown);
            fill.anchorMax = max;
        }
        if (statusText != null) statusText.text = Mathf.RoundToInt(shown * 100f) + "%";

        if (op.isDone && shownTime >= minShowTime)
        {
            Destroy(gameObject);
            instance = null;
        }
    }
}
