using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds a detailed sports-car body at runtime (BMW / Mercedes inspired styling) on top of the
/// arcade car prefab: smooth lofted body shell, painted cabin, glass, grille, lights, mirrors,
/// spoiler, diffuser, exhausts and multi-spoke wheels. It is added automatically by CarController.
///
/// The models are procedural (no external car assets), so the project stays self-contained.
/// </summary>
public class CarVisualBuilder : MonoBehaviour
{
    CarBrand brand = CarBrand.BMW;
    string modelName = "BMW M4 Competition";
    CarBodyStyle bodyStyle = CarBodyStyle.Coupe;
    Color paint = new Color(0.05f, 0.22f, 0.58f);
    string specLine = "";

    CarController car;
    Transform carRoot;
    Shader templateShader;
    Material paintMat, glassMat, trimMat, chromeMat, headMat, tailMat, tireMat, rimMat, brakeMat;
    Light headlight;
    Light brakeLight;
    VisualUpgradeConfiguration cfg;
    float nightBlend;

    float r = 0.35f;            // wheel radius
    float frontZ = 1.3f;
    float rearZ = -1.3f;
    float halfTrack = 0.85f;
    float noseZ, tailZ, midZ, bottomY, beltY, roofY, bodyHalfW, cabinFrontZ, cabinRearZ, cabinHalfW, cabinMidZ, roofRearZ, roofFrontZ;

    GameObject bodyRoot;
    readonly System.Collections.Generic.List<GameObject> createdParts = new System.Collections.Generic.List<GameObject>();
    readonly System.Collections.Generic.List<Material> createdMaterials = new System.Collections.Generic.List<Material>();
    float tailGlow = 0.7f;

    bool built;

    /// <summary>True once the first procedural build has run.</summary>
    public bool IsBuilt { get { return built; } }

    void Start()
    {
        if (built) return;
        cfg = VisualUpgradeSettings.Get();
        car = GetComponent<CarController>();
        ResolveProfile();
        MeasureCar();
        Build();
        built = true;
    }

    /// <summary>Rebuilds the visual with another car profile (used by the showroom / garage).</summary>
    public void Rebuild(CarProfile profile)
    {
        Apply(profile);
        // Keep the shader captured on the first build: the renderers that are about to be
        // destroyed are not a reliable source after the first rebuild.
        if (templateShader == null)
        {
            MeshRenderer src = GetComponentInChildren<MeshRenderer>();
            if (src != null && src.sharedMaterial != null) templateShader = src.sharedMaterial.shader;
        }
        if (bodyRoot != null) Destroy(bodyRoot);
        for (int i = 0; i < createdParts.Count; i++) if (createdParts[i] != null) Destroy(createdParts[i]);
        for (int i = 0; i < createdMaterials.Count; i++) if (createdMaterials[i] != null) Destroy(createdMaterials[i]);
        createdParts.Clear();
        createdMaterials.Clear();
        bodyRoot = null;
        headlight = null;
        brakeLight = null;
        MeasureCar();
        Build();
    }

    void Update()
    {
        if (cfg == null) cfg = VisualUpgradeSettings.Get();

        bool night = EnvironmentEnhancer.IsNight();
        nightBlend = Mathf.MoveTowards(nightBlend, night ? 1f : 0f, Time.deltaTime * cfg.nightBlendSpeed);
        ApplyNightVisibility();

        if (car == null || tailMat == null) return;
        bool braking = car.ThrottleAmount < -0.01f || car.HandbrakeActive;
        float nightBoost = 1f + nightBlend * 0.5f;
        float target = (braking ? cfg.brakeLightIntensity : cfg.rearLightIntensity) * nightBoost;
        tailGlow = Mathf.MoveTowards(tailGlow, target, Time.deltaTime * cfg.rearLightFadeSpeed);
        if (tailMat.HasProperty("_EmissionColor"))
            tailMat.SetColor("_EmissionColor", cfg.rearLightColor * tailGlow);

        if (brakeLight != null)
        {
            brakeLight.intensity = braking ? cfg.brakeLightPointIntensity * Mathf.Max(0.4f, nightBlend) : 0f;
            brakeLight.enabled = brakeLight.intensity > 0.02f;
        }
    }

