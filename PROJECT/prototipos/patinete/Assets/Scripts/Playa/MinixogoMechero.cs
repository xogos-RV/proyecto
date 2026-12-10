using UnityEngine;
using UnityEngine.UI;

// Minixogo do portal de San Antonio: acender unha vela cun mechero (a lóxica común está en MinixogoPulsoBase).
// - Cada pulsación (A / Retroceso) xira a rodiña do mechero e saltan chispas; sobe a barra.
// - Ao chegar ao limiar (umbralZona) o mechero acéndese e queda aceso: a barra deixa de baixar e queda na zona.
// - Xa non hai que pulsar: o mechero achégase só á vela durante "tiempoSostener" segundos e a vela acéndese (éxito).
// - Unha soa pulsación de máis cando xa está aceso apágao de todo: un pouco de fume, "SE APAGOU", a barra volve a 0
//   e hai que empezar desde abaixo. Sen dor nin corte.
public class MinixogoMechero : MinixogoPulsoBase
{
    [Header("Mechero (animación)")]
    [Tooltip("Graos que xira a rodiña con cada pulsación")]
    public float xiroRuedaPorPulsacion = 75f;
    [Tooltip("Sacudida lateral do mechero por pulsación (píxeles)")]
    public float sacudidaLateral = 9f;
    [Tooltip("Pequeno golpe cara abaixo do mechero por pulsación (píxeles)")]
    public float sacudidaVertical = 7f;
    [Tooltip("Xiro do mechero por pulsación (graos)")]
    public float sacudidaXiro = 3f;
    [Tooltip("Inclinación do mechero cando se achega á vela (graos; negativo = cara á dereita)")]
    public float inclinacionAoAcender = -20f;
    [Tooltip("Chispas que saltan con cada pulsación")]
    [Range(0, 60)] public int chispasPorPulsacion = 12;

    public MinixogoMechero()
    {
        subidaPorPulsacion = 0.10f;
        bajadaPorSegundo = 0.35f;
        umbralZona = 0.72f;
        finZona = 0.92f;
        tiempoSostener = 1.5f;
        perdaForaZona = 0.6f;
        penalizacion = 0.6f;
        rixidez = 260f;
        amortecemento = 15f;
    }

    // Debuxos (Resources/Images): coordenadas en píxeles dos PNG
    private const float EscMech = 0.34f;     // mechero.png 600x900
    private const float EscVela = 0.36f;     // vela.png 300x800
    private const float EscChama = 0.26f;    // chama.png 220x400 (vela)
    private const float EscChamaMech = 0.19f; // chama.png (mechero)
    private static readonly Vector2 PosVela = new Vector2(-20f, -40f);
    private static readonly Vector2 PosMechRepouso = new Vector2(-270f, -80f);
    private static readonly Vector2 PuntaMechLocal = new Vector2((340f - 300f) * EscMech, (450f - 222f) * EscMech);
    private static readonly Vector2 RodaLocal = new Vector2((250f - 300f) * EscMech, (450f - 310f) * EscMech);
    private static readonly Vector2 PuntaVela = PosVela + new Vector2((153f - 150f) * EscVela, (400f - 100f) * EscVela);
    private const float TamChama = 220f; // ancho do sprite da chama
    private const float AltoChama = 400f;

    private RectTransform rectMechero;
    private RectTransform rectRueda;
    private RectTransform rectChamaMech;
    private RectTransform rectChamaVela;
    private Image imgChamaMech;
    private Image imgChamaVela;
    private Image haloVela;
    private Image haloMech;
    private ParticulasUI particulas;

    private float escalaChamaMech;
    private float escalaChamaVela;
    private float aproximacion;
    private float anguloRueda;
    private float anguloRuedaObj;
    private float sentido = 1f;
    private bool chamaMechAnterior;
    private float exitoT;
    private bool segundoEstoupido;
    // O mechero está aceso (desde que a barra chegou ao limiar ata que se apaga ou se acende a vela)
    private bool aceso;
    public bool Aceso => aceso;

