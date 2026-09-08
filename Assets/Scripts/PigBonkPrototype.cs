using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class PigBonkPrototype : MonoBehaviour
{
    private CanvasScaler uiScaler;
    private Camera gameCamera;
    private Transform hammer;
    private Transform pig;
    private DynamicJoystick joystick;
    private Vector3 hammerHome = new Vector3(0f, 2.6f, -0.4f);
    private bool striking;
    private int score;
    private Text scoreText;

    private void Awake()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;
        BuildWorld();
        BuildInterface();
    }

    private void Update()
    {
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float portrait = 9f / 16f;
        gameCamera.rect = aspect > portrait
            ? new Rect((1f - portrait / aspect) / 2f, 0f, portrait / aspect, 1f)
            : new Rect(0f, (1f - aspect / portrait) / 2f, 1f, aspect / portrait);
        uiScaler.scaleFactor = Mathf.Max(0.01f, gameCamera.pixelHeight / 1920f);
        if (striking || joystick == null) return;

        Vector2 input = joystick.Value;
        Vector3 target = hammerHome + new Vector3(input.x * 1.9f, 0f, input.y * 2.5f);
        hammer.position = Vector3.Lerp(hammer.position, target, 14f * Time.deltaTime);
        hammer.rotation = Quaternion.identity;
    }

    private void BuildWorld()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
        }
        camera.transform.SetPositionAndRotation(new Vector3(0f, 6.4f, -7.6f), Quaternion.Euler(31f, 0f, 0f));
        gameCamera = camera;
        camera.orthographic = true; camera.orthographicSize = 5.8f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.48f, 0.78f, 0.91f);

        foreach (Light light in FindObjectsByType<Light>())
            light.gameObject.SetActive(false);
        Light sun = new GameObject("Warm Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.color = new Color(1f, 0.91f, 0.76f);
        sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        CreatePrimitive(PrimitiveType.Cube, "Table", new Vector3(0f, -0.35f, 0.15f), new Vector3(6.2f, 0.55f, 7.2f), new Color(0.48f, 0.25f, 0.10f));
        CreatePrimitive(PrimitiveType.Cube, "Table Edge", new Vector3(0f, -0.01f, -3.18f), new Vector3(6.35f, 0.23f, 0.28f), new Color(0.25f, 0.10f, 0.04f));

        pig = new GameObject("Pig").transform;
        pig.position = new Vector3(0f, 0.68f, 1.25f);
        CreatePart(PrimitiveType.Sphere, "Body", pig, Vector3.zero, new Vector3(1.55f, 1.2f, 1.35f), new Color(1f, 0.48f, 0.59f));
        CreatePart(PrimitiveType.Sphere, "Snout", pig, new Vector3(0f, -0.05f, -0.65f), new Vector3(0.75f, 0.48f, 0.32f), new Color(1f, 0.64f, 0.69f));
        CreatePart(PrimitiveType.Sphere, "Eye L", pig, new Vector3(-0.29f, 0.25f, -0.61f), Vector3.one * 0.12f, Color.black);
        CreatePart(PrimitiveType.Sphere, "Eye R", pig, new Vector3(0.29f, 0.25f, -0.61f), Vector3.one * 0.12f, Color.black);
        CreatePart(PrimitiveType.Cube, "Ear L", pig, new Vector3(-0.48f, 0.62f, -0.12f), new Vector3(0.32f, 0.48f, 0.18f), new Color(0.94f, 0.35f, 0.48f)).localRotation = Quaternion.Euler(0f, 0f, -22f);
        CreatePart(PrimitiveType.Cube, "Ear R", pig, new Vector3(0.48f, 0.62f, -0.12f), new Vector3(0.32f, 0.48f, 0.18f), new Color(0.94f, 0.35f, 0.48f)).localRotation = Quaternion.Euler(0f, 0f, 22f);

        hammer = new GameObject("Hammer").transform;
        hammer.position = hammerHome;
        hammer.rotation = Quaternion.identity;
        CreatePart(PrimitiveType.Cylinder, "Handle", hammer, new Vector3(0f, 0.8f, 0f), new Vector3(0.17f, 0.85f, 0.17f), new Color(0.42f, 0.20f, 0.06f));
        CreatePart(PrimitiveType.Cube, "Head", hammer, Vector3.zero, new Vector3(1.15f, 0.58f, 0.65f), new Color(0.18f, 0.20f, 0.23f));
    }

    private void BuildInterface()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject events = new GameObject("EventSystem", typeof(EventSystem));
            System.Type inputModuleType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            events.AddComponent(inputModuleType ?? typeof(StandaloneInputModule));
        }

        Canvas canvas = new GameObject("PigBonk UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = gameCamera;
        canvas.planeDistance = 1f;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        uiScaler = scaler;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        scoreText = MakeText(canvas.transform, "Score", "BONKS  0", 54, TextAnchor.MiddleCenter);
        SetRect(scoreText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(500f, 100f));

        Text hint = MakeText(canvas.transform, "Hint", "Glisse pour viser • Relâche pour frapper", 34, TextAnchor.MiddleCenter);
        SetRect(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(900f, 70f));

        GameObject zone = new GameObject("Dynamic Joystick Zone", typeof(RectTransform), typeof(Image), typeof(DynamicJoystick));
        zone.transform.SetParent(canvas.transform, false);
        RectTransform rect = zone.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        zone.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
        joystick = zone.GetComponent<DynamicJoystick>();
        joystick.Released += BeginStrike;
    }

    private void BeginStrike()
    {
        if (!striking) StartCoroutine(Strike());
    }

    private IEnumerator Strike()
    {
        striking = true;
        Vector3 start = hammer.position;
        Quaternion startRotation = hammer.rotation;
        Vector3 impact = new Vector3(start.x, 0.25f, start.z);
        bool hit = false;
        float duration = 0.14f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float p = t / duration;
            Vector3 next = Vector3.Lerp(start, impact, p);
            hit |= SweepPig(hammer.position, next);
            hammer.position = next;
            hammer.rotation = Quaternion.Lerp(startRotation, Quaternion.identity, p);
            yield return null;
        }

        hit |= SweepPig(hammer.position, impact);
        hammer.position = impact;
        if (hit)
        {
        score++;
        scoreText.text = "BONKS  " + score;
        StartCoroutine(PigSquash());
        Handheld.Vibrate();
        }
        yield return new WaitForSeconds(0.08f);

        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            float p = t / 0.2f;
            hammer.position = Vector3.Lerp(impact, hammerHome, p);
            hammer.rotation = Quaternion.Lerp(Quaternion.identity, Quaternion.identity, p);
            yield return null;
        }
        hammer.position = hammerHome;
        striking = false;
    }

    private bool SweepPig(Vector3 from, Vector3 to)
    {
        Physics.SyncTransforms();
        Vector3 delta = to - from;
        foreach (RaycastHit contact in Physics.BoxCastAll(from,
                     new Vector3(0.575f, 0.29f, 0.325f), delta.normalized,
                     Quaternion.identity, delta.magnitude))
            if (contact.transform.IsChildOf(pig)) return true;
        // Test the actual hammer head volume, not distance to the target centre.
        foreach (Collider candidate in Physics.OverlapBox(hammer.position,
                     new Vector3(0.575f, 0.29f, 0.325f), hammer.rotation))
            if (candidate.transform.IsChildOf(pig)) return true;
        return false;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && joystick != null) joystick.Cancel();
    }

    private IEnumerator PigSquash()
    {
        Vector3 normal = Vector3.one;
        Vector3 squashed = new Vector3(1.22f, 0.58f, 1.22f);
        for (float t = 0f; t < 0.09f; t += Time.deltaTime)
        {
            pig.localScale = Vector3.Lerp(normal, squashed, t / 0.09f);
            yield return null;
        }
        for (float t = 0f; t < 0.18f; t += Time.deltaTime)
        {
            pig.localScale = Vector3.Lerp(squashed, normal, t / 0.18f);
            yield return null;
        }
        pig.localScale = normal;
    }

    private static Transform CreatePrimitive(PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.position = position;
        item.transform.localScale = scale;
        Renderer renderer = item.GetComponent<Renderer>();
        renderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        renderer.material.color = color;
        return item.transform;
    }

    private static Transform CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Color color)
    {
        Transform part = CreatePrimitive(type, name, Vector3.zero, scale, color);
        part.SetParent(parent, false);
        part.localPosition = localPosition;
        return part;
    }

    private static Text MakeText(Transform parent, string name, string value, int size, TextAnchor anchor)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(Text));
        item.transform.SetParent(parent, false);
        Text text = item.GetComponent<Text>();
        text.raycastTarget = false;
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = anchor;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}