    /// <summary>
    /// Keeps the car's original paint colour recognisable in night mode: an emission
    /// tinted exactly with the paint colour (plus a tiny colour lift) instead of
    /// brightening the whole environment. The headlights fade in at the same time.
    /// </summary>
    void ApplyNightVisibility()
    {
        if (cfg == null) return;

        if (paintMat != null)
        {
            if (paintMat.HasProperty("_EmissionColor"))
            {
                paintMat.EnableKeyword("_EMISSION");
                paintMat.SetColor("_EmissionColor", paint * (cfg.carNightEmission * nightBlend));
            }
            if (paintMat.HasProperty("_Color"))
            {
                Color lifted = Color.Lerp(paint, paint * 1.6f + new Color(0.06f, 0.06f, 0.07f), cfg.carNightFill);
                paintMat.color = Color.Lerp(paint, lifted, nightBlend);
            }
        }

        if (headMat != null && headMat.HasProperty("_EmissionColor"))
        {
            headMat.SetColor("_EmissionColor", new Color(0.85f, 0.92f, 1f) * Mathf.Lerp(0.7f, 1.8f, nightBlend));
        }

        if (headlight != null)
        {
            headlight.intensity = cfg.headlightIntensity * nightBlend;
            headlight.enabled = headlight.intensity > 0.02f;
        }
    }

    void ResolveProfile()
    {
        AICarController ai = GetComponent<AICarController>();
        if (ai != null)
        {
            Color aiPaint = new Color(0.8f, 0.8f, 0.8f);
            if (ai.bodyRenderer != null && ai.bodyRenderer.sharedMaterial != null)
                aiPaint = ai.bodyRenderer.sharedMaterial.color;
            CarProfile p = CarCatalog.ForAIName(ai.racerName, aiPaint);
            Apply(p);
        }
        else
        {
            Apply(CarCatalog.Selected);
        }
    }

    void Apply(CarProfile p)
    {
        brand = p.brand;
        modelName = p.model;
        bodyStyle = p.bodyStyle;
        paint = p.paint;
        specLine = p.specLine;
    }

    void MeasureCar()
    {
        carRoot = transform;
        if (car != null && car.frontLeft != null) r = Mathf.Max(0.15f, car.frontLeft.radius);
        if (car != null && car.frontLeft != null && car.frontRight != null && car.rearLeft != null && car.rearRight != null)
        {
            float fz = (car.frontLeft.transform.localPosition.z + car.frontRight.transform.localPosition.z) * 0.5f;
            float rz = (car.rearLeft.transform.localPosition.z + car.rearRight.transform.localPosition.z) * 0.5f;
            float tx = Mathf.Abs(car.frontLeft.transform.localPosition.x - car.frontRight.transform.localPosition.x);
            frontZ = fz;
            rearZ = rz;
            halfTrack = Mathf.Max(0.5f, tx * 0.5f);
        }

        noseZ = frontZ + r * 2.3f;
        tailZ = rearZ - r * 2.3f;
        midZ = (frontZ + rearZ) * 0.5f;
        bottomY = r * 0.72f;
        beltY = r * 2.22f;
        roofY = r * 3.52f;
        bodyHalfW = halfTrack + r * 0.25f;

        cabinFrontZ = frontZ - r * 1.55f;
        cabinRearZ = bodyStyle == CarBodyStyle.Coupe ? rearZ + r * 0.95f : rearZ - r * 0.15f;
        cabinMidZ = (cabinFrontZ + cabinRearZ) * 0.5f;
        cabinHalfW = bodyHalfW * 0.72f;
        roofRearZ = cabinRearZ + (cabinFrontZ - cabinRearZ) * 0.38f;
        roofFrontZ = cabinRearZ + (cabinFrontZ - cabinRearZ) * 0.66f;

        // Genuinely different proportions per vehicle category.
        switch (bodyStyle)
        {
            case CarBodyStyle.Supercar:
                // low, wide, cab-backward wedge
                roofY = r * 3.10f;
                bodyHalfW *= 1.07f;
                cabinFrontZ -= r * 0.30f;
                cabinRearZ += r * 0.30f;
                cabinHalfW = bodyHalfW * 0.62f;
                break;
            case CarBodyStyle.Muscle:
                // long bonnet, short upright cabin, wide stance
                roofY = r * 3.38f;
                bodyHalfW *= 1.05f;
                cabinFrontZ -= r * 0.60f;
                cabinRearZ += r * 0.10f;
                cabinHalfW = bodyHalfW * 0.68f;
                break;
            case CarBodyStyle.Suv:
                // tall, high-riding, long cabin
                bottomY = r * 1.10f;
                beltY = r * 2.62f;
                roofY = r * 4.35f;
                bodyHalfW *= 1.05f;
                cabinFrontZ += r * 0.10f;
                cabinRearZ -= r * 0.25f;
                cabinHalfW = bodyHalfW * 0.78f;
                break;
            case CarBodyStyle.Racing:
                // wide-body track car, low roof, huge aero
                roofY = r * 3.18f;
                bodyHalfW *= 1.12f;
                cabinFrontZ -= r * 0.15f;
                cabinRearZ += r * 0.05f;
                cabinHalfW = bodyHalfW * 0.64f;
                break;
            case CarBodyStyle.Luxury:
                // long, tall, formal cabin
                roofY = r * 3.72f;
                cabinFrontZ += r * 0.25f;
                cabinRearZ -= r * 0.30f;
                cabinHalfW = bodyHalfW * 0.75f;
                break;
        }
        cabinMidZ = (cabinFrontZ + cabinRearZ) * 0.5f;
        roofRearZ = cabinRearZ + (cabinFrontZ - cabinRearZ) * 0.38f;
        roofFrontZ = cabinRearZ + (cabinFrontZ - cabinRearZ) * 0.66f;
    }

