using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// MODO ARCADE de Xeringas (primeiro produto, estilo recreativa). Escena lixeira ArcadeXeringas:
// TÍTULO (PULSA START / ENTER) -> inactividade: DEMO (mellor repetición) -> RÉCORDS -> TÍTULO.
// START -> INTRO (cartelas saltables) -> partida de Xeringas -> FINAL (cartela + puntuación)
// -> INICIAIS (só se gañas con puntos > 0) -> GAME OVER (récords) -> TÍTULO.
// Cada partida empeza en 0 € (dineiroInicialCents) e ao morir vólvese a empezar de cero.
// Pausa na partida: Start / Esc / P (PausaXeringas). Demo: só repeticións arcade (repeticions_arcade).
// Non garda progreso da historia (progress.json): o diñeiro da partida arcade apártase e restáurase.
// Récords: Application.persistentDataPath/arcade_xeringas_records.json
public class ArcadeXeringas : MonoBehaviour
{
    public enum Estado { Titulo, Records, Intro, Final, Iniciais, GameOver }

    [Serializable] public class Record { public string iniciais = "AAA"; public int puntos; public bool ganou; public int motivo; public int dineiro; public float tempo; public string data; }
    [Serializable] private class ListaRecords { public List<Record> lista = new List<Record>(); }
    public struct Resultado { public bool ganou; public XogoXeringas.Motivo motivo; public int dineiro; public float tempo; public int camellos; public int chutas; }

