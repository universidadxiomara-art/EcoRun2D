using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("HUD")]
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private GameObject[] hearts;
    [SerializeField] private GameObject successMessage;
    [SerializeField] private float messageSeconds = 1.2f;
    [SerializeField] private GameObject errorMessage;   // nuevo
    [SerializeField] private TMP_Text errorText;        // nuevo
    [SerializeField] private Image progressFill;        // opcional: barra de avance

    [Header("Pantallas finales")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject nextLevelButton;   // nuevo

    [Header("Puntos")]
    [SerializeField] private int pointsPerCorrect = 50;
    [SerializeField] private int pointsToWin = 250;

    [Header("Ayuda al jugador")]
    [Tooltip("El primer error de la partida no quita vida")]
    [SerializeField] private bool forgiveFirstMistake = true;

    [Header("Nivel (lo llena LevelSetup)")]
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private string nextSceneName = "";

    private int lives, score;
    private bool ended;
    private bool forgiveUsed;
    private Transform player;
    private Coroutine successRoutine, errorRoutine;

    public bool IsEnded => ended;

    private void Awake() { Instance = this; Time.timeScale = 1f; }

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        lives = hearts.Length;
        forgiveUsed = false;
        SetActiveSafe(winPanel, false);
        SetActiveSafe(gameOverPanel, false);
        SetActiveSafe(successMessage, false);
        SetActiveSafe(errorMessage, false);
        UpdateHUD();
    }

    // Lo llama LevelSetup con los datos del nivel
    public void Configure(LevelConfig config)
    {
        levelNumber = config.levelNumber;
        nextSceneName = config.nextSceneName;
        pointsPerCorrect = config.pointsPerCorrect;
        pointsToWin = config.pointsToWin;
        UpdateHUD();
    }

    // Lo llama Bin.cs al hacer clic en una caneca
    public void Deposit(WasteType binType)
    {
        if (ended) return;

        Camera cam = Camera.main;
        float rightEdge = cam.transform.position.x + cam.orthographicSize * cam.aspect;

        WasteItem target = null;
        foreach (WasteItem w in WasteItem.Active)
        {
            float x = w.transform.position.x;
            if (x < player.position.x || x > rightEdge) continue;
            if (target == null || x < target.transform.position.x) target = w;
        }
        if (target == null) return;

        WasteType wasteType = target.type;
        Destroy(target.gameObject);

        if (wasteType == binType)
        {
            score += pointsPerCorrect;
            UpdateHUD();
            ShowTemporarily(successMessage, ref successRoutine);

            if (AudioManager.instance != null) AudioManager.instance.PlaySuccess();

            if (score >= pointsToWin)
            {
                if (AudioManager.instance != null) AudioManager.instance.PlaySuccess();
                EndGame(winPanel, true);
            }
        }
        else
        {
            if (AudioManager.instance != null) AudioManager.instance.PlayError();
            ShowError("Ese residuo va en la caneca " + BinName(wasteType) + ".");
            RemoveLife();
        }
    }

    // Lo llama WasteItem cuando el personaje choca con un residuo
    public void LoseLife()
    {
        if (ended) return;
        ShowError("¡Cuidado! Salta los residuos o clasifícalos antes de tocarlos.");
        RemoveLife();
    }

    private void RemoveLife()
    {
        if (ended) return;

        // El primer error de la partida es gratis (el mensaje explicativo ya se mostró)
        if (forgiveFirstMistake && !forgiveUsed)
        {
            forgiveUsed = true;
            if (errorText != null) errorText.text += " ¡Primer error gratis!";
            return;
        }

        lives--;
        for (int i = 0; i < hearts.Length; i++) hearts[i].SetActive(i < lives);

        if (AudioManager.instance != null) AudioManager.instance.PlayHit();

        if (lives <= 0)
        {
            if (AudioManager.instance != null) AudioManager.instance.PlayGameOver();
            EndGame(gameOverPanel, false);
        }
    }

    // Ajusta los nombres si tu asignación de colores es distinta
    private static string BinName(WasteType type)
    {
        switch (type)
        {
            case WasteType.Blanca: return "BLANCA (aprovechables)";
            case WasteType.Verde:  return "VERDE (orgánicos)";
            case WasteType.Negra:  return "NEGRA (no aprovechables)";
            default:               return "ROJA (peligrosos)";
        }
    }

    private void ShowError(string reason)
    {
        if (errorText != null) errorText.text = reason;
        ShowTemporarily(errorMessage, ref errorRoutine);
    }

    private void ShowTemporarily(GameObject message, ref Coroutine routine)
    {
        if (message == null) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(HideAfterDelay(message));
    }

    private IEnumerator HideAfterDelay(GameObject message)
    {
        message.SetActive(true);
        yield return new WaitForSecondsRealtime(messageSeconds);
        message.SetActive(false);
    }

    private void UpdateHUD()
    {
        if (pointsText != null) pointsText.text = score.ToString();
        if (progressFill != null)
            progressFill.fillAmount = pointsToWin > 0 ? Mathf.Clamp01(score / (float)pointsToWin) : 0f;
    }

    private void EndGame(GameObject panel, bool won)
    {
        ended = true;
        if (successRoutine != null) StopCoroutine(successRoutine);
        if (errorRoutine != null) StopCoroutine(errorRoutine);
        SetActiveSafe(successMessage, false);
        SetActiveSafe(errorMessage, false);

        if (won)
        {
            bool hasNext = !string.IsNullOrEmpty(nextSceneName);
            if (hasNext) SaveSystem.UnlockLevel(levelNumber + 1);   // desbloquea el siguiente nivel
            SetActiveSafe(nextLevelButton, hasNext);
        }

        SetActiveSafe(panel, true);
        Time.timeScale = 0f;
    }

    private static void SetActiveSafe(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }

    public void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

    public void NextLevel()
    {
        Time.timeScale = 1f;
        if (string.IsNullOrEmpty(nextSceneName)) SceneManager.LoadScene(0);
        else SceneManager.LoadScene(nextSceneName);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }
}