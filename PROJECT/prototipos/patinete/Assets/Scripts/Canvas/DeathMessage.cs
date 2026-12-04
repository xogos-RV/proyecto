using UnityEngine;
using UnityEngine.InputSystem;

// UI de la escena Playa: muestra «ACABOUSE O CONTO» sobre la playa
// y vuelve al menú cuando el jugador pulsa escarbar (acción drive)
public class DeathMessage : MonoBehaviour
{
    [SerializeField] private GameObject message;

    private bool isShowing = false;
    private bool waitingForRelease = false;
    private PlayerControls playerControls;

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
    }

    private void OnDisable()
    {
        PlayerControllerPlaya.PlayerDied -= ShowDeathMessage;
        DisableDigAction();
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

        Debug.LogError("No se encontró SceneController para volver al menú");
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
