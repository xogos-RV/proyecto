using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Saco da praia (bolsa_almejas).
// - Ao morrer o xogador, todas as ameixas e o diñeiro que levaba pasan ao saco (ProgressService,
//   progress.json: sackClams / sackMoneyCents) e el queda a 0. Se o saco xa tiña botín, acumúlase.
// - Co botín, o saco brilla e amosa "SACO: X,XXX KG" enriba.
// - Preto del aparece "ROMPER O SACO" (A / Retroceso): o xogador agáchase e empeza o minixogo
//   de pulso coa navalla (MinixogoPulso). Se o completa, o saco rompe e o botín volve ao xogador.
[RequireComponent(typeof(MinixogoPulso))]
public class SacoBotin : MonoBehaviour
{
    [Header("Interacción")]
    [Tooltip("Distancia (horizontal, desde o centro do saco) á que se pode romper")]
    [Range(1f, 6f)] public float radioInteraccion = 2.8f;

    [Header("Aspecto")]
    [Tooltip("Altura da etiqueta \"SACO: X KG\" sobre o saco (m)")]
    [Range(0f, 4f)] public float alturaEtiqueta = 0.6f;
    [Tooltip("Tamaño da etiqueta")]
    [Range(1f, 20f)] public float tamanoEtiqueta = 5f;
    [Tooltip("Escala do saco baleiro respecto do cheo (x = ancho, y = alto). 1,1 = igual ca cheo")]
    public Vector2 escalaBaleiro = new Vector2(1.15f, 0.55f);
    [Tooltip("Segundos que tarda en desinflarse ao romper ou encherse ao morrer")]
    [Range(0.1f, 3f)] public float duracionCambioForma = 0.8f;
    [Tooltip("Cor do brillo e das chispas co botín")]
    public Color corBrillo = new Color(1f, 0.82f, 0.3f, 1f);
    [Tooltip("Chispas por segundo co botín")]
    [Range(0f, 80f)] public float chispasPorSegundo = 16f;

    public bool TenBotin => ProgressService.SackTenBotin;
    public bool XogadorPreto { get; private set; }
    public MinixogoPulso Minixogo => minixogo;

    private MinixogoPulso minixogo;
    private PlayerControls controis;
    private InputAction accionRomper;
    private Transform xogador;
    private PlayerControllerPlaya controlador;
    private AguaXogador augaXogador;
    private SandDigger escavador;
    private bool escavadorEstabaActivo;
    private Transform pivote;
    private Vector3 centroLocalPivote;
    private float formaActual = 1f; // 1 = cheo, 0 = baleiro
    private Coroutine corrutinaForma;

    private TextMeshPro etiqueta;
    private ParticleSystem chispas;
    private ParticleSystem estoupido;
    private Canvas canvasAviso;
    private int ultimasAmeixas = -1;
    private int ultimosCartos = -1;

    // ---------- Engádese só se a escena non o ten ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEstaticos()
    {
        SceneController.PausaBloqueada = false;
        SceneManager.sceneLoaded -= AoCargarEscena;
        SceneManager.sceneLoaded += AoCargarEscena;
    }