    void Build()
    {
        if (templateShader == null)
        {
            MeshRenderer source = GetComponentInChildren<MeshRenderer>();
            if (source == null || source.sharedMaterial == null)
            {
                Debug.LogWarning("CarVisualBuilder: no source material found - keeping the original car visuals.");
                return;
            }
            templateShader = source.sharedMaterial.shader;
        }

        // Hide the old blocky body (Visual holds no colliders or physics components).
        Transform visual = transform.Find("Visual");
        if (visual != null) visual.gameObject.SetActive(false);

        CreateMaterials();
        if (cfg != null && cfg.importedCarModelPrefab != null)
        {
            GameObject model = Instantiate(cfg.importedCarModelPrefab) as GameObject;
            if (model != null)
            {
                model.name = "ImportedCarModel";
                model.transform.SetParent(carRoot, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * cfg.importedModelScale;
                createdParts.Add(model);
            }
            if (!cfg.importedModelIncludesWheels) BuildWheels();
        }
        else
        {
            BuildBody();
            BuildWheels();
        }
        CreateHeadlights();

        Debug.Log("CarVisualBuilder: " + modelName + " (" + brand + ", " + bodyStyle + ") visual built.");
    }

    /// <summary>
    /// One real-time spot light per car (both lens shapes stay emissive in the mesh).
    /// One lamp keeps the forward-rendering cost low on a laptop while still lighting the road.
    /// </summary>
    void CreateHeadlights()
    {
        if (cfg == null || !cfg.headlightsEnabled) return;

        GameObject go = new GameObject("Headlight");
        go.transform.SetParent(carRoot, false);
        go.transform.localPosition = new Vector3(0f, Mathf.Max(cfg.headlightHeight, bottomY + 0.2f), noseZ + 0.05f);
        go.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);

        Light l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.range = cfg.headlightRange;
        l.spotAngle = cfg.headlightAngle;
        l.color = cfg.headlightColor;
        l.intensity = 0f;
        l.enabled = false;
        l.shadows = cfg.headlightShadows ? LightShadows.Soft : LightShadows.None;
        l.renderMode = LightRenderMode.Auto;

        headlight = l;
        createdParts.Add(go);

        // Small red point light behind the player car - only the player, to stay cheap.
        if (cfg.brakeLightPointLight && GetComponent<PlayerCarController>() != null)
        {
            GameObject rear = new GameObject("BrakeLight");
            rear.transform.SetParent(carRoot, false);
            rear.transform.localPosition = new Vector3(0f, Mathf.Max(0.5f, bottomY + 0.15f), tailZ - 0.35f);
            Light rl = rear.AddComponent<Light>();
            rl.type = LightType.Point;
            rl.range = cfg.brakeLightPointRange;
            rl.color = cfg.rearLightColor;
            rl.intensity = 0f;
            rl.enabled = false;
            rl.shadows = LightShadows.None;
            rl.renderMode = LightRenderMode.Auto;
            brakeLight = rl;
            createdParts.Add(rear);
        }
    }

