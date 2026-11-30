using System.Collections.Generic;
using UnityEngine;

// Fondo de playa pixel art con parallax. Se dibuja TODO por código (no necesita sprites).
// Las capas se mueven según la cámara: mientras más lejos, más lento. Así se siente la velocidad.
[DefaultExecutionOrder(100)]
public class BeachParallaxBackground : MonoBehaviour
{
    [Header("Sensación de velocidad")]
    [Tooltip("1 = normal. Súbelo (1.3, 1.6) para que el fondo se sienta más rápido")]
    [SerializeField, Range(0.5f, 2f)] private float parallaxStrength = 1f;
    [Tooltip("Movimiento propio de las nubes (unidades por segundo)")]
    [SerializeField] private float cloudDrift = 0.4f;
    [Tooltip("Movimiento propio del mar (unidades por segundo)")]
    [SerializeField] private float seaDrift = 0.5f;

    [Header("Fondo anterior")]
    [Tooltip("Apaga solos los objetos del fondo viejo (cielo, nubes, decoración del parque)")]
    [SerializeField] private bool hideOldBackground = true;
    [Tooltip("Se apagan los objetos cuyo nombre EMPIECE con alguno de estos textos")]
    [SerializeField] private string[] oldBackgroundNames = { "cielo", "nube", "decoracion" };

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
    private const int HORIZON = 120;   // altura del horizonte
    private const int SHORE = 58;      // altura de la orilla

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
            Debug.LogWarning("BeachParallaxBackground: no encontré una cámara ortográfica.");
            enabled = false;
            return;
        }

        camH = cam.orthographicSize * 2f;
        ppu = TH / camH;
        tileW = TW / ppu;

        if (hideOldBackground) HideOldBackground();

        MakeLayer("Cielo", BuildSky(), 0f, 0f, baseSortingOrder, true);
        MakeLayer("Nubes", BuildClouds(), 0.08f, cloudDrift, baseSortingOrder + 1, false);
        MakeLayer("Isla lejana", BuildIslands(), 0.15f, 0f, baseSortingOrder + 2, false);
        MakeLayer("Mar", BuildSea(), 0.30f, seaDrift, baseSortingOrder + 3, false);
        MakeLayer("Arena", BuildSand(), 0.55f, 0f, baseSortingOrder + 4, false);
        MakeLayer("Palmeras", BuildPalms(), 0.75f, 0f, baseSortingOrder + 5, false);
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
        Color32[] bands =
        {
            C(222, 244, 252), C(186, 230, 250), C(150, 215, 247),
            C(112, 196, 243), C(80, 172, 236), C(58, 148, 226)
        };

        for (int y = 0; y < TH; y++)
        {
            float t = Mathf.Clamp01((y - 90f) / 160f) * (bands.Length - 1);
            int band = Mathf.Min(Mathf.FloorToInt(t), bands.Length - 1);
            float frac = t - band;
            for (int x = 0; x < TW; x++)
            {
                int use = band;
                if (band < bands.Length - 1 && frac > 0.7f && ((x + y) & 1) == 0) use = band + 1;  // degradado pixelado
                b[y * TW + x] = bands[use];
            }
        }

        // Sol con halo
        int sx = 392, sy = 196;
        for (int y = sy - 34; y <= sy + 34; y++)
        {
            for (int x = sx - 34; x <= sx + 34; x++)
            {
                float d = Mathf.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy));
                if (d <= 15f) Px(b, x, y, C(255, 250, 205));
                else if (d <= 21f) Px(b, x, y, C(255, 238, 150));
                else if (d <= 31f && ((x + y) & 1) == 0) Px(b, x, y, C(255, 247, 214));
            }
        }
        return ToTexture(b);
    }

    private Texture2D BuildClouds()
    {
        Color32[] b = new Color32[TW * TH];
        Cloud(b, 70, 200, 1.0f);
        Cloud(b, 200, 168, 0.7f);
        Cloud(b, 320, 216, 1.15f);
        Cloud(b, 450, 182, 0.85f);
        Cloud(b, 150, 236, 0.6f);
        return ToTexture(b);
    }

    private static void Cloud(Color32[] b, int cx, int baseY, float sc)
    {
        Color32 shade = C(190, 216, 242);
        Color32 body = C(255, 255, 255);
        int[,] puffs = { { -34, 6, 14 }, { -14, 14, 20 }, { 10, 12, 22 }, { 32, 6, 15 }, { 0, 4, 16 } };

        for (int i = 0; i < puffs.GetLength(0); i++)
            Disc(b, cx + Mathf.RoundToInt(puffs[i, 0] * sc), baseY + Mathf.RoundToInt(puffs[i, 1] * sc),
                 Mathf.RoundToInt(puffs[i, 2] * sc), shade, baseY);

        for (int i = 0; i < puffs.GetLength(0); i++)
            Disc(b, cx + Mathf.RoundToInt(puffs[i, 0] * sc), baseY + Mathf.RoundToInt(puffs[i, 1] * sc) + 3,
                 Mathf.RoundToInt(puffs[i, 2] * sc), body, baseY + 3);
    }

    private Texture2D BuildIslands()
    {
        Color32[] b = new Color32[TW * TH];
        Island(b, 130, 90, 26);
        Island(b, 235, 45, 12);
        Island(b, 400, 70, 18);
        return ToTexture(b);
    }

    private static void Island(Color32[] b, int cx, int halfW, int h)
    {
        Color32 far = C(104, 160, 176);
        Color32 top = C(136, 188, 192);
        for (int dx = -halfW; dx <= halfW; dx++)
        {
            float k = 1f - (dx * (float)dx) / (halfW * (float)halfW);
            int hh = Mathf.RoundToInt(h * k) + ((((dx * 37) & 7) == 0) ? 1 : 0);
            for (int y = HORIZON - 2; y <= HORIZON + hh; y++)
                Px(b, cx + dx, y, y >= HORIZON + hh - 1 ? top : far);
        }
    }

    private Texture2D BuildSea()
    {
        Color32[] b = new Color32[TW * TH];
        Color32[] bands =
        {
            C(96, 214, 224), C(64, 190, 224), C(44, 160, 214), C(32, 134, 198), C(26, 112, 182)
        };

        for (int y = 40; y <= HORIZON; y++)
        {
            float t = Mathf.Clamp01((y - 40f) / (HORIZON - 40f)) * (bands.Length - 1);
            int band = Mathf.Min(Mathf.FloorToInt(t), bands.Length - 1);
            float frac = t - band;
            for (int x = 0; x < TW; x++)
            {
                int use = band;
                if (band < bands.Length - 1 && frac > 0.7f && ((x + y) & 1) == 0) use = band + 1;
                Color32 col = bands[use];
                if (y >= HORIZON - 1) col = C(150, 212, 236);   // línea clara del horizonte
                b[y * TW + x] = col;
            }
        }

        // Olas
        System.Random rng = new System.Random(77);
        for (int i = 0; i < 100; i++)
        {
            int y = rng.Next(44, HORIZON - 4);
            int x = rng.Next(0, TW);
            int len = 4 + (HORIZON - y) / 8 + rng.Next(0, 4);
            Rect(b, x, y, len, 1, C(196, 240, 252));
            Rect(b, x + 2, y - 1, Mathf.Max(1, len - 3), 1, C(28, 118, 190));
        }

        // Veleros
        Boat(b, 300, HORIZON - 3);
        Boat(b, 70, HORIZON - 9);
        return ToTexture(b);
    }

    private static void Boat(Color32[] b, int x, int y)
    {
        Color32 hull = C(122, 66, 38);
        Color32 sail = C(252, 252, 252);
        Color32 sail2 = C(212, 228, 242);
        Color32 mast = C(70, 44, 30);

        Rect(b, x + 1, y, 12, 1, hull);
        Rect(b, x, y + 1, 14, 2, hull);
        Rect(b, x + 7, y + 3, 1, 20, mast);
        for (int r = 0; r < 18; r++)
        {
            int w = 1 + (17 - r) * 7 / 17;
            Rect(b, x + 6 - w, y + 3 + r, w, 1, sail);
        }
        for (int r = 0; r < 12; r++)
        {
            int w = 1 + (11 - r) * 4 / 11;
            Rect(b, x + 8, y + 3 + r, w, 1, sail2);
        }
    }

    private Texture2D BuildSand()
    {
        Color32[] b = new Color32[TW * TH];
        Color32 sand = C(238, 214, 150);
        Color32 sandLight = C(248, 230, 172);
        Color32 sandDark = C(222, 194, 128);
        Color32 wet = C(208, 178, 118);
        Color32 foam = C(248, 253, 255);
        Color32 foam2 = C(190, 232, 246);

        int[] tops = new int[TW];
        for (int x = 0; x < TW; x++)
        {
            float a = 2f * Mathf.PI * x / TW;
            tops[x] = SHORE + Mathf.RoundToInt(2.5f * Mathf.Sin(a * 3f) + 1.5f * Mathf.Sin(a * 7f + 1f));
            int top = tops[x];
            for (int y = 0; y <= top; y++)
            {
                Color32 c = sand;
                if (y < 18) c = sandDark;
                else if (y < 21 && ((x + y) & 1) == 0) c = sandDark;
                if (y > top - 5) c = wet;
                b[y * TW + x] = c;
            }
        }

        // Granitos de arena
        System.Random rng = new System.Random(5);
        for (int i = 0; i < 700; i++)
        {
            int x = rng.Next(0, TW);
            int y = rng.Next(0, Mathf.Max(1, tops[x] - 6));
            Px(b, x, y, (i & 1) == 0 ? sandLight : sandDark);
        }

        // Espuma en la orilla
        for (int x = 0; x < TW; x++)
        {
            float a = 2f * Mathf.PI * x / TW;
            float v = Mathf.Sin(a * 24f) + Mathf.Sin(a * 9f + 2f);
            int top = tops[x];
            if (v > -0.6f)
            {
                Px(b, x, top + 1, foam);
                if (v > 0.2f) Px(b, x, top + 2, foam);
            }
            if ((x & 1) == 0 && v > -1.2f) Px(b, x, top + 3, foam2);
        }
        return ToTexture(b);
    }

    private Texture2D BuildPalms()
    {
        Color32[] b = new Color32[TW * TH];
        Palm(b, 60, 26, 105, 16f, 1);
        Palm(b, 240, 24, 88, -14f, 2);
        Palm(b, 400, 26, 112, 18f, 3);
        return ToTexture(b);
    }

    private static void Palm(Color32[] b, int x, int baseY, int height, float lean, int seed)
    {
        Color32 trunk = C(150, 100, 58);
        Color32 trunkDark = C(104, 66, 36);
        Color32 trunkLight = C(188, 138, 84);
        Color32 leafLight = C(70, 188, 88);
        Color32 leafMid = C(44, 154, 70);
        Color32 leafDark = C(24, 106, 52);
        Color32 coco = C(92, 56, 30);

        // Tronco curvo
        int topX = x;
        for (int i = 0; i <= height; i++)
        {
            float t = i / (float)height;
            int xx = x + Mathf.RoundToInt(lean * t * t);
            int w = (i < height * 0.15f) ? 6 : (i < height * 0.6f ? 5 : 4);
            Color32 col = (i % 7 == 0) ? trunkDark : trunk;
            Rect(b, xx - w / 2, baseY + i, w, 1, col);
            Px(b, xx - w / 2, baseY + i, trunkLight);
            Px(b, xx - w / 2 + w - 1, baseY + i, trunkDark);
            topX = xx;
        }
        int topY = baseY + height;

        // Hojas: primero la parte oscura (abajo) y luego la clara (arriba)
        float[] angles = { 10f, 40f, 75f, 105f, 140f, 170f, 200f, -20f };
        for (int pass = 0; pass < 2; pass++)
        {
            for (int f = 0; f < angles.Length; f++)
            {
                float a = angles[f] * Mathf.Deg2Rad;
                float len = 40f + ((f * 7 + seed) % 3) * 4f;
                for (float s = 0f; s <= len; s += 1f)
                {
                    float u = s / len;
                    int px = topX + Mathf.RoundToInt(Mathf.Cos(a) * s);
                    int py = topY + Mathf.RoundToInt(Mathf.Sin(a) * s - 1.1f * u * u * len * 0.8f);
                    int r = Mathf.Max(1, Mathf.RoundToInt(3f - 2.5f * u));
                    if (pass == 0) Disc(b, px, py - 2, r, leafDark, 0);
                    else Disc(b, px, py, r, (f % 2 == 0) ? leafLight : leafMid, 0);
                }
            }
        }

        // Cocos
        Disc(b, topX - 3, topY - 5, 2, coco, 0);
        Disc(b, topX + 3, topY - 6, 2, coco, 0);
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