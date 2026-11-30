using UnityEngine;
using UnityEngine.InputSystem;

// Pausa con Esc o con un botón. Va en un objeto vacío siempre activo.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    private bool paused;

    private void Start() { if (panel != null) panel.SetActive(false); }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Toggle();
    }

    public void Toggle()
    {
        if (paused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (paused || DialogueBox.IsOpen) return;
        if (GameManager.Instance != null && GameManager.Instance.IsEnded) return;
        paused = true;
        if (panel != null) panel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        if (panel != null) panel.SetActive(false);
        Time.timeScale = 1f;
    }
}