    // ---- estado entre escenas (estático)
    public static bool PartidaArcade { get; private set; }
    public static bool DemoArcade { get; private set; }
    // true se esta ejecucion empezo na escena ArcadeXeringas (arcade solto): entao Xeringas nunca sae a Main/Playa
    public static bool SesionArcade { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void DetectarSesionArcade()
    {
        SesionArcade = false;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).name == escenaArcade) SesionArcade = true;
    }
    // Volta ao titulo do arcade (sen puntuacion)
    public static void VolverAoTitulo()
    {
        PartidaArcade = false; DemoArcade = false;
        estadoAoVolver = Estado.Titulo;
        Time.timeScale = 1f;
        SceneController.PausaBloqueada = false;
        SceneManager.LoadScene(escenaArcade);
    }
    public static float EsperaInicioXogo = 0.8f;
    private static bool haiResultado;
    private static Resultado ultimo;
    private static Estado? estadoAoVolver;
    private static int dineiroOrixinal;
    private static string escenaArcade = "ArcadeXeringas";

    public static ArcadeXeringas Instance { get; private set; }

    [Header("Escenas")]
    public string escenaXogo = "Xeringas";

    [Header("Tempos (s)")]
    [Tooltip("Inactividade no título antes da demo (ou dos récords se non hai repeticións)")]
    [Min(1f)] public float segundosAtraccion = 20f;
    [Tooltip("Segundos que se ven os récords no ciclo de atracción")]
    [Min(1f)] public float segundosRecords = 8f;
    [Tooltip("Segundos da pantalla de GAME OVER antes de volver ao título")]
    [Min(1f)] public float segundosGameOver = 10f;

    [Header("Partida")]
    [Tooltip("Diñeiro (céntimos) co que empeza cada partida arcade (0 = empezar de cero)")]
    public int dineiroInicialCents = 0;

    [Header("Puntuación = diñeiro final en céntimos (pode ser negativo: fiado) + chutas * bonusChuta")]
    public int bonusVitoria = 5000;
    [Tooltip("Por camello durmido")]
    public int bonusCamello = 1000;
    [Tooltip("Por chuta sobrante ao rematar")]
    public int bonusChuta = 250;
    [Tooltip("Só se gañas: (tempoReferencia - tempo) * puntosPorSegundo, mínimo 0")]
    public float tempoReferencia = 90f;
    public int puntosPorSegundo = 50;
    [Min(1)] public int maxRecords = 10;

    [Header("Textos")]
    public string titulo = "NON ME XIRINGUES";
    public string pulsaStart = "PULSA START / ENTER";
    [TextArea(2, 5)] public string[] intro = {
        "Sobrevives na vila como mariscador furtivo.\nSempre lle falta pasta e sempre lle sobran problemas.",
        "hoxe toca chuzar polos pisos, os camellos están a la espera",
        "COLLE AS XERINGUILLAS E LÁNZALLAS AOS CAMELLOS"
    };
    [TextArea(2, 4)] public string finalVitoria = "Chegas á luz con cartos no peto.\nPor hoxe abonda... pero mañá todo volverá ao comezo.";
    [TextArea(2, 4)] public string finalSenCartos = "Chegas á rúa co peto baleiro.\nO fiado medra e a roda volve xirar.";
    [TextArea(2, 4)] public string finalDisparo = "";
    [TextArea(2, 4)] public string finalDesmaio = "Tanto picotazo apagou a luz.\nEspertas onde empezaches: o ciclo de sempre.";

    [Header("Cores")]
    public Color corTitulo = new Color(0.93f, 0.66f, 0.2f);
    public Color corTexto = new Color(0.92f, 0.9f, 0.86f);
    public Color corDestaque = new Color(0.85f, 0.08f, 0.06f);

    public Estado EstadoActual => estado;
    public int Puntos => puntos;
    public string Iniciais => string.Concat(letras);
    public int IntroIndice => introIdx;

    // "Letras" dispoñibles nas iniciais: poden ter 1 ou 2 caracteres. "CH" é unha soa (vai despois de C,
    // como no alfabeto español antigo) e "Ñ" vai despois de N. As 3 casillas poden dar ata 6 caracteres (CHCHCH).
    private static readonly string[] Alfabeto = ConstruirAlfabeto();
    private static string[] ConstruirAlfabeto()
    {
        var l = new List<string>();
        foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ")
        {
            l.Add(c.ToString());
            if (c == 'C') l.Add("CH");
            if (c == 'N') l.Add("Ñ");
        }
        foreach (char c in "0123456789.-") l.Add(c.ToString());
        return l.ToArray();
    }
    private static int Indice(string letra) { int i = Array.IndexOf(Alfabeto, letra); return i < 0 ? 0 : i; }
    private Estado estado;
    private float tEstado, inactivo;
    private int introIdx;
    private int puntos, posNovo = -1;
    private readonly string[] letras = { "A", "A", "A" };
    private int slot;
    private List<Record> records = new List<Record>();
    private TextMeshProUGUI txtTitulo, txtCorpo, txtPe, txtCabeceira;
    private TMP_FontAsset fonteTitulo, fonteTexto;
    private float stickPrevY, stickPrevX;
    private bool pendenteC; // tecleouse C e pode vir H
    private string letraTecleada; // letra tecleada (1 carácter) pendente de aplicar
    // Controis táctiles (só en móbil)
    private RectTransform safeAreaTactil;
    private RectTransform rtBtnSairTactil, rtBtnSaltarTactil;
    private GameObject panelIniciaisTactil;
    private RectTransform rtBtnArribaTactil, rtBtnAbaixoTactil, rtBtnVolverTactil, rtBtnSeguinteTactil;
    private TextMeshProUGUI txtBtnSeguinteTactil;

    private void Awake()
    {
        Instance = this;
        escenaArcade = gameObject.scene.name;
        PartidaArcade = false;
        DemoArcade = false;
        Time.timeScale = 1f;
        Time.captureDeltaTime = 0f;
        CargarRecords();
        CrearUI();
    }

    private void OnEnable() { if (Keyboard.current != null) Keyboard.current.onTextInput += TextoTecleado; }
    private void OnDisable() { if (Keyboard.current != null) Keyboard.current.onTextInput -= TextoTecleado; }
    private void OnDestroy() { if (Instance == this) Instance = null; }
    private void TextoTecleado(char c) { c = char.ToUpperInvariant(c); string t = c.ToString(); if (Array.IndexOf(Alfabeto, t) >= 0) letraTecleada = t; }

    private void Start()
    {
        if (haiResultado)
        {
            haiResultado = false;
            CalcularPuntos();
            Cambiar(Estado.Final);
        }
        else Cambiar(estadoAoVolver ?? Estado.Titulo);
        estadoAoVolver = null;
    }

    // ---------------- fluxo
    private void Cambiar(Estado e)
    {
        estado = e;
        tEstado = 0f;
        inactivo = 0f;
        if (e == Estado.Intro) SonsXeringas.Tocar(SomXer.ArcadeMoeda);
        if (e == Estado.GameOver) SonsXeringas.Tocar(SomXer.ArcadeGameOver);
        if (e == Estado.Intro) { introIdx = 0; MusicaXeringas.Arrancar(); LanzarPartida(); return; } // a música empeza coas cartelas; a partida espera a que remate a intro da música
        if (e == Estado.Iniciais) { slot = 0; letras[0] = letras[1] = letras[2] = "A"; letraTecleada = null; pendenteC = false; }
        Pintar();
    }

    private void Update()
    {
        // Ao entrar en Play (sobre todo no Editor) os primeiros frames teñen un unscaledDeltaTime enorme
        // (o tempo que o Editor estivo parado): sen límite a demo saltaba ao ~1 s en vez de aos 20 s.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
        tEstado += dt;
        bool listo = tEstado > 0.4f; // non arrastrar a pulsación que trouxo aquí
        bool start = listo && PulsouStart();
        bool atras = listo && PulsouAtras();
        int dy = listo ? EixoPulsado(true) : 0, dx = listo ? EixoPulsado(false) : 0;
        if (ControisTactilesXeringas.Activo && listo)
        {
            switch (estado)
            {
                case Estado.Titulo:
                    if (ControisTactilesXeringas.TocouRect(rtBtnSairTactil)) atras = true;
                    else if (ControisTactilesXeringas.TocouForaDe(rtBtnSairTactil)) start = true;
                    break;
                case Estado.Records:
                case Estado.Final:
                case Estado.GameOver:
                    if (ControisTactilesXeringas.TocouPantalla()) start = true;
                    break;
                case Estado.Intro:
                    if (ControisTactilesXeringas.TocouRect(rtBtnSaltarTactil)) atras = true;
                    else if (ControisTactilesXeringas.TocouForaDe(rtBtnSaltarTactil)) start = true;
                    break;
                case Estado.Iniciais:
                    if (ControisTactilesXeringas.TocouRect(rtBtnArribaTactil)) dy = 1;
                    else if (ControisTactilesXeringas.TocouRect(rtBtnAbaixoTactil)) dy = -1;
                    else if (ControisTactilesXeringas.TocouRect(rtBtnVolverTactil)) atras = true;
                    else if (ControisTactilesXeringas.TocouRect(rtBtnSeguinteTactil)) start = true;
                    break;
            }
        }
        if (AlgunhaEntrada()) inactivo = 0f; else inactivo += dt;

        switch (estado)
        {
            case Estado.Titulo:
                if (atras) { SairDoXogo.Sair(); break; } // ESC / B: pechar o xogo
                if (txtPe != null) txtPe.alpha = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f ? 1f : 0f;
                if (start) { Cambiar(Estado.Intro); break; }
                if (inactivo >= segundosAtraccion) { if (!LanzarDemo()) Cambiar(Estado.Records); }
                break;
            case Estado.Records:
                if (start) { Cambiar(Estado.Intro); break; }
                if (tEstado >= segundosRecords) Cambiar(Estado.Titulo);
                break;
            case Estado.Intro:
                if (atras || (listo && PulsouSaltar())) { LanzarPartida(); break; }
                if (start) { SonsXeringas.Tocar(SomXer.ArcadeConfirmar); introIdx++; if (introIdx >= intro.Length) LanzarPartida(); else Pintar(); }
                break;
            case Estado.Final:
                // só ás iniciais se gañou e rematou en positivo; se non, directo a GAME OVER
                if (start || tEstado > 15f) Cambiar(PodePoñerIniciais ? Estado.Iniciais : Estado.GameOver);
                break;
            case Estado.Iniciais:
                ActualizarIniciais(start, atras, dx, dy);
                break;
            case Estado.GameOver:
                if (txtPe != null) txtPe.alpha = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f ? 1f : 0f;
                if (start || tEstado >= segundosGameOver) Cambiar(Estado.Titulo);
                break;
        }
    }

    private void ActualizarIniciais(bool start, bool atras, int dx, int dy)
    {
        bool cambiou = false;
        if (letraTecleada != null)
        {
            string t = letraTecleada; letraTecleada = null;
            // teclear C e despois H na mesma casilla = "CH" (a C queda un intre á espera da H)
            if (pendenteC && t == "H") { letras[slot] = "CH"; pendenteC = false; slot++; }
            else
            {
                if (pendenteC) { slot++; pendenteC = false; } // a C anterior queda e pásase á seguinte casilla
                if (slot < 3) { letras[slot] = t; pendenteC = t == "C"; if (!pendenteC) slot++; }
            }
            cambiou = true;
        }
        else if (dy != 0) { int i = Indice(letras[slot]); letras[slot] = Alfabeto[(i + dy + Alfabeto.Length) % Alfabeto.Length]; pendenteC = false; cambiou = true; }
        else if (start || dx > 0) { slot++; pendenteC = false; cambiou = true; }
        else if ((atras || dx < 0) && slot > 0) { slot--; pendenteC = false; cambiou = true; }
        if (slot >= 3) { pendenteC = false; SonsXeringas.Tocar(SomXer.ArcadeConfirmar); GardarIniciais(); Cambiar(Estado.GameOver); return; }
        if (cambiou) { SonsXeringas.Tocar(dy != 0 ? SomXer.ArcadeMover : SomXer.ArcadeConfirmar); Pintar(); }
    }

    // Para probas (Pipeline)
    public void ProbaStart() { tEstado = 1f; if (estado == Estado.Iniciais) ActualizarIniciais(true, false, 0, 0); else if (estado == Estado.Intro) { introIdx++; if (introIdx >= intro.Length) LanzarPartida(); else Pintar(); } else if (estado == Estado.Final) Cambiar(PodePoñerIniciais ? Estado.Iniciais : Estado.GameOver); else if (estado == Estado.GameOver) Cambiar(Estado.Titulo); else Cambiar(Estado.Intro); }
    public void ProbaLetra(char c) { letraTecleada = char.ToUpperInvariant(c).ToString(); }
    // Probas: move a letra da casilla actual (dy = +1 arriba, -1 abaixo) ou confirma / pasa de casilla
    public void ProbaMover(int dy) { tEstado = 1f; if (estado == Estado.Iniciais) ActualizarIniciais(false, false, 0, dy); }
    public void ProbaConfirmar() { tEstado = 1f; if (estado == Estado.Iniciais) ActualizarIniciais(true, false, 0, 0); }
    public void ProbaInactividade() { inactivo = segundosAtraccion + 1f; }

    private bool LanzarDemo()
    {
        string ruta = RepeticionXeringas.MellorRepeticion(RepeticionXeringas.CarpetaArcade); // só partidas arcade
        if (string.IsNullOrEmpty(ruta)) return false;
        DemoArcade = true;
        MusicaXeringas.Arrancar();
        RepeticionXeringas.Pendente = ruta;
        SceneManager.LoadScene(escenaXogo);
        return true;
    }

    private void LanzarPartida()
    {
        dineiroOrixinal = ProgressService.MoneyCents;
        PartidaArcade = true; // bloquea os gardados do progreso
        int d = dineiroInicialCents - dineiroOrixinal;
        if (d != 0) ProgressService.AddMoneyCents(d);
        SceneManager.LoadScene(escenaXogo);
    }

    // Chamado por XogoXeringas ao rematar unha partida arcade (despois da mensaxe de fin)
    public static void FinPartida(XogoXeringas x)
    {
        ultimo = new Resultado
        {
            ganou = x.Gañou, motivo = x.MotivoFin, dineiro = ProgressService.MoneyCents, tempo = x.TempoXogo,
            camellos = x.Durmidos, chutas = x.brazo != null ? x.brazo.Chutas : 0
        };
        int d = dineiroOrixinal - ProgressService.MoneyCents;
        if (d != 0) ProgressService.AddMoneyCents(d); // o diñeiro do xogador queda como estaba
        PartidaArcade = false;
        haiResultado = true;
        SceneController.PausaBloqueada = false;
        SceneManager.LoadScene(escenaArcade);
    }

    // Pausa -> Saír (B / Borrar): abandona a partida sen puntuación e volve ao título
    public static void Abandonar()
    {
        int d = dineiroOrixinal - ProgressService.MoneyCents;
        if (d != 0) ProgressService.AddMoneyCents(d);
        PartidaArcade = false;
        haiResultado = false;
        estadoAoVolver = Estado.Titulo;
        Time.timeScale = 1f;
        SceneController.PausaBloqueada = false;
        SceneManager.LoadScene(escenaArcade);
    }

    // Chamado pola repetición ao acabar a demo (rematada) ou ao pulsar algo
    public static void VolverDaDemo(bool rematada)
    {
        DemoArcade = false;
        estadoAoVolver = rematada ? Estado.Records : Estado.Titulo;
        SceneManager.LoadScene(escenaArcade);
    }

    private void CalcularPuntos()
    {
        Resultado r = ultimo;
        int p = r.dineiro + r.chutas * bonusChuta; // só diñeiro e chutas (sen camellos, vitoria nin tempo)
        puntos = p;
        posNovo = -1;
        int pos = 0;
        while (pos < records.Count && records[pos].puntos >= p) pos++;
        if (r.ganou && p > 0 && pos < maxRecords) posNovo = pos;
    }

    private bool PodePoñerIniciais => ultimo.ganou && puntos > 0;

    private void GardarIniciais()
    {
        if (posNovo < 0 || !PodePoñerIniciais) return;
        Record n = new Record { iniciais = string.Concat(letras), puntos = puntos, ganou = ultimo.ganou, motivo = (int)ultimo.motivo, dineiro = ultimo.dineiro, tempo = ultimo.tempo, data = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
        records.Insert(Mathf.Min(posNovo, records.Count), n);
        while (records.Count > maxRecords) records.RemoveAt(records.Count - 1);
        GardarRecords();
    }

    // ---------------- récords (JSON, separado do progress.json)
    public static string RutaRecords => Path.Combine(Application.persistentDataPath, "arcade_xeringas_records.json");

    private void CargarRecords()
    {
        records = new List<Record>();
        try
        {
            if (File.Exists(RutaRecords))
            {
                ListaRecords l = JsonUtility.FromJson<ListaRecords>(File.ReadAllText(RutaRecords));
                if (l != null && l.lista != null) records = l.lista;
            }
        }
        catch (Exception e) { Debug.LogWarning("[Arcade] récords: " + e.Message); }
        records.Sort((a, b) => b.puntos.CompareTo(a.puntos));
    }

    private void GardarRecords()
    {
        try { File.WriteAllText(RutaRecords, JsonUtility.ToJson(new ListaRecords { lista = records }, true)); }
        catch (Exception e) { Debug.LogWarning("[Arcade] non se gardaron os récords: " + e.Message); }
    }

    // ---------------- entrada (mando e teclado)
    private static bool PulsouStart()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
        foreach (Gamepad g in Gamepad.all) if (g.startButton.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame) return true;
        return false;
    }

    private static bool PulsouAtras()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.backspaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) return true;
        foreach (Gamepad g in Gamepad.all) if (g.buttonEast.wasPressedThisFrame) return true;
        return false;
    }

    // Saltar toda a intro: Escape / Start do mando (o A / Enter pasa cartela)
    private static bool PulsouSaltar()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame) return true;
        foreach (Gamepad g in Gamepad.all) if (g.startButton.wasPressedThisFrame) return true;
        return false;
    }

    private int EixoPulsado(bool vertical)
    {
        Keyboard k = Keyboard.current;
        int v = 0;
        if (k != null)
        {
            // en iniciais as letras W/A/S/D teclean letras: só valen as frechas
            bool wasd = estado != Estado.Iniciais;
            if (vertical) { if (k.upArrowKey.wasPressedThisFrame || (wasd && k.wKey.wasPressedThisFrame)) v = 1; else if (k.downArrowKey.wasPressedThisFrame || (wasd && k.sKey.wasPressedThisFrame)) v = -1; }
            else { if (k.rightArrowKey.wasPressedThisFrame || (wasd && k.dKey.wasPressedThisFrame)) v = 1; else if (k.leftArrowKey.wasPressedThisFrame || (wasd && k.aKey.wasPressedThisFrame)) v = -1; }
        }

        Gamepad g = Gamepad.current;
        if (g != null)
        {
            if (vertical) { if (g.dpad.up.wasPressedThisFrame) v = 1; else if (g.dpad.down.wasPressedThisFrame) v = -1; }
            else { if (g.dpad.right.wasPressedThisFrame) v = 1; else if (g.dpad.left.wasPressedThisFrame) v = -1; }
            Vector2 s = g.leftStick.ReadValue();
            float a = vertical ? s.y : s.x;
            float prev = vertical ? stickPrevY : stickPrevX;
            if (v == 0 && Mathf.Abs(a) > 0.6f && Mathf.Abs(prev) <= 0.6f) v = a > 0f ? 1 : -1;
            if (vertical) stickPrevY = a; else stickPrevX = a;
        }
        return v;
    }

    private static bool AlgunhaEntrada()
    {
        if (ControisTactilesXeringas.Activo && ControisTactilesXeringas.HaiToqueActivo()) return true;
        Keyboard k = Keyboard.current;
        if (k != null && k.anyKey.isPressed) return true;
        Gamepad g = Gamepad.current;
        if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.04f || g.buttonSouth.isPressed || g.startButton.isPressed || g.dpad.ReadValue().sqrMagnitude > 0.1f)) return true;
        return false;
    }

    // ---------------- UI (Canvas en execución, sen prefabs)
    private void CrearUI()
    {
        fonteTitulo = Resources.Load<TMP_FontAsset>("Fonts/Cowboy Movie SDF");
        fonteTexto = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        GameObject cgo = new GameObject("CanvasArcade");
        cgo.transform.SetParent(transform, false);
        Canvas c = cgo.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cgo.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        GameObject fondo = new GameObject("Fondo");
        fondo.transform.SetParent(cgo.transform, false);
        Image im = fondo.AddComponent<Image>();
        im.color = Color.black; im.raycastTarget = false;
        Estirar(im.rectTransform, 0f, 1f);
        txtCabeceira = Texto(cgo.transform, "Cabeceira", fonteTexto, 34, corDestaque, 0.86f, 0.95f);
        txtTitulo = Texto(cgo.transform, "Titulo", fonteTitulo != null ? fonteTitulo : fonteTexto, 150, corTitulo, 0.62f, 0.88f);
        txtCorpo = Texto(cgo.transform, "Corpo", fonteTexto, 44, corTexto, 0.18f, 0.64f);
        txtPe = Texto(cgo.transform, "Pe", fonteTexto, 40, corTexto, 0.04f, 0.16f);
        txtPe.fontStyle = FontStyles.Bold;
        if (ControisTactilesXeringas.Activo) CrearUITactil(cgo.transform);
    }

    private void CrearUITactil(Transform canvasRoot)
    {
        GameObject saGo = new GameObject("SafeAreaTactil", typeof(RectTransform));
        saGo.transform.SetParent(canvasRoot, false);
        safeAreaTactil = saGo.GetComponent<RectTransform>();
        ControisTactilesXeringas.AplicarSafeArea(safeAreaTactil);

        // Botón SAÍR (esquina superior dereita, pantalla de título)
        rtBtnSairTactil = ControisTactilesXeringas.CrearBotonUI(
            safeAreaTactil, "BtnSairTactil", "SAÍR", fonteTexto,
            new Color(0.55f, 0.14f, 0.14f, 0.88f), Color.white, 34f, out _, out _);
        rtBtnSairTactil.anchorMin = rtBtnSairTactil.anchorMax = new Vector2(1f, 1f);
        rtBtnSairTactil.pivot = new Vector2(1f, 1f);
        rtBtnSairTactil.sizeDelta = new Vector2(190f, 84f);
        rtBtnSairTactil.anchoredPosition = new Vector2(-28f, -24f);

        // Botón SALTAR (esquina superior dereita, cartelas intro)
        rtBtnSaltarTactil = ControisTactilesXeringas.CrearBotonUI(
            safeAreaTactil, "BtnSaltarTactil", "SALTAR", fonteTexto,
            new Color(0.20f, 0.22f, 0.28f, 0.88f), Color.white, 34f, out _, out _);
        rtBtnSaltarTactil.anchorMin = rtBtnSaltarTactil.anchorMax = new Vector2(1f, 1f);
        rtBtnSaltarTactil.pivot = new Vector2(1f, 1f);
        rtBtnSaltarTactil.sizeDelta = new Vector2(210f, 84f);
        rtBtnSaltarTactil.anchoredPosition = new Vector2(-28f, -24f);

        // Panel táctil da pantalla de iniciais (▲, ▼, VOLVER, SEGUINTE/OK)
        panelIniciaisTactil = new GameObject("PanelIniciaisTactil", typeof(RectTransform));
        panelIniciaisTactil.transform.SetParent(safeAreaTactil, false);
        RectTransform piRt = panelIniciaisTactil.GetComponent<RectTransform>();
        piRt.anchorMin = new Vector2(0f, 0f);
        piRt.anchorMax = new Vector2(1f, 0.30f);
        piRt.offsetMin = piRt.offsetMax = Vector2.zero;

        Sprite tri = ControisTactilesXeringas.CrearSpriteTriangulo();
        rtBtnArribaTactil = BotonTrianguloIniciais(piRt, "BtnArriba", tri, 0f, -280f);
        rtBtnAbaixoTactil = BotonTrianguloIniciais(piRt, "BtnAbaixo", tri, 180f, -110f);

        rtBtnVolverTactil = ControisTactilesXeringas.CrearBotonUI(
            piRt, "BtnVolver", "VOLVER", fonteTexto,
            new Color(0.24f, 0.25f, 0.30f, 0.92f), corTexto, 36f, out _, out _);
        rtBtnVolverTactil.anchorMin = rtBtnVolverTactil.anchorMax = new Vector2(0.5f, 0.5f);
        rtBtnVolverTactil.sizeDelta = new Vector2(230f, 110f);
        rtBtnVolverTactil.anchoredPosition = new Vector2(110f, 0f);

        rtBtnSeguinteTactil = ControisTactilesXeringas.CrearBotonUI(
            piRt, "BtnSeguinte", "SEGUINTE", fonteTexto,
            new Color(0.28f, 0.78f, 0.36f, 0.92f), new Color(0.04f, 0.04f, 0.04f), 36f, out _, out txtBtnSeguinteTactil);
        rtBtnSeguinteTactil.anchorMin = rtBtnSeguinteTactil.anchorMax = new Vector2(0.5f, 0.5f);
        rtBtnSeguinteTactil.sizeDelta = new Vector2(260f, 110f);
        rtBtnSeguinteTactil.anchoredPosition = new Vector2(385f, 0f);
    }

    private static RectTransform BotonTrianguloIniciais(RectTransform pai, string nome, Sprite tri, float rotZ, float x)
    {
        RectTransform rt = ControisTactilesXeringas.CrearBotonUI(
            pai, nome, "", null,
            new Color(0.25f, 0.62f, 1f, 0.90f), Color.white, 36f, out _, out _);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(140f, 110f);
        rt.anchoredPosition = new Vector2(x, 0f);
        GameObject ico = new GameObject("Tri", typeof(RectTransform));
        ico.transform.SetParent(rt, false);
        Image im = ico.AddComponent<Image>();
        im.sprite = tri;
        im.color = new Color(0.04f, 0.04f, 0.04f);
        im.raycastTarget = false;
        RectTransform ir = im.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
        ir.sizeDelta = new Vector2(48f, 44f);
        ir.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        return rt;
    }

    private static void Estirar(RectTransform rt, float y0, float y1)
    {
        rt.anchorMin = new Vector2(0.04f, y0); rt.anchorMax = new Vector2(0.96f, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI Texto(Transform pai, string nome, TMP_FontAsset f, float tam, Color cor, float y0, float y1)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (f != null) t.font = f;
        t.fontSize = tam; t.color = cor; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        Estirar(t.rectTransform, y0, y1);
        return t;
    }

    private string MotivoTexto(Resultado r)
    {
        if (r.ganou) return "VITORIA";
        switch (r.motivo)
        {
            case XogoXeringas.Motivo.SenCartos: return "CHEJACHES SEN CARTOS";
            case XogoXeringas.Motivo.Disparo: return "COSERONTE A TIROS";
            case XogoXeringas.Motivo.Desmaio: return "DESMAIO";
        }
        return "FIN";
    }

    private string TaboaRecords(int destacar)
    {
        if (records.Count == 0) return "<size=80%>Aínda non hai récords. Sé o primeiro.</size>";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < records.Count && i < maxRecords; i++)
        {
            Record r = records[i];
            string ini = (r.iniciais ?? "").PadRight(6);
            string l = string.Format("<mspace=0.62em>{0,2}. {1} {2,7}</mspace>   <size=70%>{3}</size>", i + 1, ini, r.puntos, r.ganou ? "LUZ" : "—");
            if (i == destacar) l = "<color=#" + ColorUtility.ToHtmlStringRGB(corTitulo) + ">" + l + "</color>";
            sb.Append(l).Append('\n');
        }
        return sb.ToString();
    }

    private void Pintar()
    {
        bool tactil = ControisTactilesXeringas.Activo;
        if (rtBtnSairTactil != null) rtBtnSairTactil.gameObject.SetActive(estado == Estado.Titulo);
        if (rtBtnSaltarTactil != null) rtBtnSaltarTactil.gameObject.SetActive(estado == Estado.Intro);
        if (panelIniciaisTactil != null) panelIniciaisTactil.SetActive(estado == Estado.Iniciais);
        if (txtBtnSeguinteTactil != null) txtBtnSeguinteTactil.text = slot < 2 ? "SEGUINTE" : "OK";

        txtPe.alpha = 1f;
        txtCabeceira.text = "";
        switch (estado)
        {
            case Estado.Titulo:
                txtTitulo.text = "NON ME XIRINGUES"; txtTitulo.fontSize = 150;
                txtCorpo.text = "";
                txtPe.text = tactil ? "TOCA PARA XOGAR" : pulsaStart + "\n<size=60%>ESC / B: SAÍR DO XOGO</size>";
                break;
            case Estado.Records:
                txtTitulo.text = "RÉCORDS"; txtTitulo.fontSize = 110;
                if (fonteTitulo != null) txtTitulo.text = "RECORDS"; // a Cowboy non ten tiles
                txtCorpo.text = TaboaRecords(-1);
                txtPe.text = tactil ? "TOCA PARA XOGAR" : pulsaStart;
                break;
            case Estado.Intro:
                txtTitulo.text = "NON ME XIRINGUES"; txtTitulo.fontSize = 110; // título anónimo da intro (o protagonista non se nomea no xogo)
                txtCorpo.text = intro.Length > 0 ? intro[Mathf.Clamp(introIdx, 0, intro.Length - 1)] : "";
                txtCabeceira.text = (introIdx + 1) + " / " + intro.Length;
                txtPe.text = tactil ? "<size=75%>TOCA PARA SEGUIR</size>" : "<size=75%>A / ENTER: seguinte    START / ESC: saltar</size>";
                break;
            case Estado.Final:
            {
                Resultado r = ultimo;
                txtTitulo.text = MotivoTexto(r); txtTitulo.fontSize = 100;
                string cierre = r.ganou ? finalVitoria : r.motivo == XogoXeringas.Motivo.Disparo ? "" : r.motivo == XogoXeringas.Motivo.Desmaio ? finalDesmaio : finalSenCartos;
                txtCorpo.text = (string.IsNullOrEmpty(cierre) ? "" : cierre + "\n\n") + "<size=80%><mspace=0.6em>" +
                    string.Format("Diñeiro final  {0,8}\n", ProgressService.FormatMoney(r.dineiro)) +
                    string.Format("Chutas x{0}      {1,8}\n", r.chutas, r.chutas * bonusChuta) +
                    "</mspace></size><b>PUNTOS " + puntos + "</b>";
                txtPe.text = puntos < 0 ? (tactil ? "TOCA PARA CONTINUAR" : "PULSA START / ENTER") : tactil
                    ? (posNovo >= 0 ? "NOVO RÉCORD!  TOCA PARA CONTINUAR" : "TOCA PARA O TEU NOME")
                    : (posNovo >= 0 ? "NOVO RÉCORD!  PULSA START / ENTER" : "PULSA START / ENTER: O TEU NOME");
                break;
            }
            case Estado.Iniciais:
            {
                txtTitulo.text = posNovo >= 0 ? "NOVO RECORD" : "O TEU NOME"; txtTitulo.fontSize = 110;
                string cab = posNovo >= 0 ? "Posto " + (posNovo + 1) + " · " + puntos + " puntos" : puntos + " puntos · fóra do top " + maxRecords;
                System.Text.StringBuilder sb = new System.Text.StringBuilder("<size=60%>" + cab + "</size>\n\n<size=220%><mspace=0.8em>");
                for (int i = 0; i < 3; i++)
                {
                    if (i == slot) sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(corTitulo)).Append("><u>").Append(letras[i]).Append("</u></color>");
                    else sb.Append(letras[i]);
                    if (i < 2) sb.Append(' ');
                }
                sb.Append("</mspace></size>");
                txtCorpo.text = sb.ToString();
                txtPe.text = tactil ? "" : "<size=70%>ARRIBA / ABAIXO: letra   A / ENTER / DEREITA: seguinte   B / RETROCESO: volver   (ou teclea)</size>";
                break;
            }
            case Estado.GameOver:
                txtTitulo.text = "GAME OVER"; txtTitulo.fontSize = 130;
                txtCorpo.text = TaboaRecords(posNovo);
                txtPe.text = tactil ? "TOCA PARA VOLVER" : pulsaStart;
                break;
        }
    }
}