    protected override string NomeCanvas => "CanvasMinixogoMechero";
    protected override string TextoTitulo => "ACENDE A VELA";
    protected override string TextoAxuda => "A / BACKSPACE: PULSAR      B / ESC: SAIR";
    protected override string TextoFallo => "SE APAGOU";
    protected override string TextoExito => "VELA ACESA";
    protected override Color CorTitulo => new Color(0.98f, 0.72f, 0.3f, 1f);
    protected override Color CorContornoTitulo => new Color(45f / 255f, 15f / 255f, 5f / 255f, 1f);
    protected override Color CorTextoFallo => new Color(0.92f, 0.92f, 0.95f, 1f);
    protected override Color CorTextoExito => new Color(1f, 0.82f, 0.3f, 1f);
    protected override Color CorDestelloFallo => new Color(0f, 0f, 0f, 1f);
    protected override float DuracionExito => 1.1f;
    protected override float ContornoResultado => 0.05f;
    protected override Vector2 PosEstado => new Vector2(150f, 180f);
    protected override Vector2 PosSostido => new Vector2(-110f, -258f);

    // ---------- Construción ----------
    protected override void CrearVisual(RectTransform panel, Vector2 centro)
    {
        Sprite spVela = Resources.Load<Sprite>("Images/vela");
        Sprite spMech = Resources.Load<Sprite>("Images/mechero");
        Sprite spRueda = Resources.Load<Sprite>("Images/mechero_rueda");
        Sprite spChama = Resources.Load<Sprite>("Images/chama");
        Sprite halo = UIPraia.Circulo(64, 0.1f);

        Image vela = UIPraia.CrearImaxe(panel, "Vela", spVela, Color.white, centro, PosVela, new Vector2(300f, 800f) * EscVela);
        vela.preserveAspect = true;

        haloVela = UIPraia.CrearImaxe(panel, "HaloVela", halo, new Color(1f, 0.65f, 0.2f, 0f), centro, PuntaVela + new Vector2(0f, 40f), new Vector2(300f, 300f));

        imgChamaVela = UIPraia.CrearImaxe(panel, "ChamaVela", spChama, Color.white, centro, PuntaVela, new Vector2(TamChama, AltoChama) * EscChama);
        rectChamaVela = imgChamaVela.rectTransform;
        rectChamaVela.pivot = new Vector2(0.5f, 0.04f);
        imgChamaVela.gameObject.SetActive(false);

        Image mech = UIPraia.CrearImaxe(panel, "Mechero", spMech, Color.white, centro, PosMechRepouso, new Vector2(600f, 900f) * EscMech);
        mech.preserveAspect = true;
        rectMechero = mech.rectTransform;

        Image rueda = UIPraia.CrearImaxe(rectMechero, "Rueda", spRueda, Color.white, centro, RodaLocal, new Vector2(34f, 34f));
        rectRueda = rueda.rectTransform;

        haloMech = UIPraia.CrearImaxe(panel, "HaloMechero", halo, new Color(1f, 0.7f, 0.25f, 0f), centro, PosMechRepouso, new Vector2(170f, 170f));

        imgChamaMech = UIPraia.CrearImaxe(panel, "ChamaMechero", spChama, Color.white, centro, PosMechRepouso, new Vector2(TamChama, AltoChama) * EscChamaMech);
        rectChamaMech = imgChamaMech.rectTransform;
        rectChamaMech.pivot = new Vector2(0.5f, 0.04f);
        imgChamaMech.gameObject.SetActive(false);

        GameObject go = new GameObject("Particulas", typeof(RectTransform));
        go.transform.SetParent(panel, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = centro;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        particulas = go.AddComponent<ParticulasUI>();
    }

    protected override void AoReiniciar()
    {
        escalaChamaMech = 0f;
        escalaChamaVela = 0f;
        aproximacion = 0f;
        anguloRueda = anguloRuedaObj = 0f;
        sentido = 1f;
        chamaMechAnterior = false;
        exitoT = 0f;
        segundoEstoupido = false;
        aceso = false;
        if (particulas != null) particulas.Limpar();
    }

    // Unha pulsación co mechero xa aceso apágao
    protected override bool PulsarFaiFallar()
    {
        return aceso;
    }

    // Ao chegar ao limiar queda aceso; a barra queda dentro da zona
    protected override void ComprobarEncendido()
    {
        if (aceso || valor < umbralZona * maximo) return;
        aceso = true;
        valor = Mathf.Clamp(valor, umbralZona * maximo, finZona * maximo);
    }

    protected override bool BarraBaixaSoa()
    {
        return !aceso;
    }

    protected override bool SostidoAutomatico()
    {
        return aceso;
    }

    protected override string TextoEstadoPropio()
    {
        return aceso ? "NON PULSES!" : null;
    }

    // ---------- Eventos ----------
    protected override void AoPulsar()
    {
        sentido = -sentido;
        lat += sentido * sacudidaLateral;
        lon += -sacudidaVertical;
        xiro += sentido * sacudidaXiro;
        anguloRuedaObj -= xiroRuedaPorPulsacion;
        Chispas(PosRueda(), chispasPorPulsacion, Mathf.Clamp01(valor / maximo));
    }

    protected override void AoFallar()
    {
        // Apágase todo: fume do mechero e da vela
        Vector2 pm = PuntaMechero();
        Fume(pm, 8);
        if (escalaChamaVela > 0.1f) Fume(PuntaVela, 7);
        aceso = false;
        escalaChamaMech = 0f;
        escalaChamaVela = 0f;
        chamaMechAnterior = false;
        lon += 30f;
        lonV += 400f;
    }

    protected override void AoComezarExito()
    {
        exitoT = 0f;
        segundoEstoupido = false;
        Estoupido(PuntaVela, 34);
    }

    protected override void AnimarExito(float t)
    {
        exitoT = t;
        if (!segundoEstoupido && t > 0.35f)
        {
            segundoEstoupido = true;
            Estoupido(PuntaVela + new Vector2(0f, 20f), 24);
        }
    }

    // ---------- Partículas ----------
    private Vector2 PosRueda()
    {
        return (Vector2)panelRaiz.InverseTransformPoint(rectRueda.position);
    }

    private Vector2 PuntaMechero()
    {
        return (Vector2)panelRaiz.InverseTransformPoint(rectMechero.TransformPoint(PuntaMechLocal));
    }

    // Chispas da rodiña: raias brillantes que saltan cara arriba e uns pingos de lume
    private void Chispas(Vector2 pos, int n, float forza)
    {
        if (particulas == null || n <= 0) return;
        float k = 1f + 0.6f * forza;
        ParticulasUI.Config c = new ParticulasUI.Config();
        c.cantidade = Mathf.RoundToInt(n * 0.7f * k);
        c.angMin = 25f; c.angMax = 155f;
        c.velMin = 260f; c.velMax = 640f;
        c.vidaMin = 0.22f; c.vidaMax = 0.55f;
        c.tam0 = 5f; c.tam1 = 2f;
        c.gravidade = -950f; c.freo = 0.9f;
        c.espallamento = 4f;
        c.cor0 = new Color(1f, 0.98f, 0.75f, 1f);
        c.cor1 = new Color(1f, 0.45f, 0.08f, 0f);
        c.raia = true;
        particulas.Emitir(pos, c);

        ParticulasUI.Config d = c;
        d.cantidade = Mathf.RoundToInt(n * 0.3f * k);
        d.angMin = 0f; d.angMax = 180f;
        d.velMin = 80f; d.velMax = 260f;
        d.vidaMin = 0.3f; d.vidaMax = 0.55f;
        d.tam0 = 12f; d.tam1 = 2f;
        d.gravidade = -300f;
        d.cor0 = new Color(1f, 0.85f, 0.4f, 1f);
        d.cor1 = new Color(1f, 0.35f, 0f, 0f);
        d.raia = false;
        d.sprite = UIPraia.Circulo(32, 0.6f);
        particulas.Emitir(pos, d);
    }

    // Chispas en todas as direccións (ao acenderse o mechero e a vela)
    private void Estoupido(Vector2 pos, int n)
    {
        if (particulas == null) return;
        ParticulasUI.Config c = new ParticulasUI.Config();
        c.cantidade = n;
        c.angMin = 0f; c.angMax = 360f;
        c.velMin = 120f; c.velMax = 480f;
        c.vidaMin = 0.4f; c.vidaMax = 0.9f;
        c.tam0 = 6f; c.tam1 = 2f;
        c.gravidade = -400f; c.freo = 0.9f;
        c.espallamento = 6f;
        c.cor0 = new Color(1f, 0.92f, 0.5f, 1f);
        c.cor1 = new Color(1f, 0.4f, 0.05f, 0f);
        c.raia = true;
        particulas.Emitir(pos, c);
    }

    private void Fume(Vector2 pos, int n)
    {
        if (particulas == null) return;
        ParticulasUI.Config c = new ParticulasUI.Config();
        c.cantidade = n;
        c.angMin = 65f; c.angMax = 115f;
        c.velMin = 40f; c.velMax = 100f;
        c.vidaMin = 0.9f; c.vidaMax = 1.5f;
        c.tam0 = 24f; c.tam1 = 90f;
        c.gravidade = 30f; c.freo = 0.6f;
        c.espallamento = 8f;
        c.cor0 = new Color(0.78f, 0.78f, 0.8f, 0.6f);
        c.cor1 = new Color(0.4f, 0.4f, 0.42f, 0f);
        c.sprite = UIPraia.Circulo(64, 0.2f);
        particulas.Emitir(pos, c);
    }

    // ---------- Animación ----------
    protected override void MoverVisual(float dt)
    {
        if (rectMechero == null) return;
        IntegrarResortes(dt);

        // Co progreso de sostér, o mechero achégase á vela e inclínase
        float p = tiempoSostener > 0f ? Mathf.Clamp01(sostido / tiempoSostener) : 0f;
        float obx = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.9f, p));
        aproximacion = dt > 0f ? Mathf.MoveTowards(aproximacion, obx, dt * 2.5f) : obx;
        float k = Mathf.SmoothStep(0f, 1f, aproximacion);

