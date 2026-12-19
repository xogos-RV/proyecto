using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Efecto drogado: sobe con cada picotazo.
// - Volume URP: desenfoque (Depth of Field gaussiano), aberración cromática, viñeta e
//   desaturación (Color Adjustments). O perfil cópiase en execución: o asset non se toca.
// - Imaxe dobre: unha segunda cámara (filla da do xogo, algo desprazada) renderiza a unha
//   RenderTexture que se pinta encima nun Canvas Overlay por debaixo do HUD, así o HUD queda nítido.
// - Oscilación: a cámara do xogo balancéase un pouco (CamaraXeringas le Roll e FovExtra).
// - Sen tope: cada picotazo suma un "nivel". O desenfoque e a cor chegan ao máximo axiña e despois
//   un fundido a negro (Image negra baixo o HUD) vai subindo ata o 100 % en "golpesParaNegro".
public class EfectoDrogado : MonoBehaviour
{
    [Header("Referencias")]
    public Volume volume;
    public Camera camaraXogo;
    public Camera camaraFantasma;
    public RawImage imaxeFantasma;

    public Image fundidoNegro;
    [Tooltip("Imaxe branca/cálida para o destello do resplandor")]
    public Image destello;

    [Header("Resplandor (chute normal)")]
    [Tooltip("Segundos que dura o resplandor (luz) a tope tras un chute normal")]
    [Min(0f)] public float duracionResplandor = 2f;
    [Tooltip("Segundos que tarda en volver progresivamente ao drogado / negro de antes")]
    [Min(0.01f)] public float retornoResplandor = 1f;
    [Tooltip("Intensidade do resplandor (bloom, exposición e brillo)")]
    [Range(0f, 3f)] public float intensidadeResplandor = 1f;
    [Tooltip("Exposición base da escena sen drogar (EV)")]
    public float exposicionBase = 0f;
    [Tooltip("Bloom de base (queima a luz da saída do fondo)")]
    public float bloomBase = 0.4f;
    [Tooltip("Bloom con resplandor máximo")]
    public float bloomResplandor = 12f;
    [Tooltip("Subida de exposición con resplandor máximo")]
    public float exposicionResplandor = 1.6f;
    [Tooltip("Mínimo de luz do resplandor aínda que non houbese negro acumulado")]
    [Range(0f, 1f)] public float resplandorMinimo = 0.35f;
    public Color corResplandor = new Color(1f, 0.93f, 0.78f, 1f);
    [Tooltip("Alfa do destello inicial e segundos que dura")]
    [Range(0f, 1f)] public float destelloAlfa = 0.9f;
    public float destelloDuracion = 0.5f;
    [Header("Resplandor transitorio (milisegundos)")]
    [Tooltip("Forza un flash curto en milisegundos ao recibir un picotazo")]
    public bool resplandorTransitorio = true;
    [Min(0f)] public float duracionResplandorRapido = 0.03f;
    [Min(0.01f)] public float retornoResplandorRapido = 0.11f;
    [Min(0.01f)] public float destelloDuracionRapido = 0.10f;

    [Header("Nivel (picotazos acumulados, sen tope)")]
    [Tooltip("Nivel actual: 1 por picotazo")]
    [Min(0f)] public float nivel = 0f;
    [Tooltip("Intensidade de desenfoque/cor que suma cada picotazo (1 = máximo)")]
    [Range(0f, 1f)] public float subidaPorPicotazo = 0.17f;
    [Tooltip("Picotazos para chegar a negro total")]
    [Min(1f)] public float golpesParaNegro = 14f;
    [Tooltip("Curva do fundido: >1 = escurece pouco ao principio e moito ao final")]
    [Range(0.3f, 4f)] public float expoñenteNegro = 1.6f;
    [Tooltip("Picotazos que se recuperan soos cada segundo mentres se xoga (0 = non baixa)")]
    [Range(0f, 0.5f)] public float recuperacionPorSegundo = 0.02f;
    [Tooltip("Rapidez coa que o efecto visible alcanza a intensidade")]
    public float suavizado = 2.5f;

