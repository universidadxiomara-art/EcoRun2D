using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botón de nivel del menú: queda apagado hasta desbloquear ese nivel
[RequireComponent(typeof(Button))]
public class LevelButton : MonoBehaviour
{
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private string sceneName = "GameScene";
    [SerializeField] private GameObject lockedHint;   // opcional: "Completa el nivel 1"

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(Play);
    }

    private void OnEnable() { Refresh(); }

    private void Refresh()
    {
        bool unlocked = SaveSystem.LevelUnlocked >= levelNumber;
        button.interactable = unlocked;
        if (lockedHint != null) lockedHint.SetActive(!unlocked);
    }

    private void Play()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // Para probar: clic derecho en el título del componente > Borrar progreso guardado
    [ContextMenu("Borrar progreso guardado")]
    private void ResetProgress()
    {
        SaveSystem.ResetProgress();
        if (button == null) button = GetComponent<Button>();
        Refresh();
    }
}