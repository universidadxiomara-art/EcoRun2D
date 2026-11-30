using System.Collections.Generic;
using UnityEngine;

// Fondo de PARQUE pixel art con parallax. Se dibuja TODO por código (no necesita sprites).
// Las capas se mueven según la cámara: mientras más lejos, más lento.
[DefaultExecutionOrder(100)]
public class ParkParallaxBackground : MonoBehaviour
{
    [Header("Sensación de velocidad")]
    [Tooltip("1 = normal. Súbelo (1.3, 1.6) para que el fondo se sienta más rápido")]
    [SerializeField, Range(0.5f, 2f)] private float parallaxStrength = 1f;
    [Tooltip("Movimiento propio de las nubes (unidades por segundo)")]
    [SerializeField] private float cloudDrift = 0.35f;

    [Header("Fondo anterior")]
    [Tooltip("Apaga solos los objetos del fondo viejo (cielo, nubes)")]
    [SerializeField] private bool hideOldBackground = true;
    [Tooltip("Se apagan los objetos cuyo nombre EMPIECE con alguno de estos textos. NO pongas 'decoracion' (son tus árboles y la banca)")]
    [SerializeField] private string[] oldBackgroundNames = { "cielo", "nube" };

    [SerializeField] private int baseSortingOrder = -200;

    private class Layer
    {
        public Transform root;
        public Transform[] tiles;
        public float factor;
        public float drift;
        public bool isStatic;
    }

    private const int TW = 512;        // ancho de cada textura (px)
    private const int TH = 256;        // alto de cada textura (px) = alto de la pantalla
    private const int GROUND = 8;      // todo se "entierra" bajo esta línea (el piso lo tapa)

    private readonly List<Layer> layers = new List<Layer>();
    private Camera cam;
    private float camH, ppu, tileW;

    // ================= Inicio =================
    private void Start()
    {
        cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam == null || !cam.orthographic)
        {
            Debug.LogWarning("ParkParallaxBackground: no encontré una cámara ortográfica.");
            enabled = false;
            return;
        }

        camH = cam.orthographicSize * 2f;
        ppu = TH / camH;
        tileW = TW / ppu;

        if (hideOldBackground) HideOldBackground();