    [Header("Colocón rápido (3 picotazos mortais)")]
    [Tooltip("Sobrescribe os valores da escena para que suba rápido, baixe a 0 e 3 seguidos sexan mortais")]
    public bool usarColoconRapido = true;
    [Min(1f)] public float golpesMortal = 3f;
    [Min(0.1f)] public float danoPicotazoColocon = 1.08f;
    [Range(0f, 1f)] public float subidaPorPicotazoRapido = 0.36f;
    [Min(0f)] public float recuperacionRapida = 0.25f;
    [Min(0.1f)] public float suavizadoSubida = 9f;
    [Min(0.1f)] public float suavizadoBajada = 3.5f;

    [Header("Desenfoque (Depth of Field)")]
    [Tooltip("Inicio do desenfoque (m) con intensidade 1")]
    public float desenfoqueInicioMax = 1.2f;
    [Tooltip("Fin do desenfoque (m) con intensidade 1")]
    public float desenfoqueFinMax = 9f;
    [Range(0.5f, 1.5f)] public float desenfoqueRadioMax = 1.5f;
    [Tooltip("Por debaixo desta intensidade non hai desenfoque")]
    [Range(0f, 1f)] public float desenfoqueUmbral = 0.08f;

    [Header("Cor e lente")]
    [Range(0f, 1f)] public float aberracionMax = 1f;
    [Range(0f, 1f)] public float vinetaBase = 0.22f;
    [Range(0f, 1f)] public float vinetaMax = 0.42f;
    [Range(-100f, 0f)] public float saturacionMax = -55f;
    [Range(-50f, 50f)] public float contrasteMax = 12f;
    [Tooltip("Escurecemento (exposición) con intensidade 1")]
    [Range(-3f, 0f)] public float exposicionMax = -0.2f;

    [Header("Imaxe dobre")]
    [Range(0f, 1f)] public float fantasmaAlfaMax = 0.5f;
    [Tooltip("Desprazamento lateral da cámara fantasma (m) con intensidade 1")]
    public float fantasmaDesprazamento = 0.14f;
    [Tooltip("Resolución da imaxe dobre respecto da pantalla")]
    [Range(0.25f, 1f)] public float fantasmaEscala = 0.3f;
    [Tooltip("Renderizar a cámara fantasma 1 de cada N frames (1 = todos). A imaxe dobre queda co último frame")]
    [Min(1)] public int fantasmaCadaFrames = 2;

    [Header("Oscilación")]
    [Tooltip("Balanceo máximo da cámara (graos) con intensidade 1")]
    public float oscilacionGraos = 1.6f;
    public float oscilacionVelocidade = 0.6f;
    [Tooltip("Respiración do FOV (graos) con intensidade 1")]
    public float fovOscilacion = 1.5f;

    private float TopeGolpes => usarColoconRapido ? golpesMortal : golpesParaNegro;
    private float SubidaActual => usarColoconRapido ? subidaPorPicotazoRapido : subidaPorPicotazo;
    private float RecuperacionActual => usarColoconRapido ? recuperacionRapida : recuperacionPorSegundo;

    public float Mostrada => mostrada;
    public float NivelColocon01 => TopeGolpes > 0f ? Mathf.Clamp01(mostrada / TopeGolpes) : 0f;
    // Intensidade dos efectos (0-1) e fundido a negro (0-1) segundo o nivel mostrado
    public float Intensidade => Mathf.Clamp01(mostrada * SubidaActual);
    public float Negro => Mathf.Pow(Mathf.Clamp01(mostrada / Mathf.Max(0.1f, TopeGolpes)), expoñenteNegro);
    public bool NegroTotal => nivel >= TopeGolpes && Negro >= 0.995f && PesoResplandor <= 0f;
    public float Roll { get; private set; }
    public float FovExtra { get; private set; }

    private float mostrada;
    private float pulso;
    private bool apagado;
    private VolumeProfile perfil;
    private DepthOfField dof;
    private ChromaticAberration aberracion;
    private Vignette vineta;
    private ColorAdjustments cor;
    private Bloom bloom;
    private float tResplandor = -1f;
    private float tDestello = -1f;

    private float DurResplandor => resplandorTransitorio ? duracionResplandorRapido : duracionResplandor;
    private float RetResplandor => resplandorTransitorio ? retornoResplandorRapido : retornoResplandor;
    private float DurDestello => resplandorTransitorio ? destelloDuracionRapido : destelloDuracion;