    void CreateMaterials()
    {
        paintMat = MakeMaterial("Paint", paint, 0.65f, 0.8f, false);
        glassMat = MakeMaterial("Glass", new Color(0.04f, 0.05f, 0.07f), 0.2f, 0.95f, false);
        trimMat = MakeMaterial("Trim", new Color(0.03f, 0.03f, 0.04f), 0.1f, 0.35f, false);
        chromeMat = MakeMaterial("Chrome", new Color(0.82f, 0.83f, 0.85f), 0.95f, 0.9f, false);
        headMat = MakeMaterial("Headlight", new Color(0.85f, 0.92f, 1f), 0.1f, 0.9f, true);
        tailMat = MakeMaterial("Taillight", new Color(0.85f, 0.03f, 0.03f), 0.1f, 0.9f, true);
        tireMat = MakeMaterial("Tire", new Color(0.025f, 0.025f, 0.028f), 0f, 0.25f, false);
        rimMat = MakeMaterial("Rim", new Color(0.62f, 0.63f, 0.65f), 0.85f, 0.8f, false);
        brakeMat = MakeMaterial("Brake", new Color(0.30f, 0.30f, 0.32f), 0.6f, 0.45f, false);
    }

    Material MakeMaterial(string name, Color color, float metallic, float smoothness, bool emissive)
    {
        Material m = new Material(templateShader);
        m.name = name;
        if (m.HasProperty("_Color")) m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (emissive && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 0.7f);
        }
        createdMaterials.Add(m);
        return m;
    }

    // ------------------------------------------------------------------ body

    void BuildBody()
    {
        Transform root = new GameObject("SportsBody").transform;
        root.SetParent(carRoot, false);
        bodyRoot = root.gameObject;

        MeshBuilder body = new MeshBuilder();
        MeshBuilder glass = new MeshBuilder();
        MeshBuilder trim = new MeshBuilder();
        MeshBuilder chrome = new MeshBuilder();
        MeshBuilder head = new MeshBuilder();
        MeshBuilder tail = new MeshBuilder();

        AddBodyShell(body);
        AddCabin(glass, body);
        AddFrontDetails(trim, chrome, head);
        AddRearDetails(trim, chrome, tail, body);
        AddSideDetails(body, trim, chrome);

        CreatePart("BodyPaint", body, paintMat, root);
        CreatePart("Glass", glass, glassMat, root);
        CreatePart("Trim", trim, trimMat, root);
        CreatePart("Chrome", chrome, chromeMat, root);
        CreatePart("Headlights", head, headMat, root);
        CreatePart("Taillights", tail, tailMat, root);
    }

    Vector3[] Ring(float z, float halfWidth, float bottom, float top)
    {
        float corner = Mathf.Min(Mathf.Min(halfWidth * 0.32f, (top - bottom) * 0.32f), 0.14f);
        Vector3[] p = new Vector3[8];
        p[0] = new Vector3(-halfWidth + corner, bottom, z);
        p[1] = new Vector3(halfWidth - corner, bottom, z);
        p[2] = new Vector3(halfWidth, bottom + corner, z);
        p[3] = new Vector3(halfWidth, top - corner, z);
        p[4] = new Vector3(halfWidth - corner, top, z);
        p[5] = new Vector3(-halfWidth + corner, top, z);
        p[6] = new Vector3(-halfWidth, top - corner, z);
        p[7] = new Vector3(-halfWidth, bottom + corner, z);
        return p;
    }

    float ZAt(float f) { return tailZ + (noseZ - tailZ) * f; }

    void AddBodyShell(MeshBuilder b)
    {
        float[] f = { 0f, 0.08f, 0.22f, 0.38f, 0.55f, 0.68f, 0.82f, 0.93f, 1f };
        float[] w = { 0.80f, 0.93f, 0.99f, 1.00f, 0.99f, 1.00f, 0.99f, 0.93f, 0.80f };
        float[] bt = { 0.04f, 0.00f, -0.01f, -0.02f, -0.02f, -0.02f, -0.01f, 0.00f, 0.04f };
        float[] tp = { -0.14f, -0.07f, -0.03f, 0.00f, 0.00f, -0.02f, -0.07f, -0.11f, -0.18f };

        Vector3[][] rings = new Vector3[f.Length][];
        for (int i = 0; i < f.Length; i++)
        {
            float z = ZAt(f[i]);
            rings[i] = Ring(z, bodyHalfW * w[i], bottomY + bt[i] * r, beltY + tp[i] * r);
        }
        b.AddLoft(rings, true, true);
    }

    void AddCabin(MeshBuilder glass, MeshBuilder paint)
    {
        Vector3[][] rings = new Vector3[6][];
        rings[0] = Ring(cabinRearZ - r * 0.35f, cabinHalfW * 0.45f, beltY - r * 0.42f, beltY - r * 0.02f);
        rings[1] = Ring(cabinRearZ, cabinHalfW * 0.75f, beltY - r * 0.42f, beltY + r * 0.10f);
        rings[2] = Ring(roofRearZ, cabinHalfW * 1.00f, beltY - r * 0.42f, roofY);
        rings[3] = Ring(roofFrontZ, cabinHalfW * 1.00f, beltY - r * 0.42f, roofY);
        rings[4] = Ring(cabinFrontZ - r * 0.18f, cabinHalfW * 0.85f, beltY - r * 0.42f, beltY + r * 0.30f);
        rings[5] = Ring(cabinFrontZ, cabinHalfW * 0.60f, beltY - r * 0.42f, beltY + r * 0.03f);
        glass.AddLoft(rings, true, true);

        // painted roof panel
        paint.AddBox(new Vector3(0f, roofY + 0.012f, (roofRearZ + roofFrontZ) * 0.5f),
            new Vector3(cabinHalfW * 1.45f, 0.02f, Mathf.Abs(roofFrontZ - roofRearZ) + 0.12f));

        // A and C pillars, following the glass shell
        float pillarX = cabinHalfW * 0.92f;
        AddBar(paint, new Vector3(-cabinHalfW * 0.55f, beltY + 0.05f, cabinFrontZ - 0.02f), new Vector3(-pillarX, roofY - 0.01f, roofFrontZ), 0.05f, 0.035f);
        AddBar(paint, new Vector3(cabinHalfW * 0.55f, beltY + 0.05f, cabinFrontZ - 0.02f), new Vector3(pillarX, roofY - 0.01f, roofFrontZ), 0.05f, 0.035f);
        AddBar(paint, new Vector3(-cabinHalfW * 0.70f, beltY + 0.05f, cabinRearZ + 0.02f), new Vector3(-pillarX, roofY - 0.01f, roofRearZ), 0.06f, 0.035f);
        AddBar(paint, new Vector3(cabinHalfW * 0.70f, beltY + 0.05f, cabinRearZ + 0.02f), new Vector3(pillarX, roofY - 0.01f, roofRearZ), 0.06f, 0.035f);
    }

    void AddFrontDetails(MeshBuilder trim, MeshBuilder chrome, MeshBuilder head)
    {
        float z = noseZ;
        float noseTop = beltY - r * 0.18f;
        float grilleY = Mathf.Lerp(bottomY, noseTop, 0.52f);

        if (brand == CarBrand.BMW)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                chrome.AddBox(new Vector3(s * 0.15f, grilleY, z + 0.008f), new Vector3(0.27f, 0.19f, 0.02f));
                trim.AddBox(new Vector3(s * 0.15f, grilleY, z + 0.022f), new Vector3(0.23f, 0.15f, 0.02f));
            }
        }
        else
        {
            chrome.AddBox(new Vector3(0f, grilleY, z + 0.008f), new Vector3(0.68f, 0.19f, 0.02f));
            trim.AddBox(new Vector3(0f, grilleY, z + 0.022f), new Vector3(0.64f, 0.15f, 0.02f));
            for (int i = -3; i <= 3; i++)
                chrome.AddBox(new Vector3(i * 0.078f, grilleY, z + 0.034f), new Vector3(0.016f, 0.14f, 0.012f));
        }

        // lower intake and splitter
        trim.AddBox(new Vector3(0f, bottomY + 0.09f, z + 0.012f), new Vector3(1.15f, 0.10f, 0.04f));
        float splitterW = bodyStyle == CarBodyStyle.Racing ? 1.66f : 1.45f;
        trim.AddBox(new Vector3(0f, bottomY + 0.01f, z - 0.02f), new Vector3(splitterW, 0.04f, 0.18f));

        // headlights
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * 0.46f;
            float y = noseTop - 0.05f;
            trim.AddBox(new Vector3(x, y, z + 0.012f), new Vector3(0.31f, 0.08f, 0.03f));
            head.AddBox(new Vector3(x, y, z + 0.028f), new Vector3(0.27f, 0.055f, 0.012f));
            head.AddBox(new Vector3(x + s * 0.11f, y, z + 0.034f), new Vector3(0.022f, 0.06f, 0.012f));
            head.AddBox(new Vector3(x, y + 0.035f, z + 0.034f), new Vector3(0.25f, 0.014f, 0.012f));
        }
    }

    void AddRearDetails(MeshBuilder trim, MeshBuilder chrome, MeshBuilder tail, MeshBuilder paint)
    {
        float z = tailZ;
        float rearTop = beltY - r * 0.12f;

        for (int s = -1; s <= 1; s += 2)
        {
            tail.AddBox(new Vector3(s * 0.47f, rearTop - 0.04f, z - 0.02f), new Vector3(0.38f, 0.09f, 0.05f));
            tail.AddBox(new Vector3(s * 0.40f, rearTop - 0.13f, z - 0.022f), new Vector3(0.18f, 0.04f, 0.03f));
        }
        if (brand == CarBrand.Mercedes)
            tail.AddBox(new Vector3(0f, rearTop - 0.05f, z - 0.016f), new Vector3(0.55f, 0.028f, 0.018f));

        // diffuser
        trim.AddBox(new Vector3(0f, bottomY + 0.06f, z + 0.02f), new Vector3(1.2f, 0.10f, 0.10f));

        // quad exhaust tips
        for (int s = -1; s <= 1; s += 2)
        {
            chrome.AddCylinder(new Vector3(s * 0.35f, bottomY + 0.05f, z - 0.03f), Vector3.forward, 0.045f, 0.06f, 10, true, true);
            chrome.AddCylinder(new Vector3(s * 0.55f, bottomY + 0.05f, z - 0.03f), Vector3.forward, 0.045f, 0.06f, 10, true, true);
        }

        // lip spoiler and badge - bigger on racing and supercar bodies
        float spoilerW = bodyStyle == CarBodyStyle.Racing ? 1.55f : (bodyStyle == CarBodyStyle.Supercar ? 1.38f : 1.25f);
        float spoilerH = bodyStyle == CarBodyStyle.Racing ? 0.10f : 0.03f;
        paint.AddBox(new Vector3(0f, rearTop + 0.02f, z + 0.36f), new Vector3(spoilerW, spoilerH, 0.12f));
        if (bodyStyle == CarBodyStyle.Racing)
        {
            trim.AddBox(new Vector3(-0.65f, rearTop - 0.05f, z + 0.34f), new Vector3(0.05f, 0.12f, 0.10f));
            trim.AddBox(new Vector3(0.65f, rearTop - 0.05f, z + 0.34f), new Vector3(0.05f, 0.12f, 0.10f));
        }
        chrome.AddCylinder(new Vector3(0f, rearTop - 0.18f, z - 0.006f), Vector3.forward, 0.035f, 0.006f, 12, false, true);
    }

    void AddSideDetails(MeshBuilder paint, MeshBuilder trim, MeshBuilder chrome)
    {
        float mirrorZ = cabinFrontZ - 0.08f;
        for (int s = -1; s <= 1; s += 2)
        {
            trim.AddBox(new Vector3(s * (bodyHalfW - 0.01f), bottomY + 0.02f, midZ), new Vector3(0.05f, 0.07f, Mathf.Abs(frontZ - rearZ) * 0.65f));
            chrome.AddBox(new Vector3(s * (bodyHalfW + 0.002f), beltY - 0.20f, midZ), new Vector3(0.012f, 0.012f, 1.5f));

            paint.AddBox(new Vector3(s * (bodyHalfW + 0.10f), beltY + 0.10f, mirrorZ), new Vector3(0.16f, 0.07f, 0.10f));
            trim.AddBox(new Vector3(s * (bodyHalfW + 0.02f), beltY + 0.06f, mirrorZ), new Vector3(0.07f, 0.03f, 0.03f));

            trim.AddBox(new Vector3(s * (bodyHalfW + 0.13f), beltY + 0.10f, mirrorZ + 0.05f), new Vector3(0.05f, 0.045f, 0.12f));
        }
    }

    void AddBar(MeshBuilder b, Vector3 a, Vector3 c, float thickness, float depth)
    {
        Vector3 dir = c - a;
        float len = dir.magnitude;
        if (len < 0.001f) return;
        Quaternion rot = Quaternion.LookRotation(dir);
        b.AddBox((a + c) * 0.5f, new Vector3(thickness, depth, len), rot);
    }

    // ------------------------------------------------------------------ wheels

    void BuildWheels()
    {
        Mesh tireMesh = BuildTireMesh();
        Mesh rimMesh = BuildRimMesh();
        Mesh brakeMesh = BuildBrakeMesh();

        // Wheels created for a preview / showroom car (no prefab wheel objects) live under this root,
        // so transform.Find never reuses them and a rebuild can destroy them cleanly.
        Transform previewWheels = null;
        int created = 0;

        string[] names = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
        for (int i = 0; i < names.Length; i++)
        {
            Transform wheel = transform.Find(names[i]);
            if (wheel == null)
            {
                if (previewWheels == null)
                {
                    previewWheels = new GameObject("PreviewWheels").transform;
                    previewWheels.SetParent(carRoot, false);
                    createdParts.Add(previewWheels.gameObject);
                }
                GameObject wgo = new GameObject(names[i]);
                wgo.transform.SetParent(previewWheels, false);
                float x = (i % 2 == 0) ? -halfTrack : halfTrack;
                float z = (i < 2) ? frontZ : rearZ;
                wgo.transform.localPosition = new Vector3(x, r, z);
                wgo.transform.localRotation = Quaternion.identity;
                wgo.transform.localScale = Vector3.one;
                wheel = wgo.transform;
                created++;
            }

            // hide the old tire / rim meshes but keep the wheel transform (CarController animates it)
            for (int c = wheel.childCount - 1; c >= 0; c--)
            {
                Transform child = wheel.GetChild(c);
                if (child.name == "Tire" || child.name == "Rim") child.gameObject.SetActive(false);
            }

            CreatePart("Tire", tireMesh, tireMat, wheel);
            CreatePart("Rim", rimMesh, rimMat, wheel);
            CreatePart("BrakeDisc", brakeMesh, brakeMat, wheel);
        }

        Debug.Log("CarVisualBuilder: wheels built (" + names.Length + " anchors, " + created + " created for this model).");
    }

    Mesh BuildTireMesh()
    {
        MeshBuilder b = new MeshBuilder();
        float halfWidth = r * 0.34f;
        b.AddCylinder(Vector3.zero, Vector3.right, r, halfWidth, 20, false, false);
        // sidewalls
        b.AddDisc(new Vector3(-halfWidth, 0f, 0f), Vector3.left, r, 20);
        b.AddDisc(new Vector3(halfWidth, 0f, 0f), Vector3.right, r, 20);
        return b.ToMesh("Tire");
    }

    Mesh BuildRimMesh()
    {
        MeshBuilder b = new MeshBuilder();
        float halfWidth = r * 0.34f;
        float rimR = r * 0.64f;
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * (halfWidth + 0.004f);
            Vector3 normal = Vector3.right * s;
            b.AddRing(new Vector3(x, 0f, 0f), normal, rimR, rimR * 0.88f, 18);
            b.AddCylinder(new Vector3(x, 0f, 0f), normal, rimR * 0.18f, 0.012f, 12, true, true);

            for (int k = 0; k < 5; k++)
            {
                float ang = k * 72f;
                float rad = Mathf.Deg2Rad * ang;
                Vector3 dir = new Vector3(0f, Mathf.Cos(rad), Mathf.Sin(rad));
                b.AddBox(new Vector3(x + s * 0.003f, dir.y * rimR * 0.5f, dir.z * rimR * 0.5f),
                    new Vector3(0.03f, rimR * 0.95f, r * 0.09f), Quaternion.Euler(ang, 0f, 0f));
            }
        }
        return b.ToMesh("Rim");
    }

    Mesh BuildBrakeMesh()
    {
        MeshBuilder b = new MeshBuilder();
        b.AddCylinder(Vector3.zero, Vector3.right, r * 0.55f, r * 0.10f, 16, true, true);
        return b.ToMesh("BrakeDisc");
    }

    // ------------------------------------------------------------------ helpers

    void CreatePart(string name, MeshBuilder builder, Material mat, Transform parent)
    {
        if (builder == null || builder.IsEmpty) return;
        CreatePart(name, builder.ToMesh(name), mat, parent);
    }

    void CreatePart(string name, Mesh mesh, Material mat, Transform parent)
    {
        if (mesh == null || mat == null || parent == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        createdParts.Add(go);
    }
}
