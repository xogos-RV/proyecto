using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Entrada do portal de San Antonio (PortalReparto): hai que acender as velas cun mechero.
// Preto da hornacina, con kg dabondo, aparece "PULSA A / BACKSPACE PARA ACENDER A VELA" (a mesma acción
// "romper" ca no saco: botón A do mando / Retroceso). O xogador agáchase e empeza o minixogo de pulso
// (MinixogoMechero). Se acende a vela, as velas do portal brillan e entra (PortalReparto.AcenderEEntrar).
// Con B / Escape sae sen entrar. O menú de pausa queda bloqueado mentres dura o minixogo.
[RequireComponent(typeof(PortalReparto))]
[RequireComponent(typeof(MinixogoMechero))]
public class PortalMechero : MonoBehaviour
{
    [Header("Interacción")]
    [Tooltip("Distancia (horizontal, desde o centro do portal) á que aparece o aviso e se pode acender")]
    [Range(1f, 8f)] public float radioInteraccion = 3.2f;
    [Tooltip("Diferenza máxima de altura co portal (m)")]
    [Range(0.5f, 6f)] public float alturaMaxima = 3f;

    public bool XogadorPreto { get; private set; }
    public MinixogoMechero Minixogo => minixogo;

    private PortalReparto portal;
    private MinixogoMechero minixogo;
    private PlayerControls controis;
    private InputAction accionRomper;
    private Transform xogador;
    private PlayerControllerPlaya controlador;
    private AguaXogador augaXogador;
    private SandDigger escavador;
    private bool escavadorEstabaActivo;
    private Canvas canvasAviso;

    // ---------- Engádese só se a escena non o ten ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEstaticos()
    {
        SceneManager.sceneLoaded -= AoCargarEscena;
        SceneManager.sceneLoaded += AoCargarEscena;
    }

    private static void AoCargarEscena(Scene escena, LoadSceneMode modo)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (PortalReparto p in raiz.GetComponentsInChildren<PortalReparto>(true))
            {
                if (p.GetComponent<PortalMechero>() == null)
                {
                    p.gameObject.AddComponent<PortalMechero>();
                }
            }
        }
    }

    // ---------- Ciclo ----------
    private void Awake()
    {
        portal = GetComponent<PortalReparto>();
        minixogo = GetComponent<MinixogoMechero>();
        controis = new PlayerControls();
        accionRomper = controis.asset.FindAction("player/romper");
        if (accionRomper == null)
        {
            // Se aínda non se rexenerou Controls.cs coa acción nova
            accionRomper = new InputAction("romper", InputActionType.Button);
            accionRomper.AddBinding("<Gamepad>/buttonSouth");
            accionRomper.AddBinding("<Keyboard>/backspace");
        }
    }

    private void OnEnable()
    {
        controis.Enable();
        accionRomper.Enable();
    }

    private void OnDisable()
    {
        controis.Disable();
        accionRomper.Disable();
        if (minixogo != null && minixogo.Activo) minixogo.Cancelar();
        SceneController.PausaBloqueada = false;
    }

    private void OnDestroy()
    {
        controis?.Dispose();
        if (canvasAviso != null) Destroy(canvasAviso.gameObject);
    }

    private void Start()
    {
        CrearAviso();
    }

    private void Update()
    {
        BuscarXogador();

        bool vivo = controlador != null && !controlador.EstaMorto;
        bool mergullado = augaXogador != null && augaXogador.Mergullado;
        XogadorPreto = false;
        if (vivo && xogador != null)
        {
            Vector3 d = xogador.position - transform.position;
            float dy = Mathf.Abs(d.y);
            d.y = 0f;
            XogadorPreto = d.magnitude <= radioInteraccion && dy <= alturaMaxima;
        }

        bool podeAcender = XogadorPreto && portal.PodeAcender && vivo && !mergullado && !minixogo.Activo && !controlador.Bloqueado;
        canvasAviso.gameObject.SetActive(podeAcender);

        if (podeAcender && accionRomper.WasPressedThisFrame())
        {
            ComezarMinixogo();
        }
    }

    private void BuscarXogador()
    {
        if (controlador != null) return;
        GameObject go = GameObject.FindGameObjectWithTag("Player");
        if (go == null) return;
        xogador = go.transform;
        controlador = go.GetComponent<PlayerControllerPlaya>();
        augaXogador = go.GetComponent<AguaXogador>();
        escavador = go.GetComponent<SandDigger>();
    }

    // ---------- Minixogo ----------
    private void ComezarMinixogo()
    {
        controlador.Bloquear(true, true);
        controlador.MirarA(transform.position);
        if (escavador != null)
        {
            escavadorEstabaActivo = escavador.enabled;
            escavador.enabled = false;
        }
        SceneController.PausaBloqueada = true;
        minixogo.Comezar(accionRomper, controis.player.Move, controlador, AoRematarMinixogo);
    }

    private void AoRematarMinixogo(bool exito)
    {
        if (exito)
        {
            // As velas acéndense e, pasado un intre, entra (PortalReparto). O xogador segue agachado
            // e o menú de pausa bloqueado ata que cambia a escena.
            portal.AcenderEEntrar();
            return;
        }
        if (!isActiveAndEnabled)
        {
            // o portal/escena desactívase (saír de Play, cambiar de escena): non se poden lanzar corrutinas
            Liberar();
            return;
        }
        StartCoroutine(LiberarSeguinte());
    }

    // Solta ao xogador un fotograma despois, para que a pulsación de saír (B / Escape) non o use outro sistema
    private IEnumerator LiberarSeguinte()
    {
        yield return null;
        Liberar();
    }

    private void Liberar()
    {
        if (controlador != null) controlador.Bloquear(false);
        if (escavador != null && escavadorEstabaActivo) escavador.enabled = true;
        SceneController.PausaBloqueada = false;
    }

    // ---------- Aviso ----------
    private void CrearAviso()
    {
        canvasAviso = UIPraia.CrearCanvas("CanvasAvisoPortal", 55, gameObject.scene);
        Transform raiz = canvasAviso.transform;
        Vector2 abaixo = new Vector2(0.5f, 0f);
        UIPraia.CrearImaxe(raiz, "Fondo", null, new Color(0f, 0f, 0f, 0.5f), abaixo, new Vector2(0f, 190f), new Vector2(1240f, 100f));
        UIPraia.CrearImaxe(raiz, "BotonA", UIPraia.Circulo(128, 0.92f), new Color(0.2f, 0.75f, 0.25f, 1f), abaixo, new Vector2(-560f, 190f), new Vector2(72f, 72f));
        UIPraia.CrearTexto(raiz, "LetraA", "A", 46f, Color.white, false, abaixo, new Vector2(-560f, 192f), new Vector2(72f, 72f)).fontStyle = FontStyles.Normal;
        TextMeshProUGUI t = UIPraia.CrearTexto(raiz, "Texto", "PULSA A / BACKSPACE PARA ACENDER A VELA", 56f, new Color(0.95f, 0.8f, 0.45f, 1f), true,
            abaixo, new Vector2(30f, 190f), new Vector2(1060f, 90f));
        t.outlineWidth = 0.15f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        canvasAviso.gameObject.SetActive(false);
    }
}