    private static void AoCargarEscena(Scene escena, LoadSceneMode modo)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            Transform t = BuscarFillo(raiz.transform, "bolsa_almejas");
            if (t != null && t.GetComponent<SacoBotin>() == null)
            {
                t.gameObject.AddComponent<SacoBotin>();
            }
        }
    }

    private static Transform BuscarFillo(Transform t, string nome)
    {
        if (t.name == nome) return t;
        foreach (Transform f in t)
        {
            Transform r = BuscarFillo(f, nome);
            if (r != null) return r;
        }
        return null;
    }

    // ---------- Ciclo ----------
    private void Awake()
    {
        minixogo = GetComponent<MinixogoPulso>();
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
        PlayerControllerPlaya.PlayerDied += AoMorrerXogador;
        controis.Enable();
        accionRomper.Enable();
    }

    private void OnDisable()
    {
        PlayerControllerPlaya.PlayerDied -= AoMorrerXogador;
        controis.Disable();
        accionRomper.Disable();
        if (minixogo != null && minixogo.Activo) minixogo.Cancelar();
        SceneController.PausaBloqueada = false;
    }

    private void OnDestroy()
    {
        controis?.Dispose();
        if (canvasAviso != null) Destroy(canvasAviso.gameObject);
        if (etiqueta != null) Destroy(etiqueta.gameObject);
    }

    private void Start()
    {
        CrearPivote();
        CrearEtiqueta();
        CrearChispas();
        CrearAviso();
        formaActual = TenBotin ? 1f : 0f;
        AplicarForma(formaActual);
    }

    private void Update()
    {
        BuscarXogador();
        ActualizarEtiqueta();

        bool vivo = controlador != null && !controlador.EstaMorto;
        bool mergullado = augaXogador != null && augaXogador.Mergullado;
        XogadorPreto = false;
        if (vivo && xogador != null)
        {
            Vector3 d = xogador.position - CentroSaco();
            d.y = 0f;
            XogadorPreto = d.magnitude <= radioInteraccion;
        }

        bool podeRomper = XogadorPreto && TenBotin && vivo && !mergullado && !minixogo.Activo && !controlador.Bloqueado;
        canvasAviso.gameObject.SetActive(podeRomper);

        if (podeRomper && accionRomper.WasPressedThisFrame())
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

    // ---------- Morte: o botín vai ao saco ----------
    private void AoMorrerXogador()
    {
        if (minixogo != null && minixogo.Activo) minixogo.Cancelar();
        bool tinha = TenBotin;
        int movidas = ProgressService.MoveAllToSack();
        if (GameManager.Instance != null) GameManager.Instance.SincronizarCoProgreso();
        if (TenBotin && !tinha) CambiarForma(1f);
        Debug.Log($"Saco: gardadas {movidas} ameixas. No saco hai {ProgressService.FormatKg(ProgressService.SackKg)} e {ProgressService.FormatMoney(ProgressService.SackMoneyCents)}");
    }

    // ---------- Minixogo ----------
    private void ComezarMinixogo()
    {
        controlador.Bloquear(true, true);
        controlador.MirarA(CentroSaco());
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
            Romper();
        }
        if (!isActiveAndEnabled)
        {
            // o saco/escena desactívase (saír de Play, cambiar de escena): non se poden lanzar corrutinas
            if (controlador != null) controlador.Bloquear(false);
            if (escavador != null && escavadorEstabaActivo) escavador.enabled = true;
            SceneController.PausaBloqueada = false;
            return;
        }
        StartCoroutine(Liberar(exito ? 0.7f : 0f));
    }

    private IEnumerator Liberar(float espera)
    {
        if (espera > 0f) yield return new WaitForSeconds(espera);
        if (controlador != null) controlador.Bloquear(false);
        if (escavador != null && escavadorEstabaActivo) escavador.enabled = true;
        // Un fotograma máis: que o Escape / B que pechou o minixogo non abra a pausa
        yield return null;
        SceneController.PausaBloqueada = false;
    }

    private void Romper()
    {
        float kg = ProgressService.SackKg;
        int cartos = ProgressService.SackMoneyCents;
        int recuperadas = ProgressService.RecoverSack();
        if (GameManager.Instance != null) GameManager.Instance.SincronizarCoProgreso();
        if (estoupido != null)
        {
            estoupido.transform.position = CentroSaco();
            estoupido.Play();
        }
        CambiarForma(0f);
        StartCoroutine(MensaxeFlotante("+ " + ProgressService.FormatKg(kg).ToUpperInvariant()
            + (cartos > 0 ? "   + " + ProgressService.FormatMoney(cartos) : "")));
        Debug.Log($"Saco roto: recuperadas {recuperadas} ameixas ({ProgressService.FormatKg(kg)}) e {ProgressService.FormatMoney(cartos)}");
    }

    // ---------- Aspecto ----------
    // O saco ten rotación e escala 100 (vén así do FBX): para encollelo en vertical metémolo
    // nun pivote no chan, debaixo do seu centro (só en execución; a escena non cambia)
    private void CrearPivote()
    {
        Renderer r = GetComponent<Renderer>();
        Bounds b = r != null ? r.bounds : new Bounds(transform.position, Vector3.one);
        GameObject go = new GameObject("PivoteSaco");
        SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        // o saco está medio enterrado: o pivote vai á altura da area (se non, ao desinflarse quedaría baixo terra)
        float chan = b.min.y;
        foreach (Terrain te in Terrain.activeTerrains)
        {
            Vector3 tp = te.transform.position, ts = te.terrainData.size;
            if (b.center.x < tp.x || b.center.x > tp.x + ts.x || b.center.z < tp.z || b.center.z > tp.z + ts.z) continue;
            chan = Mathf.Clamp(te.SampleHeight(b.center) + tp.y, b.min.y, b.max.y - 0.2f);
            break;
        }
        go.transform.position = new Vector3(b.center.x, chan, b.center.z);
        go.transform.SetParent(transform.parent, true);
        transform.SetParent(go.transform, true);
        pivote = go.transform;
        centroLocalPivote = new Vector3(0f, Mathf.Max(b.center.y, (chan + b.max.y) * 0.5f) - chan, 0f); // centro da parte visible
    }

    private Vector3 CentroSaco()
    {
        if (pivote != null) return pivote.TransformPoint(centroLocalPivote);
        Renderer r = GetComponent<Renderer>();
        return r != null ? r.bounds.center : transform.position;
    }

    private float AltoSaco()
    {
        Renderer r = GetComponent<Renderer>();
        return r != null ? r.bounds.size.y : 1f;
    }

    private void CambiarForma(float obxectivo)
    {
        if (corrutinaForma != null)
        {
            StopCoroutine(corrutinaForma);
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = true; // a animación cortada deixárao apagado
        }
        corrutinaForma = StartCoroutine(AnimarForma(obxectivo));
    }

    private IEnumerator AnimarForma(float obxectivo)
    {
        float inicio = formaActual;
        float t = 0f;
        // o MeshCollider convexo recalcúlase con cada cambio de escala (e avisa do límite de 256 polígonos):
        // apagámolo durante a animación e só se recalcula unha vez ao final
        Collider col = GetComponent<Collider>();
        bool colActivo = col != null && col.enabled;
        if (colActivo) col.enabled = false;
        while (t < duracionCambioForma)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracionCambioForma);
            // ao desinflarse fai un pequeno rebote
            float e = obxectivo < inicio ? 1f - Mathf.Pow(1f - k, 3f) + Mathf.Sin(k * Mathf.PI) * 0.15f : Mathf.SmoothStep(0f, 1f, k);
            formaActual = Mathf.LerpUnclamped(inicio, obxectivo, e);
            AplicarForma(formaActual);
            yield return null;
        }
        formaActual = obxectivo;
        AplicarForma(formaActual);
        if (colActivo) col.enabled = true;
        corrutinaForma = null;
    }

    private void AplicarForma(float cheo)
    {
        if (pivote == null) return;
        float ancho = Mathf.LerpUnclamped(escalaBaleiro.x, 1f, cheo);
        float alto = Mathf.LerpUnclamped(escalaBaleiro.y, 1f, cheo);
        pivote.localScale = new Vector3(ancho, alto, ancho);
    }

    private void CrearEtiqueta()
    {
        GameObject go = new GameObject("EtiquetaSaco");
        SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        etiqueta = go.AddComponent<TextMeshPro>();
        etiqueta.font = UIPraia.Fonte;
        etiqueta.fontSize = tamanoEtiqueta;
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
        etiqueta.rectTransform.sizeDelta = new Vector2(8f, 2f);
        etiqueta.color = corBrillo;
        etiqueta.outlineWidth = 0.25f;
        etiqueta.outlineColor = new Color32(30, 15, 0, 255);
    }

    private void ActualizarEtiqueta()
    {
        if (etiqueta == null) return;
        bool ten = TenBotin;
        etiqueta.gameObject.SetActive(ten);
        if (chispas != null)
        {
            var em = chispas.emission;
            em.rateOverTime = ten ? chispasPorSegundo : 0f;
            chispas.transform.position = CentroSaco();
        }
        if (!ten) return;

        int a = ProgressService.SackClams;
        int c = ProgressService.SackMoneyCents;
        if (a != ultimasAmeixas || c != ultimosCartos)
        {
            ultimasAmeixas = a;
            ultimosCartos = c;
            string txt = "SACO: " + ProgressService.FormatKg(ProgressService.SackKg).ToUpperInvariant();
            if (c > 0) txt += "\n" + ProgressService.FormatMoney(c);
            etiqueta.text = txt;
        }
        etiqueta.fontSize = tamanoEtiqueta;
        float bote = Mathf.Sin(Time.time * 2f) * 0.08f;
        etiqueta.transform.position = CentroSaco() + Vector3.up * (AltoSaco() * 0.5f + alturaEtiqueta + bote);
        Camera cam = Camera.main;
        if (cam != null) etiqueta.transform.rotation = cam.transform.rotation;
    }

    private void CrearChispas()
    {
        Material m = UIPraia.MaterialParticulas(UIPraia.TexturaCirculo(64, 0.4f, false));

        GameObject go = new GameObject("ChispasSaco");
        SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        go.transform.position = CentroSaco();
        chispas = go.AddComponent<ParticleSystem>();
        chispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = chispas.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(corBrillo, Color.white);
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var em = chispas.emission;
        em.rateOverTime = 0f;
        var sh = chispas.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 1.2f;
        var col = chispas.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        go.GetComponent<ParticleSystemRenderer>().material = m;
        chispas.Play();

        GameObject go2 = new GameObject("EstoupidoSaco");
        SceneManager.MoveGameObjectToScene(go2, gameObject.scene);
        estoupido = go2.AddComponent<ParticleSystem>();
        estoupido.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m2 = estoupido.main;
        m2.loop = false;
        m2.playOnAwake = false;
        m2.duration = 0.5f;
        m2.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        m2.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
        m2.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        m2.startColor = new ParticleSystem.MinMaxGradient(corBrillo, new Color(0.55f, 0.38f, 0.2f, 1f));
        m2.gravityModifier = 1.2f;
        m2.simulationSpace = ParticleSystemSimulationSpace.World;
        var em2 = estoupido.emission;
        em2.rateOverTime = 0f;
        em2.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
        var sh2 = estoupido.shape;
        sh2.shapeType = ParticleSystemShapeType.Hemisphere;
        sh2.radius = 0.8f;
        go2.GetComponent<ParticleSystemRenderer>().material = m;
    }

    private void CrearAviso()
    {
        canvasAviso = UIPraia.CrearCanvas("CanvasAvisoSaco", 55, gameObject.scene);
        Transform raiz = canvasAviso.transform;
        Vector2 abaixo = new Vector2(0.5f, 0f);
        UIPraia.CrearImaxe(raiz, "Fondo", null, new Color(0f, 0f, 0f, 0.5f), abaixo, new Vector2(0f, 190f), new Vector2(940f, 100f));
        UIPraia.CrearImaxe(raiz, "BotonA", UIPraia.Circulo(128, 0.92f), new Color(0.2f, 0.75f, 0.25f, 1f), abaixo, new Vector2(-370f, 190f), new Vector2(72f, 72f));
        UIPraia.CrearTexto(raiz, "LetraA", "A", 46f, Color.white, false, abaixo, new Vector2(-370f, 192f), new Vector2(72f, 72f)).fontStyle = FontStyles.Normal;
        TextMeshProUGUI t = UIPraia.CrearTexto(raiz, "Texto", "ROMPER O SACO", 60f, new Color(0.95f, 0.8f, 0.45f, 1f), true,
            abaixo, new Vector2(-40f, 190f), new Vector2(520f, 90f));
        t.outlineWidth = 0.15f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        UIPraia.CrearTexto(raiz, "Retroceso", "/  RETROCESO", 34f, Color.white, false, abaixo, new Vector2(320f, 190f), new Vector2(300f, 60f)).fontStyle = FontStyles.Normal;
        canvasAviso.gameObject.SetActive(false);
    }

    private IEnumerator MensaxeFlotante(string texto)
    {
        Canvas c = UIPraia.CrearCanvas("CanvasRecuperado", 56, gameObject.scene);
        TextMeshProUGUI t = UIPraia.CrearTexto(c.transform, "Recuperado", texto, 64f, corBrillo, false,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1200f, 100f));
        t.fontStyle = FontStyles.Normal;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(30, 15, 0, 255);
        float dur = 2.2f;
        float tt = 0f;
        while (tt < dur)
        {
            tt += Time.deltaTime;
            t.rectTransform.anchoredPosition = new Vector2(0f, 120f + tt * 40f);
            t.alpha = 1f - Mathf.Clamp01((tt - 1.4f) / 0.8f);
            yield return null;
        }
        Destroy(c.gameObject);
    }
}
