using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Base común dos minixogos de pulso (a navalla do saco e o mechero do portal).
// - Cada pulsación (A / Retroceso) sobe a barra; soa, baixa.
// - Arriba hai unha zona (verde): hai que manter a barra dentro "tiempoSostener" segundos.
// - Se a barra chega ao máximo (pulsar de máis ou moi seguido) fállase: a barra volve a 0 e hai que
//   empezar de novo (cada subclase decide o que pasa: a navalla córtate, o mechero apágase).
// - Sáese con B / Escape ou movendo o stick / WASD un intre.
// A subclase pon o aspecto (CrearVisual / MoverVisual / ActualizarVisual) e os textos.
public abstract class MinixogoPulsoBase : MonoBehaviour
{
    [Header("Barra")]
    [Tooltip("Canto sobe a barra con cada pulsación (fracción do máximo)")]
    [Range(0.01f, 0.5f)] public float subidaPorPulsacion = 0.08f;
    [Tooltip("Canto baixa a barra soa cada segundo (fracción do máximo)")]
    [Range(0.01f, 2f)] public float bajadaPorSegundo = 0.3f;
    [Tooltip("Comezo da zona obxectivo (fracción do máximo)")]
    [Range(0.1f, 0.98f)] public float umbralZona = 0.72f;
    [Tooltip("Fin da zona obxectivo. Por riba ata o máximo é a zona de perigo")]
    [Range(0.1f, 0.99f)] public float finZona = 0.92f;
    [Tooltip("Máximo da barra: ao chegar aquí falla (navalla: córtase; mechero: apágase)")]
    [Range(0.5f, 2f)] public float maximo = 1f;

    [Header("Sostér")]
    [Tooltip("Segundos que hai que manter a barra na zona")]
    [Range(0.2f, 10f)] public float tiempoSostener = 2.5f;
    [Tooltip("Segundos de progreso que se perden por cada segundo fóra da zona")]
    [Range(0f, 5f)] public float perdaForaZona = 0.6f;

    [Header("Fallo")]
    [Tooltip("Segundos sen poder pulsar despois de fallar (penalización)")]
    [Range(0f, 5f)] public float penalizacion = 1.2f;
    [Tooltip("Ademais da barra, o progreso de sostér tamén se perde ao fallar")]
    public bool cortarResetaSostido = true;

    [Header("Resorte da animación")]
    [Tooltip("Rixidez do resorte co que volve ao sitio (maior = volve máis rápido)")]
    public float rixidez = 220f;
    [Tooltip("Amortecemento (maior = menos rebote)")]
    public float amortecemento = 16f;

    [Header("Saír")]
    [Tooltip("Segundos movendo o stick / WASD para deixalo")]
    [Range(0.1f, 2f)] public float tempoMoverParaSair = 0.35f;

    public bool Activo { get; private set; }
    public float Valor => valor;
    public float Sostido => sostido;
    // Veces que fallou (cortes da navalla / apagóns do mechero) desde que empezou
    public int Cortes { get; private set; }

    protected float valor;
    protected float sostido;
    protected float bloqueoTempo;
    protected float pulso;
    protected float tremor;
    protected bool rematando;
    // resortes (a subclase decide que move cada un)
    protected float lon, lonV, lat, latV, xiro, xiroV;

    private float tempoMovendo;
    private int frameInicio;
    private InputAction accionPulsar;
    private InputAction accionMover;
    private PlayerControllerPlaya xogador;
    private Action<bool> aoRematar;

    // UI
    protected Canvas canvas;
    protected CanvasGroup grupo;
    protected RectTransform panelRaiz;
    private Image recheo;
    private RectTransform marcador;
    private Image recheoSostido;
    protected TextMeshProUGUI textoEstado;
    protected TextMeshProUGUI textoResultado;
    protected Image destello;
    private RectTransform caixaBarra;
    protected const float AltoBarra = 400f;

