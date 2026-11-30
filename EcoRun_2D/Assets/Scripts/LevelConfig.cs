using UnityEngine;

// Configuración de un nivel como archivo: Create > EcoRun > Level Config
[CreateAssetMenu(fileName = "Level1Config", menuName = "EcoRun/Level Config")]
public class LevelConfig : ScriptableObject
{
    public string levelName = "Nivel 1: El parque";
    public int levelNumber = 1;
    public string nextSceneName = "";      // vacío = último nivel
    public int pointsPerCorrect = 50;
    public int pointsToWin = 250;
    public float startSpeed = 6f;
    public float speedGain = 0.05f;
    public float minSpawnInterval = 2f;
    public float maxSpawnInterval = 4f;
}