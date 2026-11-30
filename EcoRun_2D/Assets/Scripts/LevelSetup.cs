using UnityEngine;
using TMPro;

// Aplica el LevelConfig a la escena al empezar
public class LevelSetup : MonoBehaviour
{
    [SerializeField] private LevelConfig config;
    [SerializeField] private TMP_Text levelLabel;   // opcional

    private void Start()
    {
        if (config == null) { Debug.LogWarning("LevelSetup: falta el LevelConfig"); return; }

        PlayerController2D player = FindAnyObjectByType<PlayerController2D>();
        WasteSpawner spawner = FindAnyObjectByType<WasteSpawner>();

        if (player != null) player.Configure(config.startSpeed, config.speedGain);
        if (spawner != null) spawner.Configure(config.minSpawnInterval, config.maxSpawnInterval);
        if (GameManager.Instance != null) GameManager.Instance.Configure(config);
        if (levelLabel != null) levelLabel.text = config.levelName;
    }
}