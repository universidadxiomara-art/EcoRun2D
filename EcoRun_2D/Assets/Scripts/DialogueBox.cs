using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Diálogo estilo pixel art. Crea su PROPIA interfaz por código al iniciar:
// marco escalonado, sombra dura, placa con el nombre, botón con relieve,
// entrada deslizante, texto que se escribe rápido y "blip" opcional por letra.
public class DialogueBox : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    private static readonly HashSet<string> shown = new HashSet<string>();

    [Header("UI vieja (ya no se usa: se oculta sola)")]
    [SerializeField] private GameObject panel;

    [Header("Configuración de Nivel")]
    [Tooltip("Nombre exacto de la escena donde SÍ debe aparecer el diálogo")]
    [SerializeField] private string allowedSceneName = "GameScene";

    [Header("Contenido del Diálogo")]
    [SerializeField] private string speaker = "Eco";
    [SerializeField, TextArea(2, 5)] private string[] lines;
    [SerializeField] private bool showOnlyOnce = true;

    [Header("Velocidad")]
    [Tooltip("Segundos entre letras. Menor = más rápido (0.008 muy rápido, 0.02 normal)")]
    [SerializeField] private float typingDelay = 0.012f;
    [Tooltip("Duración de la animación de entrada del panel")]
    [SerializeField] private float slideInSeconds = 0.25f;

    [Header("Estilo pixel art (opcional)")]
    [Tooltip("Arrastra aquí un TMP Font Asset pixelado (ej. Press Start 2P / Silkscreen)")]
    [SerializeField] private TMP_FontAsset pixelFont;
    [Tooltip("Sonido corto 'blip' que suena al escribir cada letra")]
    [SerializeField] private AudioClip blipSound;
    [SerializeField, Range(0f, 1f)] private float blipVolume = 0.35f;

    [Header("Colores")]
    [SerializeField] private Color panelBgColor = new Color(0.08f, 0.11f, 0.16f, 1f);
    [SerializeField] private Color borderColor = new Color(0.30f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color speakerColor = new Color(1f, 0.84f, 0.25f, 1f);
    [SerializeField] private Color outlineColor = new Color(0.03f, 0.05f, 0.08f, 1f);

    private const float PX = 6f;       // grosor del "pixel" del marco
    private const float STEP = 12f;    // tamaño de la esquina escalonada
    private const float PANEL_W = 1500f;
    private const float PANEL_H = 340f;
    private const float PANEL_Y = 50f;

    private GameObject root;
    private RectTransform panelRect;
    private AudioSource audioSrc;
    private TMP_Text speakerText, bodyText, nextButtonText;

    private int index;
    private bool isTyping;
    private Coroutine typingRoutine, slideRoutine;

    private void Awake()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        if (!string.IsNullOrEmpty(allowedSceneName) && currentScene != allowedSceneName)
        {
            IsOpen = false;
            if (panel != null) panel.SetActive(false);
            enabled = false;
            return;
        }
    }

    private void Start()
    {
        IsOpen = false;
        if (panel != null) panel.SetActive(false);
        BuildUI();
        root.SetActive(false);
    }

    private void OnDestroy()
    {
        IsOpen = false;
        if (root != null) Destroy(root);
    }

    private void Update()
    {
        if (!IsOpen) return;
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
        {
            OnNextPressed();
        }
    }

    // ================= UI por código =================
    private void BuildUI()
    {
        root = new GameObject("DialogueUI (runtime)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        audioSrc = root.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.spatialBlend = 0f;

        // ---- Panel ----
        GameObject panelGO = new GameObject("Panel", typeof(RectTransform));
        panelGO.transform.SetParent(root.transform, false);
        panelRect = (RectTransform)panelGO.transform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, PANEL_Y);
        panelRect.sizeDelta = new Vector2(PANEL_W, PANEL_H);

        MakeSteppedBox(panelRect, new Color(0f, 0f, 0f, 0.45f), 0f, STEP, new Vector2(10f, -10f)); // sombra dura
        MakeSteppedBox(panelRect, outlineColor, 0f, STEP, Vector2.zero);                           // contorno oscuro
        MakeSteppedBox(panelRect, borderColor, PX, STEP, Vector2.zero);                            // borde verde
        MakeSteppedBox(panelRect, panelBgColor, PX * 2f, STEP, Vector2.zero);                      // fondo

        // línea de brillo superior (detalle de relieve)
        MakeImage(panelRect, "Shine", new Color(1f, 1f, 1f, 0.07f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(PX * 2f + STEP, -(PX * 2f + 4f)), new Vector2(-(PX * 2f + STEP), -PX * 2f));

        // ---- Placa con el nombre ----
        GameObject plate = new GameObject("NamePlate", typeof(RectTransform));
        plate.transform.SetParent(panelRect, false);
        RectTransform pl = (RectTransform)plate.transform;
        pl.anchorMin = pl.anchorMax = new Vector2(0f, 1f);
        pl.pivot = new Vector2(0f, 0f);
        pl.anchoredPosition = new Vector2(50f, -20f);
        pl.sizeDelta = new Vector2(280f, 70f);
        MakeSteppedBox(pl, outlineColor, 0f, 8f, Vector2.zero);
        MakeSteppedBox(pl, speakerColor, PX, 8f, Vector2.zero);

        speakerText = MakeText(pl, "Speaker", 38f, new Color(0.08f, 0.1f, 0.14f), true, TextAlignmentOptions.Center);
        Stretch(speakerText.rectTransform, Vector2.zero, Vector2.zero);

        // ---- Texto del diálogo ----
        bodyText = MakeText(panelRect, "Body", 38f, Color.white, false, TextAlignmentOptions.TopLeft);
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 22f;
        bodyText.fontSizeMax = 40f;
        Stretch(bodyText.rectTransform, new Vector2(60f, 120f), new Vector2(-60f, -45f));

        // ---- Botón con relieve ----
        GameObject btnGO = new GameObject("NextButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(panelRect, false);
        RectTransform btr = (RectTransform)btnGO.transform;
        btr.anchorMin = btr.anchorMax = new Vector2(1f, 0f);
        btr.pivot = new Vector2(1f, 0f);
        btr.anchoredPosition = new Vector2(-50f, 28f);
        btr.sizeDelta = new Vector2(340f, 76f);
        btnGO.GetComponent<Image>().color = outlineColor;   // contorno (también recibe el clic)

        Image face = MakeImage(btr, "Face", borderColor, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        MakeImage(btr, "Light", Color.Lerp(borderColor, Color.white, 0.45f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -12f), new Vector2(-4f, -4f));
        MakeImage(btr, "Shade", Color.Lerp(borderColor, Color.black, 0.35f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(4f, 4f), new Vector2(-4f, 12f));

        Button btn = btnGO.GetComponent<Button>();
        btn.targetGraphic = face;
        btn.onClick.AddListener(OnButtonClicked);

        nextButtonText = MakeText(btr, "Label", 32f, new Color(0.04f, 0.1f, 0.06f), true, TextAlignmentOptions.Center);
        Stretch(nextButtonText.rectTransform, Vector2.zero, Vector2.zero);
    }

    // Rectángulo con esquinas "recortadas" (look pixel): dos rects cruzados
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
        if (pixelFont != null) t.font = pixelFont;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = (bold && pixelFont == null) ? FontStyles.Bold : FontStyles.Normal;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    private void OnButtonClicked()
    {
        // Evita que Espacio/Enter reactiven el botón seleccionado (doble avance)
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        OnNextPressed();
    }

    // ================= Lógica =================
    public void TryOpen()
{
    string key = SceneManager.GetActiveScene().name;
    if (!string.IsNullOrEmpty(allowedSceneName) && key != allowedSceneName) return;
    Open();   // ContextHints lo llama una sola vez por partida
}

    public void Open()
    {
        if (lines == null || lines.Length == 0) return;
        if (GameManager.Instance != null && GameManager.Instance.IsEnded) return;
        if (root == null) BuildUI();

        index = 0;
        IsOpen = true;
        root.SetActive(true);
        Time.timeScale = 0f;

        if (slideRoutine != null) StopCoroutine(slideRoutine);
        if (slideInSeconds > 0f) slideRoutine = StartCoroutine(SlideIn());
        else panelRect.anchoredPosition = new Vector2(0f, PANEL_Y);

        ShowLine();
    }

    private IEnumerator SlideIn()
    {
        Vector2 end = new Vector2(0f, PANEL_Y);
        Vector2 start = new Vector2(0f, -PANEL_H - 90f);
        panelRect.anchoredPosition = start;

        float t = 0f;
        while (t < slideInSeconds)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / slideInSeconds);
            k = 1f - (1f - k) * (1f - k) * (1f - k);   // ease-out
            panelRect.anchoredPosition = Vector2.LerpUnclamped(start, end, k);
            yield return null;
        }
        panelRect.anchoredPosition = end;
    }

    public void OnNextPressed()
    {
        if (!IsOpen) return;

        if (isTyping)
        {
            if (typingRoutine != null) StopCoroutine(typingRoutine);
            isTyping = false;
            if (bodyText != null) bodyText.maxVisibleCharacters = int.MaxValue;
            UpdateButtonLabel();
            return;
        }

        index++;
        if (index >= lines.Length) Close();
        else ShowLine();
    }

    private void ShowLine()
    {
        if (speakerText != null) speakerText.text = speaker.ToUpper();
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeText(lines[index]));
    }

    private IEnumerator TypeText(string fullLine)
    {
        isTyping = true;
        if (nextButtonText != null) nextButtonText.text = "Saltar >>";

        // Se pone todo el texto y se revela letra por letra: así el tamaño no "salta" al escribir
        bodyText.text = fullLine;
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;

        for (int i = 1; i <= total; i++)
        {
            bodyText.maxVisibleCharacters = i;
            char ch = bodyText.textInfo.characterInfo[i - 1].character;

            if (audioSrc != null && blipSound != null && ch != ' ' && i % 2 == 0)
            {
                audioSrc.pitch = Random.Range(0.95f, 1.08f);
                audioSrc.PlayOneShot(blipSound, blipVolume);
            }

            float wait = typingDelay;
            if (ch == '.' || ch == '!' || ch == '?') wait += 0.10f;
            else if (ch == ',' || ch == ':' || ch == ';') wait += 0.04f;
            yield return new WaitForSecondsRealtime(wait);
        }

        bodyText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        UpdateButtonLabel();
    }

    private void UpdateButtonLabel()
    {
        if (nextButtonText != null)
            nextButtonText.text = index >= lines.Length - 1 ? "¡A reciclar!" : "Siguiente >";
    }

    private void Close()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        if (slideRoutine != null) StopCoroutine(slideRoutine);
        isTyping = false;
        IsOpen = false;
        if (root != null) root.SetActive(false);
        Time.timeScale = 1f;
    }
}