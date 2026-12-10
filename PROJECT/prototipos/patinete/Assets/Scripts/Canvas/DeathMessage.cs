using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// UI de la escena Playa: muestra «ACABOUSE O CONTO» sobre la playa
// y vuelve al menú cuando el jugador pulsa escarbar (acción drive)
public class DeathMessage : MonoBehaviour
{
    [SerializeField] private GameObject message;

    private bool isShowing = false;
    private bool waitingForRelease = false;
    private const string MainSceneName = "Main";

    private PlayerControls playerControls;

    [Header("Pista de botón")]
    [Tooltip("Texto baixo «ACABOUSE O CONTO» que di que botón pulsar. Créase só en execución se non existe")]
    [SerializeField] private TMP_Text pista;
    [SerializeField] private string pistaTeclado = "PULSA ENTER PARA CONTINUAR";
    [SerializeField] private string pistaMando = "PULSA Y PARA CONTINUAR";
    [SerializeField] private string pistaAmbos = "PULSA ENTER OU Y PARA CONTINUAR";
    [Tooltip("Desprazamento vertical da pista respecto do centro do mensaje (en unidades do Canvas)")]
    [SerializeField] private float pistaDesprazamentoY = -230f;

    private bool ultimoDispositivoMando;
    private bool ultimoDispositivoCoñecido;

    private void Awake()
    {
        if (message != null)
        {
            message.SetActive(false);
        }
    }

    private void OnEnable()
    {
        PlayerControllerPlaya.PlayerDied += ShowDeathMessage;
        InputSystem.onActionChange += OnActionChange;
    }

    private void OnDisable()
    {
        PlayerControllerPlaya.PlayerDied -= ShowDeathMessage;
        InputSystem.onActionChange -= OnActionChange;
        DisableDigAction();
    }

    // Lémbrase o último dispositivo usado (mando ou teclado)
    private void OnActionChange(object obxecto, InputActionChange cambio)
    {
        if (cambio != InputActionChange.ActionPerformed) return;
        if (obxecto is InputAction accion && accion.activeControl != null)
        {
            InputDevice d = accion.activeControl.device;
            if (d is Gamepad) { ultimoDispositivoMando = true; ultimoDispositivoCoñecido = true; }
            else if (d is Keyboard) { ultimoDispositivoMando = false; ultimoDispositivoCoñecido = true; }
        }
    }

    private void CrearPista()
    {
        if (pista != null || message == null) return;
        var tOrixe = message.GetComponent<TMP_Text>();
        GameObject go = new GameObject("PistaContinuar", typeof(RectTransform));
        go.transform.SetParent(message.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(0f, 110f);
        rt.anchoredPosition = new Vector2(0f, pistaDesprazamentoY);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.raycastTarget = false;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.fontSize = 52f;
        t.color = new Color(0.95f, 0.8f, 0.45f, 1f);
        var cowboy = Resources.Load<TMP_FontAsset>("Fonts/Cowboy Movie SDF");
        if (cowboy != null) t.font = cowboy;
        else if (tOrixe != null) t.font = tOrixe.font;
        t.fontStyle = FontStyles.UpperCase;
        t.outlineWidth = 0.18f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        pista = t;
    }

    private void ActualizarPista()
    {
        CrearPista();
        if (pista == null) return;
        string texto = pistaAmbos;
        if (ultimoDispositivoCoñecido) texto = ultimoDispositivoMando ? pistaMando : pistaTeclado;
        pista.fontStyle |= FontStyles.UpperCase;
        pista.text = texto.ToUpperInvariant();
        pista.gameObject.SetActive(true);
    }

    public void ShowDeathMessage()
    {
        if (isShowing)
        {
            return;
        }

        isShowing = true;

        // Que un escarbar en curso no siga cavando ni cierre el mensaje
        SandDigger sandDigger = FindAnyObjectByType<SandDigger>();
        if (sandDigger != null)
        {
            sandDigger.enabled = false;
        }

        if (message != null)
        {
            message.SetActive(true);
        }

        ActualizarPista();

        if (playerControls == null)
        {
            playerControls = new PlayerControls();
        }
        playerControls.player.drive.performed += OnDigPerformed;
        playerControls.Enable();
        waitingForRelease = playerControls.player.drive.IsPressed();
    }

    private void Update()
    {
        if (!isShowing || playerControls == null || !waitingForRelease)
        {
            return;
        }

        if (!playerControls.player.drive.IsPressed())
        {
            waitingForRelease = false;
        }
    }

    private void OnDigPerformed(InputAction.CallbackContext context)
    {
        if (!isShowing || waitingForRelease || !context.performed)
        {
            return;
        }

        ReturnToMenu();
    }

    private void ReturnToMenu()
    {
        if (!isShowing)
        {
            return;
        }

        isShowing = false;
        DisableDigAction();

        SceneController sceneController = FindAnyObjectByType<SceneController>();
        if (sceneController != null)
        {
            sceneController.ReturnToMenu();
            return;
        }

        // Sen SceneController: pasou se Play se arrancou directamente en Playa (o SceneController
        // vive na escena Main). Cargamos Main en modo Single: descarga Playa cos seus obxectos e
        // o SceneController de Main toma o control. No fluxo normal Main → Playa non se pasa por aquí.
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        SceneManager.LoadScene(MainSceneName, LoadSceneMode.Single);
    }

    private void DisableDigAction()
    {
        if (playerControls != null)
        {
            playerControls.player.drive.performed -= OnDigPerformed;
            playerControls.Disable();
        }
    }
}
