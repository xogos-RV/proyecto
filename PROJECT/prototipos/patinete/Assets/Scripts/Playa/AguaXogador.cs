using UnityEngine;
using UnityEngine.UI;
using TMPro;

// O xogador no mar. O plano do mar sobe e baixa coa marea (TideSimulator), así que
// cada fotograma compárase a súa altura coa figura 3D do personaxe:
// - Pés / pernas na auga: non sabe nadar, só anda amodo (sen correr), con escuma.
// - Cabeza cuberta (o óso mixamorig:HeadTop_End, ou Head, máis unha marxe):
//   sae no Canvas unha burbulla cunha conta atrás. Ao chegar a 0 afógase
//   (mesmo final de partida: PlayerDied -> DeathMessage).
// - Se deixa de estar cuberta, a conta volve ao máximo e, pouco despois, a burbulla desaparece.
[DisallowMultipleComponent]
public class AguaXogador : MonoBehaviour
{
    [Header("Detección")]
    [Tooltip("Metros de auga nos pés a partir dos que se considera que anda pola auga")]
    [Range(0f, 0.5f)] public float profundidadeMinima = 0.08f;
    [Tooltip("Marxe sobre o alto da cabeza que ten que cubrir a auga para contar como mergullado")]
    [Range(0f, 0.3f)] public float marxeCabeza = 0.05f;
    [Tooltip("Óso do alto da cabeza (Mixamo). Se non existe úsase mixamorig:Head + 0,2 m")]
    public string osoCabeza = "mixamorig:HeadTop_End";

    [Header("Andar pola auga")]
    [Tooltip("Factor de velocidade (sobre moveSpeed) coa auga polos nocelos")]
    [Range(0.1f, 1f)] public float factorVelocidadePouca = 0.7f;
    [Tooltip("Factor de velocidade coa auga á profundidade 'profundidadeLenta' ou máis")]
    [Range(0.05f, 1f)] public float factorVelocidadeFonda = 0.35f;
    [Tooltip("Profundidade (m) á que se chega ao factor de auga fonda")]
    [Range(0.2f, 2.5f)] public float profundidadeLenta = 1.3f;

    [Header("Escuma")]
    public bool escuma = true;
    [Tooltip("Partículas por metro andado dentro da auga")]
    [Range(1f, 60f)] public float escumaPorMetro = 18f;
    [Tooltip("Velocidade horizontal mínima para facer escuma")]
    [Range(0f, 1f)] public float velocidadeMinimaEscuma = 0.2f;

    [Header("Burbulla (aire)")]
    [Tooltip("Segundos que aguanta coa cabeza baixo a auga")]
    [Range(1f, 30f)] public float tempoMaximo = 8f;
    [Tooltip("Segundos fóra da auga ata que desaparece a burbulla")]
    [Range(0f, 5f)] public float tempoOcultarBurbulla = 1.5f;
    [Tooltip("Tamaño da burbulla en píxeles (Canvas de referencia 1920x1080)")]
    [Range(60f, 400f)] public float tamanoBurbulla = 150f;
    [Tooltip("Posición da burbulla desde o centro superior da pantalla")]
    public Vector2 posicionBurbulla = new Vector2(0f, -190f);

    // Estado (só lectura)
    public float AlturaAgua { get; private set; } = float.NegativeInfinity;
    public float Profundidade { get; private set; }
    public bool EnAgua { get; private set; }
    public bool Mergullado { get; private set; }
    public float AireRestante { get; private set; }
    public float AlturaCabeza => cabeza != null ? cabeza.position.y + extraCabeza : transform.position.y + 1f;
    // Factor de velocidade segundo a profundidade (1 fóra da auga)
    public float FactorVelocidade => !EnAgua ? 1f
        : Mathf.Lerp(factorVelocidadePouca, factorVelocidadeFonda, Mathf.Clamp01(Profundidade / profundidadeLenta));

    private PlayerControllerPlaya controlador;
    private CharacterController cc;
    private Transform cabeza;
    private float extraCabeza;
    private float tempoFora = float.PositiveInfinity;
    private bool afogado;

    private ParticleSystem particulas;
    private Vector3 ultimaPosicion;
    private float escumaAcumulada;

    private Canvas canvas;
    private CanvasGroup grupoBurbulla;
    private Image recheo;
    private TextMeshProUGUI numero;
    private RectTransform rectBurbulla;

    private void Awake()
    {
        controlador = GetComponent<PlayerControllerPlaya>();
        cc = GetComponent<CharacterController>();
        BuscarCabeza();
        AireRestante = tempoMaximo;
        ultimaPosicion = transform.position;
    }

