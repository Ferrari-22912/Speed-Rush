using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Menu entrance animation: fades the canvas in and gently pulses the title.</summary>
public class MenuAnimation : MonoBehaviour
{
    RectTransform titleRect;
    Text titleText;
    Color titleColor = Color.white;
    CanvasGroup group;
    float time;

    void Start()
    {
        GameObject title = GameObject.Find("Game Title");
        if (title != null)
        {
            titleRect = title.GetComponent<RectTransform>();
            titleText = title.GetComponent<Text>();
            if (titleText != null) titleColor = titleText.color;
        }
        group = gameObject.GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    void Update()
    {
        time += Time.unscaledDeltaTime;

        if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / 0.6f);

        if (titleRect != null)
        {
            float s = 1f + Mathf.Sin(time * 1.8f) * 0.012f;
            titleRect.localScale = new Vector3(s, s, 1f);
        }
        if (titleText != null)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(time * 1.8f);
            titleText.color = Color.Lerp(titleColor, new Color(0.7f, 0.95f, 1f), k);
        }
    }
}

/// <summary>Gently scales a menu button when the mouse hovers over it.</summary>
public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    RectTransform rt;
    Vector3 target = Vector3.one;

    void Awake() { rt = transform as RectTransform; }

    void Update()
    {
        if (rt != null) rt.localScale = Vector3.Lerp(rt.localScale, target, Time.unscaledDeltaTime * 14f);
    }

    public void OnPointerEnter(PointerEventData eventData) { target = Vector3.one * 1.04f; }
    public void OnPointerExit(PointerEventData eventData) { target = Vector3.one; }
}

/// <summary>Pulses the alpha of an Image (used on the track preview frame).</summary>
public class PulseGlow : MonoBehaviour
{
    Image image;
    Color baseColor;
    float speed = 2.4f;

    void Awake()
    {
        image = GetComponent<Image>();
        if (image != null) baseColor = image.color;
    }

    void Update()
    {
        if (image == null) return;
        float k = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed));
        image.color = new Color(baseColor.r, baseColor.g, baseColor.b, k);
    }
}

/// <summary>Quick fade-in for a menu panel when it is opened.</summary>
public class PanelFadeIn : MonoBehaviour
{
    CanvasGroup group;
    float t;

    public static void Play(GameObject go)
    {
        if (go == null) return;
        PanelFadeIn fade = go.GetComponent<PanelFadeIn>();
        if (fade == null) fade = go.AddComponent<PanelFadeIn>();
        fade.Begin();
    }

    void Begin()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        t = 0f;
        enabled = true;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (group != null) group.alpha = Mathf.Clamp01(t / 0.25f);
        if (t >= 0.25f) enabled = false;
    }
}