        float incl = inclinacionAoAcender * k;
        Vector2 punta = PuntaVela + new Vector2(-8f, -(AltoChama * EscChamaMech) - 6f);
        Vector2 destino = punta - (Vector2)(Quaternion.Euler(0f, 0f, incl) * PuntaMechLocal);
        Vector2 pos = Vector2.Lerp(PosMechRepouso, destino, k);

        float tem = tremor > 0f ? Mathf.Sin(Time.time * 70f) * 8f * tremor : 0f;
        rectMechero.anchoredPosition = pos + new Vector2(lat + tem, lon);
        rectMechero.localRotation = Quaternion.Euler(0f, 0f, incl + xiro + tem * 0.4f);

        float f = dt > 0f ? 1f - Mathf.Exp(-25f * dt) : 1f;
        anguloRueda = Mathf.Lerp(anguloRueda, anguloRuedaObj, f);
        rectRueda.localRotation = Quaternion.Euler(0f, 0f, anguloRueda);
    }

    protected override void ActualizarVisual(float frac, bool enZona, bool perigo, float parpadeo)
    {
        if (rectMechero == null) return;
        float dt = Time.deltaTime;
        float t = Time.time;
        float p = tiempoSostener > 0f ? Mathf.Clamp01(sostido / tiempoSostener) : 0f;

        // --- Chama do mechero: acesa desde que a barra chega ao limiar (queda acesa ata apagarse) ---
        bool acesa = aceso;
        float objMech = acesa ? (perigo ? 1.3f : 1f) : 0f;
        escalaChamaMech = dt > 0f ? Mathf.Lerp(escalaChamaMech, objMech, 1f - Mathf.Exp(-20f * dt)) : objMech;
        if (acesa && !chamaMechAnterior)
        {
            Estoupido(PuntaMechero(), 14);
        }
        else if (!acesa && chamaMechAnterior && !rematando && bloqueoTempo <= 0f)
        {
            Fume(PuntaMechero(), 3); // baixou o ritmo e a chama morreu soa
        }
        chamaMechAnterior = acesa;

        // --- Chama da vela: agroma co progreso ---
        float objVela = rematando ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, p));
        escalaChamaVela = dt > 0f ? Mathf.Lerp(escalaChamaVela, objVela, 1f - Mathf.Exp(-9f * dt)) : objVela;

        float pop = rematando ? 1f + 0.3f * Mathf.Sin(Mathf.Clamp01(exitoT / 0.45f) * Mathf.PI) : 1f;

        Vector2 pm = PuntaMechero();
        PonerChama(imgChamaMech, rectChamaMech, pm, escalaChamaMech * EscChamaMech, t, 1.3f,
            perigo ? new Color(1f, 0.6f, 0.5f, 1f) : Color.white);
        PonerChama(imgChamaVela, rectChamaVela, PuntaVela, escalaChamaVela * EscChama * pop, t, 4.1f, Color.white);

        float titila = 0.8f + 0.2f * Mathf.PerlinNoise(t * 8f, 3.3f);
        haloVela.color = new Color(1f, 0.62f, 0.2f, 0.45f * escalaChamaVela * titila * pop);
        haloVela.rectTransform.anchoredPosition = PuntaVela + new Vector2(0f, 45f * escalaChamaVela);
        haloVela.rectTransform.sizeDelta = Vector2.one * (330f * Mathf.Max(0.2f, escalaChamaVela) * pop);
        haloMech.color = new Color(1f, 0.7f, 0.25f, 0.4f * Mathf.Min(1f, escalaChamaMech) * titila);
        haloMech.rectTransform.anchoredPosition = pm + new Vector2(0f, 30f * escalaChamaMech);
        haloMech.rectTransform.sizeDelta = Vector2.one * (180f * Mathf.Max(0.2f, escalaChamaMech));

        // O mechero latexa un pouco con cada pulsación
        rectMechero.localScale = Vector3.one * (1f + 0.04f * pulso);
    }

    // Colócase a chama coa base na punta; tembla en alto, ancho e inclinación
    private static void PonerChama(Image img, RectTransform rt, Vector2 pos, float escala, float t, float semente, Color cor)
    {
        bool ver = escala > 0.01f;
        if (img.gameObject.activeSelf != ver) img.gameObject.SetActive(ver);
        if (!ver) return;
        float f1 = Mathf.Sin(t * 25f + semente) * 0.5f + 0.5f;
        float ruido = Mathf.PerlinNoise(t * 9f, semente) - 0.5f;
        float alto = 1f + 0.10f * (f1 - 0.5f) + 0.22f * ruido;
        float ancho = 1f - 0.12f * ruido + 0.04f * (f1 - 0.5f);
        rt.anchoredPosition = pos;
        float ang = (Mathf.PerlinNoise(t * 5f, semente + 10f) - 0.5f) * 14f;
        rt.localRotation = Quaternion.Euler(0f, 0f, ang);
        rt.sizeDelta = new Vector2(TamChama * ancho, AltoChama * alto) * escala;
        img.color = cor;
    }
}