    private void BuscarCabeza()
    {
        Transform cabezaBase = null;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == osoCabeza || t.name.EndsWith("HeadTop_End")) { cabeza = t; extraCabeza = marxeCabeza; return; }
            if (cabezaBase == null && (t.name == "mixamorig:Head" || t.name.EndsWith(":Head"))) cabezaBase = t;
        }
        Animator a = controlador != null ? controlador.animator : GetComponentInChildren<Animator>();
        if (cabezaBase == null && a != null && a.isHuman) cabezaBase = a.GetBoneTransform(HumanBodyBones.Head);
        cabeza = cabezaBase;
        extraCabeza = (cabezaBase != null ? 0.2f : 0f) + marxeCabeza;
    }

    private void OnValidate()
    {
        if (cabeza != null) extraCabeza = (cabeza.name.EndsWith("HeadTop_End") ? 0f : 0.2f) + marxeCabeza;
    }

    private void LateUpdate()
    {
        // Altura do plano visible do mar na vertical do xogador (o plano está inclinado)
        Vector3 punto = transform.position;
        if (!TideSimulator.TryGetAlturaAguaEn(punto, out float agua))
        {
            EnAgua = false; Mergullado = false; Profundidade = 0f; Pataleando = false;
            ActualizarBurbulla(false);
            return;
        }

        AlturaAgua = agua;
        float pes = cc != null ? transform.position.y + cc.center.y - cc.height * 0.5f : transform.position.y - 1f;
        // Só hai auga se o terreo baixo o xogador está por debaixo da superficie
        float terreo = AlturaTerreo(punto);
        bool columnaAuga = terreo < agua - 0.01f;
        Profundidade = columnaAuga ? Mathf.Max(0f, agua - Mathf.Max(pes, terreo)) : 0f;
        EnAgua = columnaAuga && Profundidade > profundidadeMinima;
        // A figura 3D (óso da cabeza) e non o transform do obxecto
        Mergullado = AlturaCabeza < agua;

        Escuma(agua);

        if (afogado || controlador == null || controlador.EstaMorto)
        {
            ActualizarBurbulla(false);
            if (controlador != null) controlador.ActualizarAnimacionAuga(EnAgua, Pataleando);
            return;
        }

        if (Mergullado)
        {
            tempoFora = 0f;
            AireRestante -= Time.deltaTime;
            if (AireRestante <= 0f)
            {
                AireRestante = 0f;
                afogado = true;
                ActualizarBurbulla(true);
                controlador.Afogar();
                return;
            }
        }
        else
        {
            AireRestante = tempoMaximo;
            tempoFora += Time.deltaTime;
        }
        bool burbulla = Mergullado || tempoFora < tempoOcultarBurbulla;
        ActualizarBurbulla(burbulla);
        // Mentres a burbulla conta atrás (cabeza baixo a auga) patalea
        Pataleando = Mergullado;
        if (controlador != null) controlador.ActualizarAnimacionAuga(EnAgua, Pataleando);
    }

    public bool Pataleando { get; private set; }

    // Altura do terreo baixo o punto (se non hai terreo, os pés)
    private float AlturaTerreo(Vector3 punto)
    {
        Terrain t = Terrain.activeTerrain;
        if (t != null && t.terrainData != null)
        {
            Vector3 l = punto - t.transform.position;
            Vector3 tam = t.terrainData.size;
            if (l.x >= 0f && l.z >= 0f && l.x <= tam.x && l.z <= tam.z)
            {
                return t.SampleHeight(punto) + t.transform.position.y;
            }
        }
        return cc != null ? transform.position.y + cc.center.y - cc.height * 0.5f : transform.position.y - 1f;
    }

    // ---------- Escuma ----------
    private void Escuma(float agua)
    {
        Vector3 pos = transform.position;
        Vector3 d = pos - ultimaPosicion; d.y = 0f;
        ultimaPosicion = pos;
        if (!escuma || !EnAgua || Mergullado) return;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        if (d.magnitude / dt < velocidadeMinimaEscuma) return;

        if (particulas == null) CrearParticulas();
        particulas.transform.position = new Vector3(pos.x, agua + 0.03f, pos.z);
        escumaAcumulada += d.magnitude * escumaPorMetro;
        int n = (int)escumaAcumulada;
        if (n > 0)
        {
            escumaAcumulada -= n;
            particulas.Emit(n);
        }
    }

    private void CrearParticulas()
    {
        GameObject go = new GameObject("EscumaAgua");
        go.transform.SetParent(null);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        particulas = go.AddComponent<ParticleSystem>();
        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particulas.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        main.startColor = new Color(1f, 1f, 1f, 0.85f);
        main.gravityModifier = 0f;
        main.maxParticles = 400;

        var emission = particulas.emission;
        emission.rateOverTime = 0f;

        var shape = particulas.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.35f;
        shape.rotation = new Vector3(90f, 0f, 0f); // círculo horizontal, a ras da auga

        var col = particulas.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = particulas.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));

        var vel = particulas.limitVelocityOverLifetime;
        vel.enabled = true;
        vel.dampen = 0.15f;
        vel.limit = 0.3f;

        var render = go.GetComponent<ParticleSystemRenderer>();
        render.renderMode = ParticleSystemRenderMode.Billboard;
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        Texture2D punto = TexturaCirculo(64, 0.55f, false);
        m.mainTexture = punto;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", punto);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); }
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3100;
        render.material = m;
    }

    // Círculo branco con bordo suave (punto de escuma ou burbulla)
    private static Texture2D TexturaCirculo(int tam, float suavidade, bool anel)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = tam * 0.5f;
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01((1f - d) / Mathf.Max(0.01f, 1f - suavidade));
                if (anel) a *= Mathf.Clamp01((d - 0.82f) / 0.08f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    // ---------- Burbulla ----------
    private void CrearBurbulla()
    {
        GameObject goCanvas = new GameObject("CanvasBurbulla");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(goCanvas, gameObject.scene);
        canvas = goCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = goCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject goB = new GameObject("Burbulla", typeof(RectTransform));
        goB.transform.SetParent(goCanvas.transform, false);
        rectBurbulla = (RectTransform)goB.transform;
        rectBurbulla.anchorMin = rectBurbulla.anchorMax = new Vector2(0.5f, 1f);
        rectBurbulla.pivot = new Vector2(0.5f, 0.5f);
        rectBurbulla.anchoredPosition = posicionBurbulla;
        rectBurbulla.sizeDelta = new Vector2(tamanoBurbulla, tamanoBurbulla);
        grupoBurbulla = goB.AddComponent<CanvasGroup>();
        grupoBurbulla.interactable = false;
        grupoBurbulla.blocksRaycasts = false;

        Sprite disco = Sprite.Create(TexturaCirculo(256, 0.93f, false), new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));
        Sprite anel = Sprite.Create(TexturaCirculo(256, 0.97f, true), new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));

        // Fondo translúcido
        Image fondo = NovaImaxe("Fondo", goB.transform, disco, new Color(0.55f, 0.85f, 1f, 0.22f));
        // Recheo radial que baixa co aire
        recheo = NovaImaxe("Aire", goB.transform, disco, new Color(0.6f, 0.9f, 1f, 0.55f));
        recheo.type = Image.Type.Filled;
        recheo.fillMethod = Image.FillMethod.Radial360;
        recheo.fillOrigin = (int)Image.Origin360.Top;
        recheo.fillClockwise = false;
        // Bordo e brillo de burbulla
        NovaImaxe("Bordo", goB.transform, anel, new Color(0.85f, 0.97f, 1f, 0.9f));
        Image brillo = NovaImaxe("Brillo", goB.transform, disco, new Color(1f, 1f, 1f, 0.55f));
        RectTransform rb = brillo.rectTransform;
        rb.anchorMin = rb.anchorMax = new Vector2(0.32f, 0.72f);
        rb.sizeDelta = new Vector2(tamanoBurbulla * 0.22f, tamanoBurbulla * 0.16f);
        rb.localRotation = Quaternion.Euler(0f, 0f, 35f);
        fondo.raycastTarget = false;

        // Número (fonte do xogo: Cowboy)
        GameObject goN = new GameObject("Numero", typeof(RectTransform));
        goN.transform.SetParent(goB.transform, false);
        numero = goN.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset fonteCowboy = Resources.Load<TMP_FontAsset>("Fonts/Cowboy Movie SDF");
        if (fonteCowboy != null) numero.font = fonteCowboy;
        numero.alignment = TextAlignmentOptions.Center;
        numero.fontStyle = FontStyles.UpperCase;
        numero.fontSize = tamanoBurbulla * 0.45f;
        numero.color = Color.white;
        numero.outlineWidth = 0.2f;
        numero.outlineColor = new Color32(20, 70, 120, 255);
        numero.raycastTarget = false;
        RectTransform rn = numero.rectTransform;
        rn.anchorMin = Vector2.zero; rn.anchorMax = Vector2.one;
        rn.offsetMin = rn.offsetMax = Vector2.zero;

        grupoBurbulla.alpha = 0f;
    }

    private static Image NovaImaxe(string nome, Transform pai, Sprite sprite, Color cor)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = cor;
        img.raycastTarget = false;
        RectTransform r = img.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return img;
    }

    private void ActualizarBurbulla(bool visible)
    {
        if (!visible && grupoBurbulla == null) return;
        if (grupoBurbulla == null) CrearBurbulla();

        float obxectivo = visible ? 1f : 0f;
        grupoBurbulla.alpha = Mathf.MoveTowards(grupoBurbulla.alpha, obxectivo, Time.deltaTime * 4f);
        if (!visible) return;

        float fraccion = Mathf.Clamp01(AireRestante / tempoMaximo);
        recheo.fillAmount = fraccion;
        numero.text = Mathf.CeilToInt(AireRestante).ToString();
        // Late cando queda pouco aire
        float escala = fraccion < 0.35f && Mergullado ? 1f + 0.06f * Mathf.Sin(Time.time * 12f) : 1f;
        rectBurbulla.localScale = new Vector3(escala, escala, 1f);
        recheo.color = Color.Lerp(new Color(1f, 0.55f, 0.5f, 0.6f), new Color(0.6f, 0.9f, 1f, 0.55f), fraccion * 1.6f);
    }

    private void OnDestroy()
    {
        if (particulas != null) Destroy(particulas.gameObject);
        if (canvas != null) Destroy(canvas.gameObject);
    }
}
