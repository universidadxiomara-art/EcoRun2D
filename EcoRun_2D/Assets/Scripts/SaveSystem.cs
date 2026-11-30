using UnityEngine;

// Guarda el progreso con PlayerPrefs (sirve en Windows y WebGL)
public static class SaveSystem
{
    private const string LevelKey = "eco_level_unlocked";

    public static int LevelUnlocked => PlayerPrefs.GetInt(LevelKey, 1);

    public static void UnlockLevel(int level)
    {
        if (level <= LevelUnlocked) return;
        PlayerPrefs.SetInt(LevelKey, level);
        PlayerPrefs.Save();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(LevelKey);
        PlayerPrefs.Save();
    }
}