        MakeLayer("Cielo", BuildSky(), 0f, 0f, baseSortingOrder, true);
        MakeLayer("Nubes", BuildClouds(), 0.08f, cloudDrift, baseSortingOrder + 1, false);
        MakeLayer("Colinas lejanas", BuildHills(40, 34, 2, 5, 0f,
                  C(150, 205, 222), C(128, 190, 206), C(112, 174, 196)), 0.15f, 0f, baseSortingOrder + 2, false);
        MakeLayer("Colinas medias", BuildHills(26, 26, 3, 7, 1.7f,
                  C(112, 196, 128), C(84, 172, 108), C(64, 148, 92)), 0.30f, 0f, baseSortingOrder + 3, false);
        MakeLayer("Arboles lejanos", BuildTreeLine(), 0.50f, 0f, baseSortingOrder + 4, false);
    }

    private void HideOldBackground()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            if (t == null || t == transform || t.IsChildOf(transform)) continue;
            string n = t.name.ToLower();
            foreach (string prefix in oldBackgroundNames)
            {
                if (!string.IsNullOrEmpty(prefix) && n.StartsWith(prefix.ToLower()))
                {
                    t.gameObject.SetActive(false);
                    break;
                }
            }
        }
    }

    private void MakeLayer(string layerName, Texture2D tex, float factor, float drift, int order, bool isStatic)
    {
        GameObject go = new GameObject(layerName);
        go.transform.SetParent(transform, false);

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, TW, TH), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        int count = isStatic ? 1 : 4;

        Layer layer = new Layer();
        layer.root = go.transform;
        layer.tiles = new Transform[count];
        layer.factor = factor;
        layer.drift = drift;
        layer.isStatic = isStatic;

        for (int i = 0; i < count; i++)
        {
            GameObject t = new GameObject("Tile " + i);
            t.transform.SetParent(go.transform, false);
            t.transform.localPosition = new Vector3(isStatic ? 0f : (i - 1) * tileW, 0f, 0f);
            t.transform.localScale = new Vector3(1.004f, 1f, 1f);   // evita rayitas entre tiles
            SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            layer.tiles[i] = t.transform;
        }
        layers.Add(layer);
    }

    // ================= Movimiento =================
    private void LateUpdate()
    {
        if (cam == null) return;
        Vector3 c = cam.transform.position;
        float camW = camH * cam.aspect;

        foreach (Layer L in layers)
        {
            if (L.isStatic)
            {
                L.root.position = new Vector3(c.x, c.y, 0f);
                float sx = Mathf.Max(1f, camW / tileW) * 1.01f;   // cubre pantallas muy anchas
                L.tiles[0].localScale = new Vector3(sx, 1f, 1f);
            }
            else
            {
                float f = Mathf.Min(L.factor * parallaxStrength, 0.97f);
                float shift = Mathf.Repeat(c.x * f + Time.time * L.drift, tileW);
                L.root.position = new Vector3(c.x - shift, c.y, 0f);
            }
        }
    }

    // ================= Texturas =================
    private Texture2D BuildSky()
    {
        Color32[] b = new Color32[TW * TH];
        // De abajo (claro) hacia arriba (más intenso)
        Color32[] bands =
        {
            C(200, 246, 255), C(160, 240, 255), C(112, 232, 255),
            C(80, 214, 252), C(56, 196, 246), C(44, 178, 240)
        };

        for (int y = 0; y < TH; y++)
        {
            float t = Mathf.Clamp01((y - 20f) / 220f) * (bands.Length - 1);
            int band = Mathf.Min(Mathf.FloorToInt(t), bands.Length - 1);
            float frac = t - band;
            for (int x = 0; x < TW; x++)
            {
                int use = band;
                if (band < bands.Length - 1 && frac > 0.65f && ((x + y) & 1) == 0) use = band + 1;  // degradado pixelado
                b[y * TW + x] = bands[use];
            }
        }

        // Sol sencillo con halo
        int sx = 410, sy = 205;
        for (int y = sy - 30; y <= sy + 30; y++)
        {
            for (int x = sx - 30; x <= sx + 30; x++)
            {
                float d = Mathf.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy));
                if (d <= 13f) Px(b, x, y, C(255, 252, 214));
                else if (d <= 18f) Px(b, x, y, C(255, 240, 160));
                else if (d <= 27f && ((x + y) & 1) == 0) Px(b, x, y, C(220, 250, 255));
            }
        }
        return ToTexture(b);
    }

    private Texture2D BuildClouds()
    {
        Color32[] b = new Color32[TW * TH];
        Cloud(b, 70, 190, 1.0f);
        Cloud(b, 210, 150, 0.7f);
        Cloud(b, 330, 214, 1.15f);
        Cloud(b, 450, 170, 0.85f);
        Cloud(b, 150, 232, 0.6f);
        return ToTexture(b);
    }

    private static void Cloud(Color32[] b, int cx, int baseY, float sc)
    {
        Color32 outline = C(138, 150, 214);
        Color32 shade = C(196, 208, 242);
        Color32 body = C(240, 246, 255);
        int[,] puffs = { { -34, 6, 14 }, { -14, 14, 20 }, { 10, 12, 22 }, { 32, 6, 15 }, { 0, 4, 16 } };

        for (int i = 0; i < puffs.GetLength(0); i++)       // contorno
            Disc(b, cx + Mathf.RoundToInt(puffs[i, 0] * sc), baseY + Mathf.RoundToInt(puffs[i, 1] * sc),
                 Mathf.RoundToInt(puffs[i, 2] * sc) + 2, outline, baseY - 2);

        for (int i = 0; i < puffs.GetLength(0); i++)       // sombra lila
            Disc(b, cx + Mathf.RoundToInt(puffs[i, 0] * sc), baseY + Mathf.RoundToInt(puffs[i, 1] * sc),
                 Mathf.RoundToInt(puffs[i, 2] * sc), shade, baseY);

        for (int i = 0; i < puffs.GetLength(0); i++)       // cuerpo claro
            Disc(b, cx + Mathf.RoundToInt(puffs[i, 0] * sc), baseY + Mathf.RoundToInt(puffs[i, 1] * sc) + 3,
                 Mathf.RoundToInt(puffs[i, 2] * sc) - 1, body, baseY + 3);
    }

    // Colinas onduladas que se repiten sin cortes (ciclos enteros de seno)
    private Texture2D BuildHills(int baseH, int amp, int cyc1, int cyc2, float phase,
                                 Color32 light, Color32 body, Color32 dark)
    {
        Color32[] b = new Color32[TW * TH];
        for (int x = 0; x < TW; x++)
        {
            float a = 2f * Mathf.PI * x / TW;
            float v = 0.5f + 0.5f * Mathf.Sin(a * cyc1 + phase);
            v += 0.35f * Mathf.Sin(a * cyc2 + phase * 2f);
            int top = baseH + Mathf.RoundToInt(amp * Mathf.Clamp01(v * 0.75f));

            for (int y = 0; y <= top; y++)
            {
                Color32 col = body;
                if (y >= top - 1) col = light;                                    // borde claro
                else if (y >= top - 4 && ((x + y) & 1) == 0) col = light;         // tramado
                else if (y < GROUND + 6) col = dark;                              // base oscura
                b[y * TW + x] = col;
            }
        }
        return ToTexture(b);
    }

    private Texture2D BuildTreeLine()
    {
        Color32[] b = new Color32[TW * TH];
        System.Random rng = new System.Random(21);

        int x = 14;
        int n = 0;
        while (x < TW - 10)
        {
            int h = 34 + rng.Next(0, 22);
            if (n % 3 == 1) RoundTree(b, x, GROUND, 11 + rng.Next(0, 4), h * 6 / 10);
            else Pine(b, x, GROUND, h, 9 + rng.Next(0, 4));
            x += 26 + rng.Next(0, 22);
            n++;
        }
        return ToTexture(b);
    }

    private static void Pine(Color32[] b, int cx, int baseY, int h, int halfW)
    {
        Color32 dark = C(44, 124, 84);
        Color32 mid = C(62, 150, 98);
        Color32 light = C(92, 182, 118);
        Color32 trunk = C(110, 78, 56);

        Rect(b, cx - 1, baseY, 3, 7, trunk);
        int top = baseY + h;
        int start = baseY + 5;
        for (int y = start; y <= top; y++)
        {
            float u = (y - start) / (float)(top - start);
            int w = Mathf.Max(1, Mathf.RoundToInt(halfW * (1f - u)));
            if (((y - start) % 9) > 6) w = Mathf.Max(1, w - 2);   // escalones de las ramas
            for (int dx = -w; dx <= w; dx++)
            {
                Color32 c = dx < -w / 3 ? light : (dx > w / 3 ? dark : mid);
                Px(b, cx + dx, y, c);
            }
        }
    }

    private static void RoundTree(Color32[] b, int cx, int baseY, int r, int trunkH)
    {
        Color32 dark = C(52, 138, 82);
        Color32 mid = C(74, 164, 100);
        Color32 light = C(112, 198, 128);
        Color32 trunk = C(110, 78, 56);

        Rect(b, cx - 1, baseY, 3, trunkH, trunk);
        int cy = baseY + trunkH + r - 2;
        Disc(b, cx, cy, r, dark, 0);
        Disc(b, cx - 1, cy + 1, r - 2, mid, 0);
        Disc(b, cx - 3, cy + 3, Mathf.Max(2, r / 3), light, 0);
    }

    // ================= Utilidades de dibujo =================
    private static Color32 C(int r, int g, int bl)
    {
        return new Color32((byte)r, (byte)g, (byte)bl, 255);
    }

    private static void Px(Color32[] b, int x, int y, Color32 c)
    {
        if (y < 0 || y >= TH) return;
        x = ((x % TW) + TW) % TW;   // se repite sin cortes a los lados
        b[y * TW + x] = c;
    }

    private static void Rect(Color32[] b, int x0, int y0, int w, int h, Color32 c)
    {
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                Px(b, x, y, c);
    }

    private static void Disc(Color32[] b, int cx, int cy, int r, Color32 c, int minY)
    {
        for (int dy = -r; dy <= r; dy++)
        {
            int y = cy + dy;
            if (y < minY) continue;
            int span = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0, r * r - dy * dy)));
            for (int dx = -span; dx <= span; dx++) Px(b, cx + dx, y, c);
        }
    }

    private static Texture2D ToTexture(Color32[] pixels)
    {
        Texture2D t = new Texture2D(TW, TH, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        t.SetPixels32(pixels);
        t.Apply(false, true);
        return t;
    }
}