    // ---------- A subclase define ----------
    protected abstract string NomeCanvas { get; }
    protected abstract string TextoTitulo { get; }
    protected abstract string TextoAxuda { get; }
    protected abstract string TextoFallo { get; }
    protected abstract string TextoExito { get; }
    protected abstract Color CorTitulo { get; }
    protected abstract Color CorContornoTitulo { get; }
    protected abstract Color CorTextoFallo { get; }
    protected abstract Color CorTextoExito { get; }
    protected abstract Color CorDestelloFallo { get; }
    protected virtual float DuracionExito => 0.7f;
    protected virtual float ContornoResultado => 0.2f;
    protected virtual Vector2 PosEstado => new Vector2(0f, 180f);
    protected virtual Vector2 PosSostido => new Vector2(-110f, -235f);

    protected abstract void CrearVisual(RectTransform panel, Vector2 centro);
    protected virtual void AoReiniciar() { }
    protected abstract void AoPulsar();
    protected abstract void AoFallar();
    protected virtual void AoComezarExito() { }
    protected virtual void AnimarExito(float t) { }
    protected abstract void MoverVisual(float dt);
    protected abstract void ActualizarVisual(float frac, bool enZona, bool perigo, float parpadeo);

    public void Comezar(InputAction pulsar, InputAction mover, PlayerControllerPlaya controlador, Action<bool> rematar)
    {
        accionPulsar = pulsar;
        accionMover = mover;
        xogador = controlador;
        aoRematar = rematar;
        if (canvas == null) CrearUI();
        canvas.gameObject.SetActive(true);
        grupo.alpha = 1f;
        valor = 0f;
        sostido = 0f;
        bloqueoTempo = 0f;
        tempoMovendo = 0f;
        pulso = 0f;
        tremor = 0f;
        lon = lonV = lat = latV = xiro = xiroV = 0f;
        Cortes = 0;
        rematando = false;
        frameInicio = Time.frameCount;
        textoResultado.gameObject.SetActive(false);
        Color cd = CorDestelloFallo;
        destello.color = new Color(cd.r, cd.g, cd.b, 0f);
        AoReiniciar();
        Activo = true;
        MoverVisual(0f);
        ActualizarUI();
    }

    public void Cancelar()
    {
        if (!Activo) return;
        Rematar(false);
    }

    private void Update()
    {
        if (!Activo || rematando) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return; // en pausa

        // Saír: B / Escape, ou moverse un intre
        if (PulsouSair())
        {
            Rematar(false);
            return;
        }
        Vector2 mov = accionMover != null ? accionMover.ReadValue<Vector2>() : Vector2.zero;
        tempoMovendo = mov.magnitude > 0.6f ? tempoMovendo + dt : 0f;
        if (tempoMovendo >= tempoMoverParaSair)
        {
            Rematar(false);
            return;
        }

        if (bloqueoTempo > 0f) bloqueoTempo -= dt;

        if (accionPulsar != null && accionPulsar.WasPressedThisFrame() && Time.frameCount != frameInicio && bloqueoTempo <= 0f)
        {
            if (PulsarFaiFallar())
            {
                // mechero aceso: unha soa pulsación de máis apágao (a rodiña xira e hai chispas igual)
                pulso = 1f;
                AoPulsar();
                StartCoroutine(Fallar());
            }
            else
            {
                valor += subidaPorPulsacion * maximo;
                pulso = 1f;
                AoPulsar();
                ComprobarEncendido();
            }
        }

        if (BarraBaixaSoa()) valor = Mathf.Max(0f, valor - bajadaPorSegundo * maximo * dt);

        if (valor >= maximo)
        {
            StartCoroutine(Fallar());
        }
        else
        {
            bool enZona = valor >= umbralZona * maximo && valor <= finZona * maximo;
            if (SostidoAutomatico())
            {
                sostido += dt;
            }
            else
            {
                sostido = enZona ? sostido + dt : Mathf.Max(0f, sostido - perdaForaZona * dt);
            }
            if (sostido >= tiempoSostener)
            {
                sostido = tiempoSostener;
                StartCoroutine(Exito());
            }
        }

        MoverVisual(dt);
        pulso = Mathf.MoveTowards(pulso, 0f, dt * 6f);
        tremor = Mathf.MoveTowards(tremor, 0f, dt * 2f);
        ActualizarUI();
    }

