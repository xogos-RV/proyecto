using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Portal da praia ao reparto: a hornacina de San Antonio con velas.
// Con polo menos o mínimo de kg (GameManager.kgObjetivo, 1 kg) hai que acender as velas co mechero:
// preto da hornacina aparece "PULSA A / BACKSPACE" e o minixogo (PortalMechero + MinixogoMechero).
// Ao acendelas, as velas brillan e titilan, gárdase o progreso e cárgase a escena do reparto.
// Se faltan ameixas as velas están case apagadas e aparece canto falta.
// (entradaPorMechero = false volve ao comportamento antigo: entrar ao cruzar o disparador).
[RequireComponent(typeof(Collider))]
public class PortalReparto : MonoBehaviour
{
    [Tooltip("Escena que se carga ao cruzar o portal")]
    public string escenaDestino = "Patinete";

    [Header("Entrada")]
    [Tooltip("Para entrar hai que acender as velas co mechero (minixogo). Se non, entra ao cruzar o disparador")]
    public bool entradaPorMechero = true;
    [Tooltip("Segundos que se ven as velas acesas antes de cargar a escena")]
    [Range(0f, 5f)] public float demoraEntrada = 1.6f;

    [Header("Velas")]
    [Tooltip("Chamas das velas (material con emisión)")]
    public Renderer[] chamas;
    [Tooltip("Luces cálidas das velas")]
    public Light[] luces;
    public Color corChama = new Color(1f, 0.55f, 0.15f, 1f);
    [Tooltip("Intensidade da emisión das chamas con menos de 1 kg")]
    public float emisionPechado = 0.4f;
    [Tooltip("Intensidade da emisión das chamas con 1 kg ou máis")]
    public float emisionAberto = 4f;
    public float luzPechado = 0.3f;
    public float luzAberto = 2.2f;
    [Tooltip("Canto titilan as chamas e a luz (0 = nada)")]
    [Range(0f, 1f)] public float titileo = 0.35f;

    [Header("Aspecto antigo (opcional)")]
    [Tooltip("Aro que xira (portal antigo de disco)")]
    public Transform aro;
    [Tooltip("Renderers que cambian de cor (portal antigo de disco)")]
    public Renderer[] renderersCor;
    public Color corPechado = new Color(0.45f, 0.25f, 0.6f, 0.35f);
    public Color corAberto = new Color(0f, 1f, 1f, 0.6f);
    public float velocidadeXiro = 120f;

    [Header("Aviso")]
    [Tooltip("Texto que aparece enriba do portal se faltan ameixas")]
    public TMP_Text aviso;
    public float duracionAviso = 2.5f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propertyBlock;
    private Vector3[] escalasChamas;
    private float avisoAta = float.NegativeInfinity;
    private bool usado;
    private bool acesa;
    private float brillo; // 0 = velas case apagadas, 1 = acesas

    // Hai kg dabondo para entrar
    public bool Aberto => GameManager.Instance != null && GameManager.Instance.ObjetivoCumplido;

    // O xogador pode intentar acender as velas co mechero
    public bool PodeAcender => entradaPorMechero && Aberto && !acesa && !usado;
    public bool Acesa => acesa;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        propertyBlock = new MaterialPropertyBlock();
        if (aviso != null)
        {
            aviso.gameObject.SetActive(false);
        }