    // Peso do resplandor: 1 durante DurResplandor e baixa a 0 en RetResplandor
    public float PesoResplandor
    {
        get
        {
            if (tResplandor < 0f) return 0f;
            float dur = DurResplandor;
            if (tResplandor <= dur) return 1f;
            float k = 1f - Mathf.Clamp01((tResplandor - dur) / Mathf.Max(0.01f, RetResplandor));
            return k * k * (3f - 2f * k);
        }
    }
    private RenderTexture rt;

    private void Start()
    {
        if (volume != null)
        {
            perfil = volume.profile; // copia en execución
            perfil.TryGet(out dof);
            perfil.TryGet(out aberracion);
            perfil.TryGet(out vineta);
            perfil.TryGet(out cor);
            perfil.TryGet(out bloom);
        }
        Aplicar(0f);
        AbaratarFantasma();
    }

    // Cámara fantasma barata (fluidez > calidade): sen postprocesado, sen sombras e sen MSAA
    private void AbaratarFantasma()
    {
        if (camaraFantasma == null) return;
        camaraFantasma.allowMSAA = false;
        UniversalAdditionalCameraData ud = camaraFantasma.GetUniversalAdditionalCameraData();
        ud.renderPostProcessing = false;
        ud.renderShadows = false;
    }

    private void OnDestroy()
    {
        if (camaraFantasma != null) camaraFantasma.targetTexture = null;
        if (rt != null) { rt.Release(); Destroy(rt); }
    }

    // --- Foto do estado (repeticións)
    public void FotoEscribir(BufXer w) { w.WF(nivel); w.WF(mostrada); w.WF(pulso); w.WF(tResplandor); w.WF(tDestello); }

    public void FotoLer(BufXer r, bool aplicar)
    {
        float a = r.RF(), b = r.RF(), c = r.RF(), d = r.RF(), e = r.RF();
        if (!aplicar) return;
        nivel = a; mostrada = b; pulso = c; tResplandor = d; tDestello = e;
    }

    public void Picotazo(bool resplandor = false)
    {
        nivel += usarColoconRapido ? danoPicotazoColocon : 1f;
        pulso = 1f;
        if (resplandor)
        {
            tResplandor = 0f;
            tDestello = 0f;
        }
    }

    // A cámara libre apaga o efecto para ver ben o decorado
    public void PorApagado(bool valor)
    {
        apagado = valor;
    }

    private void LateUpdate()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        float tope = TopeGolpes;
        float rec = RecuperacionActual;
        if (xogo != null && xogo.Xogando && rec > 0f && nivel < tope)
        {
            nivel = Mathf.Max(0f, nivel - rec * Time.deltaTime);
        }
        pulso = Mathf.Max(0f, pulso - Time.deltaTime * 2f);
        float velSuav = usarColoconRapido ? (nivel > mostrada ? suavizadoSubida : suavizadoBajada) : suavizado;
        mostrada = Mathf.Lerp(mostrada, nivel, 1f - Mathf.Exp(-velSuav * Time.deltaTime));
        if (Mathf.Abs(mostrada - nivel) < 0.002f) mostrada = nivel;
        float k = Intensidade;
        SonsXeringas.Drogado(apagado ? 0f : k, xogo != null && xogo.Xogando);
        Aplicar(apagado ? 0f : Mathf.Clamp01(k + pulso * 0.25f * (1f - k)));
        // Resplandor: o tempo corre só mentres se xoga (a cámara libre pausa)
        bool corre = xogo == null || xogo.Xogando;
        if (tResplandor >= 0f && corre)
        {
            tResplandor += Time.deltaTime;
            if (tResplandor > DurResplandor + RetResplandor) tResplandor = -1f;
        }
        if (tDestello >= 0f)
        {
            tDestello += Time.deltaTime;
            if (tDestello > DurDestello) tDestello = -1f;
        }
        float w = apagado ? 0f : PesoResplandor * intensidadeResplandor;
        float n = apagado ? 0f : Negro;
        // a escuridade acumulada convértese en luz (cun mínimo para que sempre se note)
        float luz = Mathf.Clamp01(Mathf.Max(n, resplandorMinimo) * Mathf.Min(1f, w));

