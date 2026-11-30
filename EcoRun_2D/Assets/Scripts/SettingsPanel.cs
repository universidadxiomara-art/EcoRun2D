using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Panel de Ajustes estilo pixel art. Se crea solo por código: SettingsPanel.Open();
public class SettingsPanel : MonoBehaviour
{
    private static SettingsPanel instance;

    public static bool IsOpen
    {
        get { return instance != null && instance.root != null && instance.root.activeSelf; }
    }

    public static void Open()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("SettingsPanel (runtime)");
            instance = go.AddComponent<SettingsPanel>();
            instance.Build();
        }
        instance.Show();
    }

    public static void Close()
    {
        if (instance != null) instance.Hide();
    }

    // ---- Colores ----
    private static readonly Color Dark = new Color(0.16f, 0.08f, 0.03f, 1f);
    private static readonly Color Wood = new Color(0.55f, 0.35f, 0.15f, 1f);
    private static readonly Color WoodDark = new Color(0.34f, 0.20f, 0.08f, 1f);
    private static readonly Color Paper = new Color(0.96f, 0.89f, 0.72f, 1f);
    private static readonly Color Green = new Color(0.40f, 0.85f, 0.20f, 1f);
    private static readonly Color GreenDark = new Color(0.05f, 0.28f, 0.08f, 1f);
    private static readonly Color Tan = new Color(0.82f, 0.58f, 0.30f, 1f);
    private static readonly Color Red = new Color(0.85f, 0.20f, 0.20f, 1f);

    private GameObject root;
    private RectTransform panelRect;
    private Slider sfxSlider, musicSlider;
    private Image[] sizeFaces = new Image[3];
    private TMP_FontAsset font;
    private float lastTick;

    // ================= Construcción =================
    private void Build()
    {
        // Fuente pixel opcional: si pones un TMP Font Asset llamado "PixelFont" en Assets/Resources, lo usa
        font = Resources.Load<TMP_FontAsset>("PixelFont");

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        root = new GameObject("SettingsUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform rootRect = (RectTransform)root.transform;

        // Fondo oscuro que bloquea los clics de atrás
        Image dim = MakeImage(rootRect, "Dim", new Color(0f, 0f, 0f, 0.6f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dim.raycastTarget = true;

        // Panel
        GameObject pg = new GameObject("Panel", typeof(RectTransform));
        pg.transform.SetParent(root.transform, false);
        panelRect = (RectTransform)pg.transform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(1000f, 760f);

        MakeSteppedBox(panelRect, new Color(0f, 0f, 0f, 0.45f), 0f, 16f, new Vector2(12f, -12f));
        MakeSteppedBox(panelRect, Dark, 0f, 16f, Vector2.zero);
        MakeSteppedBox(panelRect, Wood, 6f, 16f, Vector2.zero);
        MakeSteppedBox(panelRect, WoodDark, 34f, 8f, Vector2.zero);
        MakeSteppedBox(panelRect, Paper, 40f, 8f, Vector2.zero);

        // Título
        GameObject plate = new GameObject("TitlePlate", typeof(RectTransform));
        plate.transform.SetParent(panelRect, false);
        RectTransform pr = (RectTransform)plate.transform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1f);
        pr.pivot = new Vector2(0.5f, 0.5f);
        pr.anchoredPosition = new Vector2(0f, 0f);
        pr.sizeDelta = new Vector2(520f, 110f);
        MakeSteppedBox(pr, GreenDark, 0f, 10f, Vector2.zero);
        MakeSteppedBox(pr, Green, 6f, 10f, Vector2.zero);
        TMP_Text title = MakeText(pr, "Title", 60f, GreenDark, true, TextAlignmentOptions.Center);
        title.text = "AJUSTES";
        Stretch(title.rectTransform, Vector2.zero, Vector2.zero);

        // Botón cerrar (X roja)
        Image closeFace;
        Button close = MakeButton(panelRect, "Close", new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(10f, 10f), new Vector2(96f, 96f), Red, Dark, "X", 60f, Color.white, out closeFace);
        close.onClick.AddListener(Hide);

        // Fila 1: Sonido
        MakeLabel("SONIDO", -250f);
        sfxSlider = MakeSlider(-250f, GetSfx(), OnSfxChanged);

        // Fila 2: Música
        MakeLabel("MÚSICA", -400f);
        musicSlider = MakeSlider(-400f, GetMusic(), OnMusicChanged);

               // Fila 3: Texto (A pequeña, A mediana, A grande)
        MakeLabel("TEXTO", -540f);
        string[] captions = { "Pequeño", "Normal", "Grande" };
        float[] letterSizes = { 36f, 54f, 76f };
        for (int i = 0; i < 3; i++)
        {
            int captured = i;
            Image face;
            Vector2 pos = new Vector2(430f + i * 160f, -540f);
            Button b = MakeButton(panelRect, "Size" + i, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                pos, new Vector2(140f, 110f), Tan, Dark, "A", letterSizes[i], Dark, out face);
            sizeFaces[i] = face;
            b.onClick.AddListener(() => OnSizePressed(captured));

            TMP_Text cap = MakeText(panelRect, "Caption" + i, 28f, Dark, true, TextAlignmentOptions.Center);
            cap.text = captions[i];
            RectTransform cr = cap.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(0f, 1f);
            cr.pivot = new Vector2(0f, 0.5f);
            cr.anchoredPosition = new Vector2(pos.x, -625f);
            cr.sizeDelta = new Vector2(140f, 40f);
        }

        root.SetActive(false);
    }

    private void MakeLabel(string text, float y)
    {
        TMP_Text t = MakeText(panelRect, "Label" + text, 50f, Dark, true, TextAlignmentOptions.Left);
        t.text = text;
        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 0.5f);
        r.anchoredPosition = new Vector2(100f, y);
        r.sizeDelta = new Vector2(320f, 80f);
    }

    private Slider MakeSlider(float y, float initial, UnityEngine.Events.UnityAction<float> onChange)
    {
        GameObject go = new GameObject("Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
        go.transform.SetParent(panelRect, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 0.5f);
        r.anchoredPosition = new Vector2(430f, y);
        r.sizeDelta = new Vector2(470f, 60f);

        Image hit = go.GetComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);   // transparente, solo recibe clics

        // Pista
        MakeImage(r, "TrackOutline", Dark, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -16f), new Vector2(0f, 16f));
        MakeImage(r, "Track", WoodDark, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(4f, -12f), new Vector2(-4f, 12f));

        // Relleno
        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(r, false);
        RectTransform fa = (RectTransform)fillArea.transform;
        fa.anchorMin = new Vector2(0f, 0.5f);
        fa.anchorMax = new Vector2(1f, 0.5f);
        fa.offsetMin = new Vector2(8f, -8f);
        fa.offsetMax = new Vector2(-8f, 8f);
        Image fill = MakeImage(fa, "Fill", Green, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Manija
        GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
        handleArea.transform.SetParent(r, false);
        RectTransform ha = (RectTransform)handleArea.transform;
        ha.anchorMin = Vector2.zero;
        ha.anchorMax = Vector2.one;
        ha.offsetMin = new Vector2(20f, 0f);
        ha.offsetMax = new Vector2(-20f, 0f);

        Image handle = MakeImage(ha, "Handle", Dark, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        handle.rectTransform.sizeDelta = new Vector2(40f, 56f);
        MakeImage(handle.rectTransform, "HandleFace", Green, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
        MakeImage(handle.rectTransform, "HandleLight", new Color(1f, 1f, 1f, 0.35f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(5f, -14f), new Vector2(-5f, -5f));

        Slider s = go.GetComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.wholeNumbers = false;
        s.transition = Selectable.Transition.None;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        s.SetValueWithoutNotify(initial);
        s.onValueChanged.AddListener(onChange);
        return s;
    }

    private Button MakeButton(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
        Color face, Color outline, string label, float fontSize, Color labelColor, out Image faceImage)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;

        Image bg = go.GetComponent<Image>();
        bg.color = outline;
        bg.raycastTarget = true;

        faceImage = MakeImage(r, "Face", face, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
        MakeImage(r, "Light", new Color(1f, 1f, 1f, 0.28f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(5f, -16f), new Vector2(-5f, -5f));
        MakeImage(r, "Shade", new Color(0f, 0f, 0f, 0.25f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(5f, 5f), new Vector2(-5f, 14f));

        TMP_Text t = MakeText(r, "Label", fontSize, labelColor, true, TextAlignmentOptions.Center);
        t.text = label;
        Stretch(t.rectTransform, Vector2.zero, Vector2.zero);

        Button b = go.GetComponent<Button>();
        b.targetGraphic = bg;
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        return b;
    }

    private static void MakeSteppedBox(RectTransform parent, Color c, float inset, float step, Vector2 shift)
    {
        MakeImage(parent, "BoxA", c, Vector2.zero, Vector2.one,
            new Vector2(inset + step, inset) + shift, new Vector2(-(inset + step), -inset) + shift);
        MakeImage(parent, "BoxB", c, Vector2.zero, Vector2.one,
            new Vector2(inset, inset + step) + shift, new Vector2(-inset, -(inset + step)) + shift);
    }

    private static Image MakeImage(Transform parent, string name, Color c, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = aMin;
        r.anchorMax = aMax;
        r.offsetMin = oMin;
        r.offsetMax = oMax;
        Image img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    private static void Stretch(RectTransform r, Vector2 offsetMin, Vector2 offsetMax)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = offsetMin;
        r.offsetMax = offsetMax;
    }

    private TMP_Text MakeText(Transform parent, string name, float size, Color color, bool bold, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = (bold && font == null) ? FontStyles.Bold : FontStyles.Normal;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    // ================= Lógica =================
    private void Show()
    {
        sfxSlider.SetValueWithoutNotify(GetSfx());
        musicSlider.SetValueWithoutNotify(GetMusic());
        RefreshSizeButtons();
        root.SetActive(true);
    }

    private void Hide()
    {
        if (root != null) root.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Update()
    {
        if (!IsOpen) return;
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Hide();
    }

    private float GetSfx() { return AudioManager.instance != null ? AudioManager.instance.sfxVolume : 1f; }
    private float GetMusic() { return AudioManager.instance != null ? AudioManager.instance.musicVolume : 0.3f; }

    private void OnSfxChanged(float v)
    {
        if (AudioManager.instance == null) return;
        AudioManager.instance.SetSfxVolume(v);
        // Pequeño "tic" para que oigas cómo suena el volumen
        if (Time.unscaledTime - lastTick > 0.15f)
        {
            lastTick = Time.unscaledTime;
            AudioManager.instance.PlayClick();
        }
    }

    private void OnMusicChanged(float v)
    {
        if (AudioManager.instance != null) AudioManager.instance.SetMusicVolume(v);
    }

    private void OnSizePressed(int level)
    {
        TextSizeSettings.SetLevel(level);
        RefreshSizeButtons();
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
    }

    private void RefreshSizeButtons()
    {
        for (int i = 0; i < 3; i++)
        {
            if (sizeFaces[i] != null)
                sizeFaces[i].color = (i == TextSizeSettings.Level) ? Green : Tan;
        }
    }
}