    private bool PulsouSair()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
        foreach (Gamepad g in Gamepad.all)
        {
            if (g.buttonEast.wasPressedThisFrame) return true;
        }
        return false;
    }

    private IEnumerator Fallar()
    {
        Cortes++;
        valor = 0f;
        if (cortarResetaSostido) sostido = 0f;
        bloqueoTempo = penalizacion;
        tremor = 1f;
        AoFallar();
        if (xogador != null) AoFallarXogador(xogador);
        textoResultado.gameObject.SetActive(true);
        UIPraia.PorTexto(textoResultado, TextoFallo, true);
        textoResultado.color = CorTextoFallo;

        Color cd = CorDestelloFallo;
        float t = 0f;
        float dur = Mathf.Max(0.6f, penalizacion);
        while (t < dur && Activo)
        {
            t += Time.deltaTime;
            float k = t / dur;
            destello.color = new Color(cd.r, cd.g, cd.b, 0.55f * Mathf.Clamp01(1f - t / 0.5f));
            textoResultado.rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Clamp01(1f - t / 0.25f));
            textoResultado.alpha = 1f - Mathf.Clamp01((k - 0.7f) / 0.3f);
            yield return null;
        }
        destello.color = new Color(cd.r, cd.g, cd.b, 0f);
        textoResultado.gameObject.SetActive(false);
    }

    // A navalla fai que o xogador xema; o mechero non
    protected virtual void AoFallarXogador(PlayerControllerPlaya controlador) { }

    // Ganchos para o mechero (a navalla non os cambia)
    // true: esta pulsación fai fallar (o mechero xa estaba aceso)
    protected virtual bool PulsarFaiFallar() { return false; }
    // Despois dunha pulsación normal
    protected virtual void ComprobarEncendido() { }
    // A barra baixa soa?
    protected virtual bool BarraBaixaSoa() { return true; }
    // O progreso de sostér avanza só, sen mirar a zona?
    protected virtual bool SostidoAutomatico() { return false; }
    // Texto de estado propio; null = o da base (PULSA / AGUANTA / COIDADO / ESPERA)
    protected virtual string TextoEstadoPropio() { return null; }

    private IEnumerator Exito()
    {
        rematando = true;
        textoResultado.gameObject.SetActive(true);
        UIPraia.PorTexto(textoResultado, TextoExito, true);
        textoResultado.color = CorTextoExito;
        textoResultado.alpha = 1f;
        AoComezarExito();
        ActualizarUI();
        float t = 0f;
        float dur = DuracionExito;
        while (t < dur)
        {
            t += Time.deltaTime;
            textoResultado.rectTransform.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI));
            AnimarExito(t);
            MoverVisual(Time.deltaTime);
            ActualizarUI();
            yield return null;
        }
        Rematar(true);
    }

    private void Rematar(bool exito)
    {
        Activo = false;
        rematando = false;
        StopAllCoroutines();
        if (canvas != null) canvas.gameObject.SetActive(false);
        Action<bool> cb = aoRematar;
        aoRematar = null;
        cb?.Invoke(exito);
    }

    private void OnDisable()
    {
        if (Activo) Rematar(false);
    }

    private void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    // Integra os tres resortes (lon, lat, xiro) co paso fixo pequeno
    protected void IntegrarResortes(float dt)
    {
        int pasos = Mathf.Max(1, Mathf.CeilToInt(dt / 0.012f));
        float h = dt / pasos;
        for (int i = 0; i < pasos; i++)
        {
            lonV += (-rixidez * lon - amortecemento * lonV) * h; lon += lonV * h;
            latV += (-rixidez * lat - amortecemento * latV) * h; lat += latV * h;
            xiroV += (-rixidez * xiro - amortecemento * xiroV) * h; xiro += xiroV * h;
        }
    }

    // ---------- UI ----------
    private void ActualizarUI()
    {
        if (canvas == null) return;
        float frac = Mathf.Clamp01(valor / maximo);
        recheo.fillAmount = frac;
        bool enZona = frac >= umbralZona && frac <= finZona;
        bool perigo = frac > finZona;
        Color corBaixo = new Color(0.95f, 0.75f, 0.2f, 1f);
        Color corZona = new Color(0.25f, 0.9f, 0.3f, 1f);
        Color corPerigo = new Color(0.95f, 0.15f, 0.1f, 1f);
        recheo.color = perigo ? corPerigo : (enZona ? corZona : corBaixo);
        marcador.anchoredPosition = new Vector2(-48f, frac * AltoBarra - AltoBarra * 0.5f);
        recheoSostido.fillAmount = Mathf.Clamp01(sostido / tiempoSostener);

        float parpadeo = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 7f));
        string propio = TextoEstadoPropio();
        if (rematando)
        {
            textoEstado.alpha = 0f;
        }
        else if (propio != null && bloqueoTempo <= 0f)
        {
            UIPraia.PorTexto(textoEstado, propio, true);
            textoEstado.color = new Color(0.3f, 1f, 0.35f, parpadeo);
        }
        else if (bloqueoTempo > 0f)
        {
            UIPraia.PorTexto(textoEstado, "ESPERA", true);
            textoEstado.color = new Color(0.9f, 0.2f, 0.15f, 1f);
        }
        else if (enZona)
        {
            UIPraia.PorTexto(textoEstado, "AGUANTA", true);
            textoEstado.color = new Color(0.3f, 1f, 0.35f, parpadeo);
        }
        else if (perigo)
        {
            UIPraia.PorTexto(textoEstado, "COIDADO", true);
            textoEstado.color = new Color(1f, 0.35f, 0.1f, parpadeo);
        }
        else
        {
            UIPraia.PorTexto(textoEstado, "PULSA", true);
            textoEstado.color = new Color(1f, 0.9f, 0.6f, 1f);
        }

        ActualizarVisual(frac, enZona, perigo, parpadeo);
    }

    private void CrearUI()
    {
        canvas = UIPraia.CrearCanvas(NomeCanvas, 60, gameObject.scene);
        grupo = canvas.gameObject.AddComponent<CanvasGroup>();
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
        Transform raiz = canvas.transform;
        Vector2 centro = new Vector2(0.5f, 0.5f);

        RectTransform panel = UIPraia.CrearRect(raiz, "Panel", centro, new Vector2(0f, -20f), new Vector2(820f, 640f));
        panelRaiz = panel;
        UIPraia.CrearImaxe(panel, "Fondo", null, new Color(0f, 0f, 0f, 0.5f), centro, Vector2.zero, new Vector2(820f, 640f));

        TextMeshProUGUI titulo = UIPraia.CrearTexto(panel, "Titulo", TextoTitulo, 78f, CorTitulo, true,
            centro, new Vector2(0f, 255f), new Vector2(780f, 100f));
        titulo.outlineWidth = 0.15f;
        titulo.outlineColor = (Color32)CorContornoTitulo;

        textoEstado = UIPraia.CrearTexto(panel, "Estado", "PULSA", 56f, Color.white, true,
            centro, PosEstado, new Vector2(600f, 70f));
        textoEstado.outlineWidth = 0.15f;
        textoEstado.outlineColor = new Color32(0, 0, 0, 255);

        CrearVisual(panel, centro);

        // Barra vertical
        caixaBarra = UIPraia.CrearRect(panel, "Barra", centro, new Vector2(285f, -20f), new Vector2(64f, AltoBarra));
        UIPraia.CrearImaxe(caixaBarra, "Marco", null, new Color(0.05f, 0.03f, 0.02f, 0.9f), centro, Vector2.zero, new Vector2(76f, AltoBarra + 12f));
        UIPraia.CrearImaxe(caixaBarra, "FondoBarra", null, new Color(0.25f, 0.22f, 0.2f, 1f), centro, Vector2.zero, new Vector2(64f, AltoBarra));
        recheo = UIPraia.CrearImaxe(caixaBarra, "Recheo", null, Color.yellow, centro, Vector2.zero, new Vector2(64f, AltoBarra));
        recheo.type = Image.Type.Filled;
        recheo.fillMethod = Image.FillMethod.Vertical;
        recheo.fillOrigin = (int)Image.OriginVertical.Bottom;
        recheo.fillAmount = 0f;
        // Zona obxectivo e zona de perigo (enriba do recheo, translúcidas)
        float yZona0 = umbralZona * AltoBarra - AltoBarra * 0.5f;
        float yZona1 = finZona * AltoBarra - AltoBarra * 0.5f;
        UIPraia.CrearImaxe(caixaBarra, "Zona", null, new Color(0.2f, 1f, 0.3f, 0.3f), centro,
            new Vector2(0f, (yZona0 + yZona1) * 0.5f), new Vector2(64f, yZona1 - yZona0));
        UIPraia.CrearImaxe(caixaBarra, "Perigo", null, new Color(1f, 0.1f, 0.05f, 0.35f), centro,
            new Vector2(0f, (yZona1 + AltoBarra * 0.5f) * 0.5f), new Vector2(64f, AltoBarra * 0.5f - yZona1));
        UIPraia.CrearImaxe(caixaBarra, "LinaZona0", null, new Color(0.3f, 1f, 0.35f, 1f), centro, new Vector2(0f, yZona0), new Vector2(90f, 5f));
        UIPraia.CrearImaxe(caixaBarra, "LinaZona1", null, new Color(0.3f, 1f, 0.35f, 1f), centro, new Vector2(0f, yZona1), new Vector2(90f, 5f));
        UIPraia.CrearImaxe(caixaBarra, "LinaMax", null, new Color(1f, 0.15f, 0.1f, 1f), centro, new Vector2(0f, AltoBarra * 0.5f), new Vector2(90f, 6f));
        marcador = UIPraia.CrearImaxe(caixaBarra, "Marcador", null, Color.white, centro, new Vector2(-48f, -AltoBarra * 0.5f), new Vector2(26f, 8f)).rectTransform;

        // Progreso de sostér (barra horizontal)
        RectTransform caixaSost = UIPraia.CrearRect(panel, "Sostido", centro, PosSostido, new Vector2(460f, 26f));
        UIPraia.CrearImaxe(caixaSost, "Marco", null, new Color(0.05f, 0.03f, 0.02f, 0.9f), centro, Vector2.zero, new Vector2(472f, 38f));
        recheoSostido = UIPraia.CrearImaxe(caixaSost, "Recheo", null, new Color(0.3f, 1f, 0.35f, 1f), centro, Vector2.zero, new Vector2(460f, 26f));
        recheoSostido.type = Image.Type.Filled;
        recheoSostido.fillMethod = Image.FillMethod.Horizontal;
        recheoSostido.fillAmount = 0f;

        UIPraia.CrearTexto(panel, "Axuda", TextoAxuda, 26f, new Color(1f, 1f, 1f, 0.85f), false,
            centro, new Vector2(0f, -290f), new Vector2(800f, 40f));

        textoResultado = UIPraia.CrearTexto(panel, "Resultado", "", 96f, Color.white, true, centro, new Vector2(-60f, 40f), new Vector2(800f, 120f));
        textoResultado.outlineWidth = ContornoResultado;
        textoResultado.outlineColor = new Color32(0, 0, 0, 255);
        textoResultado.gameObject.SetActive(false);

        Color cd = CorDestelloFallo;
        destello = UIPraia.CrearImaxe(raiz, "Destello", null, new Color(cd.r, cd.g, cd.b, 0f), centro, Vector2.zero, Vector2.zero);
        destello.rectTransform.anchorMin = Vector2.zero;
        destello.rectTransform.anchorMax = Vector2.one;
        destello.rectTransform.sizeDelta = Vector2.zero;
        canvas.gameObject.SetActive(false);
    }
}