        if (fundidoNegro != null)
        {
            float wc = Mathf.Clamp01(w);
            Color c = Color.Lerp(Color.black, corResplandor, wc);
            c.a = Mathf.Lerp(n, luz * 0.55f, wc);
            fundidoNegro.enabled = c.a > 0.001f;
            fundidoNegro.color = c;
        }
        if (destello != null)
        {
            float d = tDestello >= 0f && !apagado ? 1f - tDestello / Mathf.Max(0.01f, DurDestello) : 0f;
            Color c = corResplandor;
            c.a = destelloAlfa * d * d;
            destello.enabled = c.a > 0.001f;
            destello.color = c;
        }
        if (bloom != null)
        {
            bloom.active = true;
            bloom.intensity.Override(bloomBase + bloomResplandor * w * (0.4f + 0.6f * luz));
        }
        if (cor != null && w > 0f)
        {
            float wc = Mathf.Clamp01(w);
            cor.postExposure.Override(Mathf.Lerp(cor.postExposure.value, exposicionResplandor * w * (0.4f + 0.6f * luz), wc));
            cor.saturation.Override(Mathf.Lerp(cor.saturation.value, -20f, wc));
        }
    }

    private void Aplicar(float k)
    {
        float tt = Time.time * oscilacionVelocidade;
        float onda = Mathf.Sin(tt * 2.1f) * 0.6f + Mathf.Sin(tt * 3.7f + 1.3f) * 0.4f;

        if (dof != null)
        {
            bool on = k > desenfoqueUmbral;
            dof.mode.Override(on ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Off);
            float kk = Mathf.InverseLerp(desenfoqueUmbral, 1f, k);
            float resp = 1f + 0.15f * onda * kk;
            dof.gaussianStart.Override(Mathf.Lerp(12f, desenfoqueInicioMax, kk) * resp);
            dof.gaussianEnd.Override(Mathf.Lerp(30f, desenfoqueFinMax, kk) * resp);
            dof.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, desenfoqueRadioMax, kk));
            dof.highQualitySampling.Override(true);
        }
        if (aberracion != null) aberracion.intensity.Override(aberracionMax * Mathf.Clamp01(k * 1.3f) * (0.85f + 0.15f * onda));
        if (vineta != null) vineta.intensity.Override(Mathf.Lerp(vinetaBase, vinetaMax, k));
        if (cor != null)
        {
            cor.saturation.Override(saturacionMax * k);
            cor.contrast.Override(contrasteMax * k);
            cor.postExposure.Override(exposicionBase + exposicionMax * k);
        }

        Roll = oscilacionGraos * k * onda;
        FovExtra = fovOscilacion * k * Mathf.Sin(tt * 1.3f);

        AplicarFantasma(k, tt);
    }

    private void AplicarFantasma(float k, float tt)
    {
        if (camaraFantasma == null || imaxeFantasma == null) return;
        bool on = k > 0.05f && fantasmaAlfaMax > 0f && camaraXogo != null && camaraXogo.enabled;
        // cada N frames: nos demais a cámara non renderiza e a RawImage segue coa última textura
        bool toca = fantasmaCadaFrames <= 1 || Time.frameCount % fantasmaCadaFrames == 0;
        bool render = on && (toca || rt == null);
        if (camaraFantasma.enabled != render) camaraFantasma.enabled = render;
        imaxeFantasma.enabled = on;
        if (!on) return;

        int w = Mathf.Max(64, Mathf.RoundToInt(Screen.width * fantasmaEscala));
        int h = Mathf.Max(64, Mathf.RoundToInt(Screen.height * fantasmaEscala));
        if (rt == null || rt.width != w || rt.height != h)
        {
            if (rt != null) { camaraFantasma.targetTexture = null; rt.Release(); Destroy(rt); }
            rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "XeringasFantasma", antiAliasing = 1 };
            camaraFantasma.targetTexture = rt;
            imaxeFantasma.texture = rt;
        }

        float d = fantasmaDesprazamento * k;
        camaraFantasma.transform.localPosition = new Vector3(d * (0.7f + 0.3f * Mathf.Sin(tt * 1.7f)), d * 0.25f * Mathf.Sin(tt * 2.3f), 0f);
        camaraFantasma.transform.localRotation = Quaternion.Euler(0f, -d * 4f, d * 3f * Mathf.Sin(tt));
        camaraFantasma.fieldOfView = camaraXogo.fieldOfView;
        Color c = imaxeFantasma.color;
        c.a = fantasmaAlfaMax * k;
        imaxeFantasma.color = c;
    }
}


