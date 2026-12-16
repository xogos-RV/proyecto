using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD das xeringas, co mesmo estilo que a Praia (Cowboy Movie SDF, só maiúsculas):
// distancia á meta arriba no centro e diñeiro abaixo á dereita co turuto no sitio das ameixas.
// Tamén os popups "-6 €" xunto ao codo, os textos de inicio / fin, o aviso da cámara libre, a barra
// de carga do lanzamento, a vida (disparos que quedan), o flash vermello dos disparos e os
// bocadillos dos camellos.
public class HUDXeringas : MonoBehaviour
{
    [Header("Referencias")]
    public Camera camara;
    public TMP_Text textoTempo;
    public TMP_Text textoDinheiro;
    public Image iconaTuruto;
    public RectTransform capaPopups;
    public TMP_Text textoCentro;
    public TMP_Text textoAxuda;
    public TMP_Text textoPercorrido;
    [Tooltip("Barra de carga do lanzamento (fondo) e o seu recheo (escálase coa ancla máxima en X)")]
    public RectTransform barraCarga;
    public RectTransform recheoCarga;
    [Tooltip("Contador de chutas almacenadas e axuda de lanzar (enriba da barra de carga)")]
    public TMP_Text textoXeringa;
    [Header("Chutas almacenadas (iconas arriba á dereita, como as vidas á esquerda)")]
    [Tooltip("Tamaño de cada icona de xeringa (px)")]
    public float tamanoIconaChuta = 40f;
    [Tooltip("Separación entre iconas (px)")]
    public float separacionChutas = 34f;
    [Tooltip("Posición da primeira icona respecto da esquina superior dereita (px)")]
    public Vector2 orixeChutas = new Vector2(-44f, -42f);
    public Color corCorpoChuta = new Color(0.92f, 0.95f, 1f, 0.9f);
    public Color corLiquidoChuta = new Color(0.95f, 0.75f, 0.2f, 0.95f);
    public Color corAgullaChuta = new Color(0.75f, 0.78f, 0.8f, 0.95f);

    [Header("Punto de mira")]
    [Tooltip("Punto (fillo de capaPopups) que marca onde vai a chuta coa carga actual")]
    public RectTransform mira;
    public Image imaxeMira;
    [Tooltip("Cor do punto cando non lle daría ao camello")]
    public Color corMira = new Color(1f, 1f, 1f, 0.9f);
    [Tooltip("Cor do punto cando a chuta lle daría ao camello")]
    public Color corMiraBranco = new Color(1f, 0.2f, 0.15f, 1f);
    [Tooltip("Tamaño do punto en píxeles (a 6 m; máis lonxe faise un pouco máis pequeno)")]
    public float tamanoMira = 18f;
    [Tooltip("Iconas de vida (unha por disparo que aguantas)")]
    public Image[] iconasVida = new Image[0];
    public Image flashDano;
    public float duracionDano = 0.45f;
    public Color corDano = new Color(0.85f, 0.05f, 0.03f, 0.55f);
    [Header("Bocadillos")]
    public TMP_FontAsset fonteBocadillo;
    public float tamanoBocadillo = 30f;
    public float anchoBocadillo = 380f;
    public Color corCaixaBocadillo = new Color(1f, 1f, 1f, 0.93f);
    public Color corTextoBocadillo = new Color(0.05f, 0.05f, 0.05f, 1f);
    [Tooltip("Oculta a axuda do modo percorrido (para capturas limpas).")]
    public bool ocultarAxudaPercorrido;

    [Header("Popup")]
    public TMP_FontAsset fontePopup;
    public Color corTextoPopup = new Color(0.93f, 0.16f, 0.12f, 1f);
    public Color corCaixaPopup = new Color(0.16f, 0.03f, 0.03f, 0.88f);
    public float tamanoPopup = 44f;
    [Tooltip("Desprazamento en píxeles respecto do codo")]
    public Vector2 desprazamentoPopup = new Vector2(80f, 0f);
    public float duracionPopup = 1.3f;
    [Tooltip("Píxeles que sobe o popup")]
    public float subidaPopup = 70f;

    [Header("Diñeiro")]
    [Tooltip("Segundos que o diñeiro pisca en vermello ao perder")]
    public float tempoPiscaDinheiro = 0.6f;
    [Tooltip("Cor do diñeiro cando está en negativo (fiado)")]
    public Color corDebeda = new Color(0.95f, 0.22f, 0.18f, 0.9f);

