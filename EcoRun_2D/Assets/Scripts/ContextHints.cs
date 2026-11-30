using UnityEngine;
using UnityEngine.InputSystem;

public class ContextHints : MonoBehaviour
{
    [SerializeField] private GameObject runHint;
    [SerializeField] private GameObject binHint;
    [SerializeField] private DialogueBox dialogue;   // arrastra DialogueManager
    [SerializeField] private float binHintSeconds = 8f;

    [Tooltip("Si el jugador no pulsa D, el tutorial continúa solo después de estos segundos")]
    [SerializeField] private float maxWaitForRunSeconds = 6f;

    [Tooltip("Desmárcalo en los niveles donde NO quieres el aviso de las canecas (ej. Nivel 2)")]
    [SerializeField] private bool showBinHint = true;

    private bool running, dialogueDone;
    private float elapsed, timer;

    private void Start()
    {
        if (runHint != null) runHint.SetActive(true);
        if (binHint != null) binHint.SetActive(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        // Fase 1: "PULSA D" (o pasa el tiempo máximo de espera)
        if (!running)
        {
            elapsed += Time.deltaTime;
            Keyboard kb = Keyboard.current;
            bool pressedRun = kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);

            if (pressedRun || elapsed >= maxWaitForRunSeconds)
            {
                running = true;
                if (runHint != null) runHint.SetActive(false);
                timer = showBinHint ? binHintSeconds : 0.1f;
                if (showBinHint && binHint != null) binHint.SetActive(true);
            }
            return;
        }

        // Fase 2: aviso de canecas y luego diálogo SIEMPRE (no depende de aciertos/errores)
        if (dialogueDone) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            dialogueDone = true;
            if (binHint != null) binHint.SetActive(false);
            if (dialogue != null) dialogue.TryOpen();   // aquí empieza el tutorial de Eco
        }
    }
}