public sealed class DynamicJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public Vector2 Value { get; private set; }
    public event System.Action Released;

    private RectTransform baseRect;
    private RectTransform knobRect;
    private int? activePointer;
    private const float Radius = 115f;

    private void Awake()
    {

        baseRect = MakeCircle("Joystick Base", new Color(0.08f, 0.08f, 0.10f, 0.48f), 280f);
        knobRect = MakeCircle("Joystick Knob", new Color(1f, 0.72f, 0.16f, 0.92f), 115f);
        knobRect.SetParent(baseRect, false);
        baseRect.gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointer.HasValue) return;
        activePointer = eventData.pointerId;
        baseRect.gameObject.SetActive(true);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, eventData.position, eventData.pressEventCamera, out Vector2 local);
        baseRect.anchoredPosition = local;
        knobRect.anchoredPosition = Vector2.zero;
        Value = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (activePointer != eventData.pointerId) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            baseRect, eventData.position, eventData.pressEventCamera, out Vector2 delta);
        delta = Vector2.ClampMagnitude(delta, Radius);
        knobRect.anchoredPosition = delta;
        Value = delta / Radius;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (activePointer != eventData.pointerId) return;
        Cancel();
        Released?.Invoke();
    }

    public void Cancel()
    {
        activePointer = null;
        Value = Vector2.zero;
        if (baseRect != null) baseRect.gameObject.SetActive(false);
    }

    private void OnDisable() => Cancel();

    private RectTransform MakeCircle(string objectName, Color color, float size)
    {
        GameObject item = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        item.transform.SetParent(transform, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.sizeDelta = Vector2.one * size;
        Image image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }
}




