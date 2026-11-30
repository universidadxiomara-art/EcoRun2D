using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject creditsPanel;

    private void Start()
    {
        Time.timeScale = 1f;
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);

        // Reproducir la música del menú al iniciar la escena
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayMenuMusic();
        }
    }

    public void PlayGame() 
    { 
        PlayClickSound();
        SceneManager.LoadScene(1); 
    }
    //metodo para configurar sonido/tamaño letra
        public void OpenSettings()
    {
        PlayClickSound();
        SettingsPanel.Open();
    }

    // Métodos originales para Cómo Jugar
    public void ShowHowToPlay() 
    { 
        PlayClickSound();
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true); 
    }
    
    public void HideHowToPlay() 
    { 
        PlayClickSound();
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false); 
    }

    // Alias compatibles por si tus botones llaman a Open/Close
    public void OpenInstructions() { ShowHowToPlay(); }
    public void CloseInstructions() { HideHowToPlay(); }

    // Métodos originales para Créditos
    public void ShowCredits() 
    { 
        PlayClickSound();
        if (creditsPanel != null) creditsPanel.SetActive(true); 
    }
    
    public void HideCredits() 
    { 
        PlayClickSound();
        if (creditsPanel != null) creditsPanel.SetActive(false); 
    }

    // Alias compatibles para abrir y cerrar créditos
    public void OpenCredits() { ShowCredits(); }
    public void CloseCredits() { HideCredits(); }

    public void QuitGame() 
    { 
        PlayClickSound();
        Debug.Log("Saliendo del juego...");
        Application.Quit(); 
    }

    // Método auxiliar para reproducir el sonido de clic de forma limpia
    private void PlayClickSound()
    {
        if (AudioManager.instance != null && AudioManager.instance.clickSound != null)
        {
            AudioManager.instance.PlaySFX(AudioManager.instance.clickSound);
        }
    }
}