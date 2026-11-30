using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Tamaño de letra global: P / M / G. Se guarda y se aplica solo en todas las escenas.
public static class TextSizeSettings
{
    private const string KEY = "ecorun_text_size";
    private static readonly float[] scales = { 0.85f, 1f, 1.3f };

    private class BaseSize { public float size, min, max; }
    private static readonly Dictionary<TMP_Text, BaseSize> bases = new Dictionary<TMP_Text, BaseSize>();
    private static int level = 1;

    public static int Level { get { return level; } }
    public static float Scale { get { return scales[level]; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        level = Mathf.Clamp(PlayerPrefs.GetInt(KEY, 1), 0, 2);
        GameObject go = new GameObject("TextSizeRunner");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<TextSizeRunner>();
    }

    public static void SetLevel(int newLevel)
    {
        level = Mathf.Clamp(newLevel, 0, 2);
        PlayerPrefs.SetInt(KEY, level);
        PlayerPrefs.Save();
        ApplyAll(true);
    }

    public static void ApplyAll(bool force = false)
    {
        if (!force && level == 1) return;

        TMP_Text[] all = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        float s = Scale;

        foreach (TMP_Text t in all)
        {
            if (t == null) continue;
            if (t.GetComponentInParent<SettingsPanel>() != null) continue; // el panel de ajustes no se escala

            BaseSize b;
            if (!bases.TryGetValue(t, out b))
            {
                b = new BaseSize { size = t.fontSize, min = t.fontSizeMin, max = t.fontSizeMax };
                bases[t] = b;
            }

            if (t.enableAutoSizing)
            {
                if (!Mathf.Approximately(t.fontSizeMax, b.max * s)) t.fontSizeMax = b.max * s;
                if (!Mathf.Approximately(t.fontSizeMin, b.min * s)) t.fontSizeMin = b.min * s;
            }
            else if (!Mathf.Approximately(t.fontSize, b.size * s))
            {
                t.fontSize = b.size * s;
            }
        }

        List<TMP_Text> dead = new List<TMP_Text>();
        foreach (TMP_Text k in bases.Keys) if (k == null) dead.Add(k);
        foreach (TMP_Text k in dead) bases.Remove(k);
    }
}

// Reaplica el tamaño al cambiar de escena y cada tanto (por textos que se crean luego, como el diálogo)
public class TextSizeRunner : MonoBehaviour
{
    private float timer;

    private void OnEnable() { SceneManager.sceneLoaded += OnLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }

    private void OnLoaded(Scene scene, LoadSceneMode mode) { TextSizeSettings.ApplyAll(); }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer >= 0.3f)
        {
            timer = 0f;
            TextSizeSettings.ApplyAll();
        }
    }
}