    // Cowboy Movie SDF ten o glifo € baleiro: píntase coa LiberationSans de TMP (Resources/Fonts & Materials)
    [Tooltip("Fonte para o símbolo € (Cowboy non o debuxa). Baleiro = deixar o € na fonte do texto")]
    public string fonteEuro = "LiberationSans SDF";

    public string ConEuro(string texto)
    {
        if (string.IsNullOrEmpty(fonteEuro)) return texto;
        return texto.Replace("€", "<font=\"" + fonteEuro + "\"><b>€</b></font>");
    }

    private class ItemPopup
    {
        public RectTransform rt;
        public Image caixa;
        public TMP_Text texto;
        public Vector2 orixe;
        public float t;
        public Color corCaixa, corTexto;
    }

    private readonly List<ItemPopup> activos = new List<ItemPopup>();
    private readonly Stack<ItemPopup> libres = new Stack<ItemPopup>();
    private int ultimoCents = int.MinValue;
    private float tDano = -1f;

    // Bocadillo dun camello: caixa branca con texto, colocada sobre un punto do mundo
    public class Bocadillo
    {
        public RectTransform rt;
        public Image caixa;
        public TMP_Text texto;
        public void Mostrar(bool v) { if (rt != null && rt.gameObject.activeSelf != v) rt.gameObject.SetActive(v); }
        public void Poñer(string t, Vector3 mundo, HUDXeringas hud)
        {
            if (rt == null) return;
            Camera c = hud.camara != null && hud.camara.enabled ? hud.camara : Camera.main;
            Vector3 sp = c != null ? c.WorldToScreenPoint(mundo) : Vector3.back;
            if (sp.z < 0.1f) { Mostrar(false); return; }
            Mostrar(true);
            if (texto.text != t) texto.text = t;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud.capaPopups, sp, null, out Vector2 local);
            rt.anchoredPosition = local;
            float esc = Mathf.Clamp(8f / sp.z, 0.85f, 1.15f); // máis pequeno canto máis lonxe
            rt.localScale = Vector3.one * esc;
        }
    }
    private float piscaDinheiro;
    private Color corDinheiro;

    private void Start()
    {
        if (textoDinheiro != null) corDinheiro = textoDinheiro.color;
        if (textoPercorrido != null) textoPercorrido.gameObject.SetActive(false);
        FontesExplicacions();
        Actualizar();
    }

    private void Update()
    {
        Actualizar();
        AnimarPopups(Time.unscaledDeltaTime);
    }

    // v20: a Cowboy queda só para o título e os marcadores (euros e tempo); as explicacións van en LiberationSans SDF
    private void FontesExplicacions()
    {
        TMP_FontAsset lib = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (lib == null) return;
        foreach (TMP_Text t in new TMP_Text[] { textoAxuda, textoXeringa, textoPercorrido } /* v20e: textoCentro queda coa fonte da v1.1 (en LiberationSans saía con glifos diminutos) */)
            if (t != null) { t.font = lib; t.fontStyle &= ~FontStyles.UpperCase; }
    }

    private void Actualizar()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (textoTempo != null)
        {
            int m = xogo != null ? Mathf.CeilToInt(xogo.DistanciaMeta) : 0;
            string tx = m + " M";
            if (textoTempo.text != tx) textoTempo.text = tx;
        }
        BrazoXeringas br = xogo != null ? xogo.brazo : null;
        bool enMan = br != null && br.Chutas > 0 && xogo.Xogando;
        if (barraCarga != null)
        {
            if (barraCarga.gameObject.activeSelf != enMan) barraCarga.gameObject.SetActive(enMan);
            if (enMan && recheoCarga != null) recheoCarga.anchorMax = new Vector2(br.Cargando ? Mathf.Max(0.01f, br.Carga01) : 0f, 1f);
        }
        if (textoXeringa != null && textoXeringa.gameObject.activeSelf != enMan) textoXeringa.gameObject.SetActive(enMan);
        if (enMan && textoXeringa != null)
        {
            const string tx = "MANTER RT / ESPAZO / RETROCESO E SOLTAR";
            if (textoXeringa.text != tx) textoXeringa.text = tx;
        }
        ActualizarMira(br, enMan);
        ActualizarIconasChutas(br != null && xogo.Empezado && !xogo.Rematado ? br.Chutas : 0, br != null ? br.maxChutas : 0);
        if (iconasVida != null && xogo != null)
            for (int i = 0; i < iconasVida.Length; i++)
                if (iconasVida[i] != null) iconasVida[i].enabled = i < xogo.VidaRestante;
        if (flashDano != null)
        {
            if (tDano >= 0f) tDano += Time.unscaledDeltaTime;
            float k = tDano >= 0f ? 1f - Mathf.Clamp01(tDano / duracionDano) : 0f;
            if (k <= 0f) tDano = -1f;
            flashDano.enabled = k > 0f;
            Color c = corDano; c.a *= k; flashDano.color = c;
        }

        int cents = ProgressService.MoneyCents;
        if (textoDinheiro != null)
        {
            if (cents != ultimoCents)
            {
                if (ultimoCents != int.MinValue && cents < ultimoCents) piscaDinheiro = tempoPiscaDinheiro;
                ultimoCents = cents;
                textoDinheiro.text = ConEuro(ProgressService.FormatMoney(cents).ToUpperInvariant());
            }
            piscaDinheiro = Mathf.Max(0f, piscaDinheiro - Time.unscaledDeltaTime);
            float k = tempoPiscaDinheiro > 0f ? piscaDinheiro / tempoPiscaDinheiro : 0f;
            Color baseCor = cents < 0 ? corDebeda : corDinheiro;
            textoDinheiro.color = Color.Lerp(baseCor, new Color(1f, 0.25f, 0.2f, corDinheiro.a), k);
        }

        if (textoPercorrido != null)
        {
            bool libre = xogo != null && xogo.PausaPercorrido && !ocultarAxudaPercorrido;
            if (textoPercorrido.gameObject.activeSelf != libre) textoPercorrido.gameObject.SetActive(libre);
        }
    }

    private readonly List<GameObject> iconasChutas = new List<GameObject>();
    public int IconasChutasVisibles { get { int n = 0; foreach (GameObject g in iconasChutas) if (g != null && g.activeSelf) n++; return n; } }

    // Unha xeringa pequena por chuta almacenada (lado oposto aos rombos de vida)
    private void ActualizarIconasChutas(int n, int max)
    {
        while (iconasChutas.Count < max) iconasChutas.Add(CrearIconaChuta(iconasChutas.Count));
        for (int i = 0; i < iconasChutas.Count; i++)
        {
            bool v = i < n;
            if (iconasChutas[i] != null && iconasChutas[i].activeSelf != v) iconasChutas[i].SetActive(v);
        }
    }

    private GameObject CrearIconaChuta(int i)
    {
        GameObject go = new GameObject("Chuta_" + i, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = orixeChutas + Vector2.left * (separacionChutas * i);
        float s = tamanoIconaChuta;
        rt.sizeDelta = new Vector2(s, s);
        rt.localRotation = Quaternion.Euler(0f, 0f, -45f); // agulla cara abaixo á esquerda
        void Peza(string nome, Vector2 pos, Vector2 tam, Color c)
        {
            GameObject p = new GameObject(nome, typeof(RectTransform));
            p.transform.SetParent(rt, false);
            RectTransform pr = (RectTransform)p.transform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.anchoredPosition = pos * s;
            pr.sizeDelta = tam * s;
            Image im = p.AddComponent<Image>();
            im.raycastTarget = false;
            im.color = c;
        }
        // proporcións sobre o tamaño da icona (corpo vertical, agulla abaixo, émbolo arriba)
        Peza("Agulla", new Vector2(0f, -0.4f), new Vector2(0.06f, 0.26f), corAgullaChuta);
        Peza("Corpo", new Vector2(0f, -0.02f), new Vector2(0.3f, 0.5f), corCorpoChuta);
        Peza("Liquido", new Vector2(0f, -0.1f), new Vector2(0.2f, 0.3f), corLiquidoChuta);
        Peza("Aletas", new Vector2(0f, 0.24f), new Vector2(0.52f, 0.07f), corCorpoChuta);
        Peza("Embolo", new Vector2(0f, 0.36f), new Vector2(0.09f, 0.2f), corAgullaChuta);
        Peza("Tope", new Vector2(0f, 0.47f), new Vector2(0.28f, 0.06f), corAgullaChuta);
        go.SetActive(false);
        return go;
    }

    private void ActualizarMira(BrazoXeringas br, bool ver)
    {
        if (mira == null) return;
        Camera c = camara != null && camara.enabled ? camara : Camera.main;
        Vector3 sp = Vector3.back;
        bool da = false;
        if (ver && c != null && br.PuntoMira(out Vector3 p, out da)) sp = c.WorldToScreenPoint(p);
        ver = ver && sp.z > 0.1f;
        if (mira.gameObject.activeSelf != ver) mira.gameObject.SetActive(ver);
        if (!ver) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(capaPopups != null ? capaPopups : (RectTransform)transform, sp, null, out Vector2 local);
        mira.anchoredPosition = local;
        if (mira.GetSiblingIndex() != mira.parent.childCount - 1) mira.SetAsLastSibling(); // por riba dos bocadillos
        float tam = tamanoMira * Mathf.Clamp(6f / sp.z, 0.6f, 1.3f);
        mira.sizeDelta = new Vector2(tam, tam);
        if (imaxeMira != null) imaxeMira.color = da ? corMiraBranco : corMira;
    }

    // Para probas: posición en pantalla do punto de mira (ou NaN se non se ve)
    public Vector2 PosicionMira => mira != null && mira.gameObject.activeSelf ? mira.anchoredPosition : new Vector2(float.NaN, float.NaN);

    [Header("Texto de inicio")]
    [Tooltip("Instrución única do inicio (a lenda de botóns está na pausa: Start / Esc / P)")]
    public string textoInicio = "COLLE AS XERINGUILLAS E LANZALLAS AOS CAMELLOS"; // sen til: a Cowboy Movie SDF (atlas estático) non ten rasterizadas as vogais acentuadas
    [Tooltip("Cor do texto de inicio (ámbar: o branco perdíase contra a luz do fondo)")]
    public Color corInicio = new Color(1f, 0.8f, 0.2f, 1f);
    [Tooltip("Opacidade do panel escuro detrás do texto de inicio")]
    [Range(0f, 1f)] public float opacidadeFondoInicio = 0.55f;

    // v20e: mentres se ve o teclado de inicio, o texto central non se pinta detrás del
    private TeclasInicioXeringas tecladoInicio;
    private void LateUpdate()
    {
        if (textoCentro == null) return;
        if (tecladoInicio == null) tecladoInicio = FindAnyObjectByType<TeclasInicioXeringas>();
        bool oculto = tecladoInicio != null && tecladoInicio.Visible;
        if (textoCentro.enabled == oculto) textoCentro.enabled = !oculto;
    }

    public void MostrarInicio(bool mostrar)
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (textoCentro != null)
        {
            textoCentro.gameObject.SetActive(mostrar);
            if (mostrar)
            {
                textoCentro.text = textoInicio;
                textoCentro.color = corInicio;
                textoCentro.outlineWidth = 0.18f;
                textoCentro.outlineColor = new Color32(0, 0, 0, 255);
                PoñerFondo(opacidadeFondoInicio);
            }
            else if (fondoFin != null) fondoFin.enabled = false;
        }
        // sen lenda de botóns no inicio: só o aviso de empezar se a partida o espera (modo historia)
        if (textoAxuda != null)
        {
            bool aviso = mostrar && xogo != null && xogo.agardarInicio && !ArcadeXeringas.PartidaArcade;
            textoAxuda.gameObject.SetActive(aviso);
            if (aviso) textoAxuda.text = "PULSA A / ENTER PARA EMPEZAR    START / ESC: PAUSA";
        }
    }

    public void Dano()
    {
        tDano = 0f;
    }

    public Bocadillo NovoBocadillo()
    {
        if (capaPopups == null) return null;
        GameObject go = new GameObject("Bocadillo", typeof(RectTransform));
        go.transform.SetParent(capaPopups, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0f);
        Image caixa = go.AddComponent<Image>();
        caixa.raycastTarget = false;
        caixa.color = corCaixaBocadillo;
        VerticalLayoutGroup lg = go.AddComponent<VerticalLayoutGroup>();
        lg.padding = new RectOffset(16, 16, 10, 10);
        lg.childControlWidth = lg.childControlHeight = true;
        lg.childForceExpandWidth = lg.childForceExpandHeight = false;
        ContentSizeFitter f = go.AddComponent<ContentSizeFitter>();
        f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        // rabo do bocadillo
        GameObject rabo = new GameObject("Rabo", typeof(RectTransform));
        rabo.transform.SetParent(rt, false);
        rabo.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform rr = (RectTransform)rabo.transform;
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0f);
        rr.sizeDelta = new Vector2(22f, 22f);
        rr.anchoredPosition = new Vector2(0f, -2f);
        rr.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image ri = rabo.AddComponent<Image>();
        ri.raycastTarget = false;
        ri.color = corCaixaBocadillo;

        GameObject gt = new GameObject("Texto", typeof(RectTransform));
        gt.transform.SetParent(rt, false);
        TextMeshProUGUI t = gt.AddComponent<TextMeshProUGUI>();
        t.raycastTarget = false;
        if (fonteBocadillo == null) fonteBocadillo = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (fonteBocadillo != null) t.font = fonteBocadillo;
        t.fontSize = tamanoBocadillo;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.color = corTextoBocadillo;
        LayoutElement le = gt.AddComponent<LayoutElement>();
        le.preferredWidth = anchoBocadillo;
        go.SetActive(false);
        return new Bocadillo { rt = rt, caixa = caixa, texto = t };
    }

    // Panel escuro semitransparente detrás do texto de fin: na meta a luz do fondo é case branca
    private Image fondoFin;
    [Tooltip("Opacidade do panel escuro detrás do texto de fin (0 = sen panel)")]
    [Range(0f, 1f)] public float opacidadeFondoFin = 0.6f;

    private void PoñerFondoFin() { PoñerFondo(opacidadeFondoFin); }

    private void PoñerFondo(float opacidade)
    {
        if (textoCentro == null || opacidade <= 0f) return;
        if (fondoFin == null)
        {
            GameObject go = new GameObject("FondoFin", typeof(RectTransform));
            RectTransform rtF = (RectTransform)go.transform;
            rtF.SetParent(textoCentro.transform.parent, false);
            rtF.SetSiblingIndex(textoCentro.transform.GetSiblingIndex()); // detrás do texto
            fondoFin = go.AddComponent<Image>();
            fondoFin.raycastTarget = false;
            RectTransform tc = textoCentro.rectTransform;
            rtF.anchorMin = tc.anchorMin; rtF.anchorMax = tc.anchorMax; rtF.pivot = tc.pivot;
            rtF.anchoredPosition = tc.anchoredPosition;
            rtF.sizeDelta = tc.sizeDelta + new Vector2(80f, 40f);
        }
        fondoFin.color = new Color(0f, 0f, 0f, opacidade);
        fondoFin.enabled = true;
    }

    public void MostrarFin(bool ganou, XogoXeringas.Motivo motivo)
    {
        bool desmaio = motivo == XogoXeringas.Motivo.Desmaio;
        SonsXeringas.Fin(ganou, motivo);
        if (textoAxuda != null) textoAxuda.gameObject.SetActive(false);
        if (textoCentro == null) return;
        textoCentro.gameObject.SetActive(true);
        PoñerFondoFin();
        // por riba dos bocadillos dos camellos, que tapaban o texto de fin
        if (fondoFin != null) fondoFin.transform.SetAsLastSibling();
        textoCentro.transform.SetAsLastSibling();
        // contorno escuro: na meta a luz do fondo é case branca e o texto non se lía
        textoCentro.outlineWidth = 0.22f;
        textoCentro.outlineColor = new Color32(0, 0, 0, 230);
        string cartos = ProgressService.FormatMoney(ProgressService.MoneyCents).ToUpperInvariant();
        if (ganou)
        {
            textoCentro.color = Color.white; // branco sobre o panel escuro (corDinheiro non se lía)
            textoCentro.text = ConEuro("CHEJACHES!\n" + cartos);
        }
        else
        {
            textoCentro.color = corDebeda;
            string titulo = desmaio ? "DESMAIACHES" : motivo == XogoXeringas.Motivo.Disparo ? "COSERONTE A TIROS" : motivo == XogoXeringas.Motivo.SenCartos ? "CHEJACHES SEN CARTOS" : "PERDICHES";
            string resto = ProgressService.MoneyCents < 0 ? "FIADO: " + cartos + "\nA PARTIDA NOVA EMPEZA CON ESTA DEBEDA" : cartos;
            textoCentro.text = ConEuro(titulo + "\n" + resto);
        }
    }

    [Tooltip("Cores do popup de diñeiro gañado (billetes)")]
    public Color corTextoPopupMais = new Color(0.55f, 1f, 0.45f, 1f);
    public Color corCaixaPopupMais = new Color(0.03f, 0.16f, 0.04f, 0.88f);

    // Popup "+X €" (billete collido)
    public void PopupCartos(Vector3 puntoMundo, int cents) { Popup(puntoMundo, -Mathf.Abs(cents)); }

    // cents > 0: custo ("-6 €", vermello); cents < 0: gaño ("+5 €", verde)
    public void Popup(Vector3 puntoMundo, int cents)
    {
        if (capaPopups == null) return;
        Camera c = camara != null && camara.enabled ? camara : Camera.main;
        if (c == null) return;
        Vector3 sp = c.WorldToScreenPoint(puntoMundo);
        if (sp.z < 0f) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(capaPopups, sp, null, out Vector2 local);

        ItemPopup p = libres.Count > 0 ? libres.Pop() : CrearPopup();
        bool mais = cents < 0; // cents negativos = diñeiro gañado (billetes): "+5 €" en verde
        int abs = Mathf.Abs(cents);
        p.texto.text = ConEuro((mais ? "+" : "-") + (abs % 100 == 0 ? (abs / 100).ToString() : (abs / 100f).ToString("0.00").Replace('.', ',')) + " €");
        p.corCaixa = mais ? corCaixaPopupMais : corCaixaPopup;
        p.corTexto = mais ? corTextoPopupMais : corTextoPopup;
        p.orixe = local + desprazamentoPopup;
        p.t = 0f;
        p.rt.gameObject.SetActive(true);
        p.rt.SetAsLastSibling();
        activos.Add(p);
        AnimarPopup(p);
    }

    private ItemPopup CrearPopup()
    {
        GameObject go = new GameObject("Popup", typeof(RectTransform));
        go.transform.SetParent(capaPopups, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(tamanoPopup * 2.6f, tamanoPopup * 1.35f);
        Image caixa = go.AddComponent<Image>();
        caixa.raycastTarget = false;
        caixa.color = corCaixaPopup;

        GameObject gt = new GameObject("Texto", typeof(RectTransform));
        gt.transform.SetParent(rt, false);
        RectTransform rtt = (RectTransform)gt.transform;
        rtt.anchorMin = Vector2.zero; rtt.anchorMax = Vector2.one;
        rtt.offsetMin = rtt.offsetMax = Vector2.zero;
        TextMeshProUGUI t = gt.AddComponent<TextMeshProUGUI>();
        t.raycastTarget = false;
        if (fontePopup != null) t.font = fontePopup;
        t.fontSize = tamanoPopup;
        t.fontStyle = FontStyles.UpperCase;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.color = corTextoPopup;
        return new ItemPopup { rt = rt, caixa = caixa, texto = t };
    }

    private void AnimarPopups(float dt)
    {
        for (int i = activos.Count - 1; i >= 0; i--)
        {
            ItemPopup p = activos[i];
            p.t += dt;
            if (p.t >= duracionPopup)
            {
                p.rt.gameObject.SetActive(false);
                activos.RemoveAt(i);
                libres.Push(p);
                continue;
            }
            AnimarPopup(p);
        }
    }

    private void AnimarPopup(ItemPopup p)
    {
        float k = Mathf.Clamp01(p.t / duracionPopup);
        // salta (escala) ao aparecer, sobe e esvaece ao final
        float escala = p.t < 0.12f ? Mathf.Lerp(0.4f, 1.25f, p.t / 0.12f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((p.t - 0.12f) / 0.15f));
        float alfa = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
        p.rt.anchoredPosition = p.orixe + Vector2.up * (subidaPopup * (1f - (1f - k) * (1f - k)));
        p.rt.localScale = Vector3.one * escala;
        Color cc = p.corCaixa; cc.a *= alfa; p.caixa.color = cc;
        Color ct = p.corTexto; ct.a *= alfa; p.texto.color = ct;
    }
}