        escalasChamas = new Vector3[chamas != null ? chamas.Length : 0];
        for (int i = 0; i < escalasChamas.Length; i++)
        {
            escalasChamas[i] = chamas[i] != null ? chamas[i].transform.localScale : Vector3.one;
        }
    }

    private void Update()
    {
        bool aberto = Aberto;
        bool brillan = entradaPorMechero ? (aberto && acesa) : aberto;
        brillo = Mathf.MoveTowards(brillo, brillan ? 1f : 0f, Time.deltaTime * 2.5f);
        ActualizarVelas(brillo);
        ActualizarAspectoAntigo(aberto);
        ActualizarAviso();
    }

    private void ActualizarVelas(float aberto)
    {
        float t = Time.time;
        float emision = Mathf.Lerp(emisionPechado, emisionAberto, aberto);

        if (chamas != null)
        {
            for (int i = 0; i < chamas.Length; i++)
            {
                Renderer r = chamas[i];
                if (r == null) continue;

                // Cada chama titila co seu propio ruído
                float ruido = Mathf.PerlinNoise(t * 7f, i * 3.1f);
                float factor = 1f + titileo * (ruido - 0.5f) * 2f;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, corChama);
                propertyBlock.SetColor(EmissionColorId, corChama * (emision * factor));
                r.SetPropertyBlock(propertyBlock);

                Vector3 escala = escalasChamas[i];
                float alto = Mathf.Lerp(0.6f, factor, aberto);
                r.transform.localScale = new Vector3(escala.x, escala.y * alto, escala.z);
            }
        }

        if (luces != null)
        {
            float ruidoLuz = Mathf.PerlinNoise(t * 9f, 0.37f);
            float intensidade = Mathf.Lerp(luzPechado, luzAberto, aberto);
            intensidade *= 1f + titileo * (ruidoLuz - 0.5f) * 2f;
            foreach (Light luz in luces)
            {
                if (luz != null) luz.intensity = intensidade;
            }
        }
    }

    private void ActualizarAspectoAntigo(bool aberto)
    {
        if (aro != null)
        {
            float velocidade = aberto ? velocidadeXiro : velocidadeXiro * 0.15f;
            aro.Rotate(Vector3.forward, velocidade * Time.deltaTime, Space.Self);
        }

        if (renderersCor == null || renderersCor.Length == 0)
        {
            return;
        }

        Color cor = aberto ? corAberto : corPechado;
        float latexo = aberto ? 0.8f + 0.2f * Mathf.Sin(Time.time * 4f) : 1f;
        cor.a *= latexo;
        Color emision = aberto ? corAberto * (0.8f * latexo) : Color.black;
        foreach (Renderer r in renderersCor)
        {
            if (r == null) continue;
            r.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorId, cor);
            propertyBlock.SetColor(EmissionColorId, emision);
            r.SetPropertyBlock(propertyBlock);
        }
    }

    private void ActualizarAviso()
    {
        if (aviso == null)
        {
            return;
        }

        bool visible = Time.time < avisoAta && !Aberto;
        if (aviso.gameObject.activeSelf != visible)
        {
            aviso.gameObject.SetActive(visible);
        }

        if (visible)
        {
            GameManager game = GameManager.Instance;
            if (game != null)
            {
                aviso.text = "FALTAN " + GameManager.FormatKg(game.KgRestantes).ToUpperInvariant() + "\nDE AMEIXAS";
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                aviso.transform.rotation = Quaternion.LookRotation(aviso.transform.position - cam.transform.position);
            }
        }
    }

    // Chamado polo minixogo cando se acende a vela: as velas brillan e, pasado un intre, entra
    public void AcenderEEntrar()
    {
        if (usado || acesa) return;
        acesa = true;
        StartCoroutine(EntrarTrasDemora());
    }

    private IEnumerator EntrarTrasDemora()
    {
        float t = 0f;
        while (t < demoraEntrada)
        {
            t += Time.deltaTime;
            yield return null;
        }
        Entrar();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (usado || !other.CompareTag("Player"))
        {
            return;
        }

        if (!Aberto)
        {
            avisoAta = Time.time + duracionAviso;
            return;
        }

        // Con entrada por mechero, cruzar o disparador xa non entra: hai que acender as velas
        if (!entradaPorMechero)
        {
            Entrar();
        }
    }

    private void Entrar()
    {
        if (usado)
        {
            return;
        }

        usado = true;
        ProgressService.Save();
        // o minixogo bloquea o menú de pausa: hai que soltalo antes de cambiar de escena
        SceneController.PausaBloqueada = false;

        SceneController sceneController = FindAnyObjectByType<SceneController>();
        if (sceneController != null)
        {
            sceneController.ChangeGameScene(escenaDestino);
        }
        else
        {
            // Probando Playa soa no Editor, sen o menú
            SceneManager.LoadScene(escenaDestino);
        }
    }
}
