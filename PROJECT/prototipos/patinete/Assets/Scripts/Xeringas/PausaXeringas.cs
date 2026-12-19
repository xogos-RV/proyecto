using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// PAUSA de Xeringas (historia e arcade): Start (mando) ou Esc / P (teclado) durante a partida.
// timeScale = 0, son en pausa (AudioListener.pause) agás a música (ignoreListenerPause) e panel coa
// lenda de botóns de teclado e mando. Start / Esc / P ou A / Enter continúan; B / Borrar sae
// (historia: menú; arcade: título). Mentres hai partida, XogoXeringas bloquea a pausa xeral do
// SceneController (que abría o menú Main) para que non se abran as dúas.
// Non se abre nas repeticións / demo nin coa cámara libre (F1 / Select).
[DefaultExecutionOrder(-2000)]
public class PausaXeringas : MonoBehaviour
{
    public static PausaXeringas Instance { get; private set; }
    public static bool EnPausa => Instance != null && Instance.pausado;

    [Tooltip("Opacidade do fondo escuro do panel")]
    [Range(0f, 1f)] public float opacidadeFondo = 0.78f;
    public Color corTitulo = new Color(0.98f, 0.8f, 0.22f);
    public Color corTexto = new Color(0.95f, 0.93f, 0.88f);

    private bool pausado;
    private float escalaAntes = 1f;
    private GameObject panel;
    private BrazoXeringas brazoPausado;
    private GameObject capaOculta;
    private RectTransform btnContinuarTactil, btnSairTactil, btnSairXogoTactil;

    private void Awake() { Instance = this; }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            if (pausado) { Time.timeScale = escalaAntes; AudioListener.pause = false; }
            Instance = null;
        }
    }

    private void Update()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (pausado)
        {
            if (ControisTactilesXeringas.Activo)
            {
                if (ControisTactilesXeringas.TocouRect(btnContinuarTactil)) { Continuar(); return; }
                if (ControisTactilesXeringas.TocouRect(btnSairTactil)) { Sair(); return; }
                if (ControisTactilesXeringas.TocouRect(btnSairXogoTactil)) { SairDoXogo.Sair(); return; }
            }
            if (PulsouPausa() || PulsouContinuar()) Continuar();
            else if (PulsouSair()) Sair();
            else if (PulsouSairDoXogo()) SairDoXogo.Sair();
            return;
        }
        if (xogo == null || xogo.Rematado || xogo.PausaPercorrido || RepeticionXeringas.EnRepeticion || ArcadeXeringas.DemoArcade) return;
        if (PulsouPausa() || ControisTactilesXeringas.PausaPulsada) Pausar();
    }

    public void Pausar()
    {
        if (pausado) return;
        pausado = true;
        escalaAntes = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        MusicaXeringas m = MusicaXeringas.Instance;
        if (m != null) foreach (AudioSource a in m.GetComponentsInChildren<AudioSource>(true)) a.ignoreListenerPause = true;
        AudioListener.pause = true;
        XogoXeringas xogo = XogoXeringas.Instance;
        brazoPausado = xogo != null && xogo.brazo != null && xogo.brazo.enabled ? xogo.brazo : null;
        if (brazoPausado != null) brazoPausado.enabled = false; // que A / RT non collan nin lancen en pausa
        // os bocadillos dos camellos e os popups (capaPopups do HUD) quedaban por riba do panel
        capaOculta = xogo != null && xogo.hud != null && xogo.hud.capaPopups != null && xogo.hud.capaPopups.gameObject.activeSelf ? xogo.hud.capaPopups.gameObject : null;
        if (capaOculta != null) capaOculta.SetActive(false);
        if (panel == null) CrearPanel();
        panel.SetActive(true);
    }

    public void Continuar()
    {
        if (!pausado) return;
        pausado = false;
        Time.timeScale = escalaAntes;
        AudioListener.pause = false;
        if (brazoPausado != null) brazoPausado.enabled = true;
        brazoPausado = null;
        if (panel != null) panel.SetActive(false);
        if (capaOculta != null) capaOculta.SetActive(true);
        capaOculta = null;
    }

    private void Sair()
    {
        // se se sae con Backspace, esa pulsación non debe lanzar ao volver ao xogo
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.backspaceKey.wasPressedThisFrame) BrazoXeringas.IgnorarBackspaceAtaSoltar();
        Continuar();
        if (ArcadeXeringas.PartidaArcade) { ArcadeXeringas.Abandonar(); return; }
        if (ArcadeXeringas.SesionArcade) { ArcadeXeringas.VolverAoTitulo(); return; }
        SceneController.PausaBloqueada = false;
        SceneController sc = FindAnyObjectByType<SceneController>();
        if (sc != null) sc.ReturnToMenu();
        else SceneManager.LoadScene("Main");
    }

    // ---------------- entrada
    private static bool PulsouPausa()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame)) return true;
        foreach (Gamepad g in Gamepad.all) if (g.startButton.wasPressedThisFrame) return true;
        return false;
    }

    private static bool PulsouContinuar()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) return true;
        foreach (Gamepad g in Gamepad.all) if (g.buttonSouth.wasPressedThisFrame) return true;
        return false;
    }

    private static bool PulsouSair()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.backspaceKey.wasPressedThisFrame) return true;
        foreach (Gamepad g in Gamepad.all) if (g.buttonEast.wasPressedThisFrame) return true;
        return false;
    }

    // Q (teclado) ou Y (mando): pechar o xogo
    private static bool PulsouSairDoXogo()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.qKey.wasPressedThisFrame) return true;
        foreach (Gamepad g in Gamepad.all) if (g.buttonNorth.wasPressedThisFrame) return true;
        return false;
    }

    // ---------------- UI (Canvas en execución)
    public static string Lenda(bool arcade) =>
        "<b>ACCIÓN</b>\t<b>TECLADO</b>\t<b>MANDO</b>\n" +
        "MOVERSE\tA-D / FRECHAS\tSTICK ESQ.\n" +
        "COLLER (A TEMPO)\tENTER\tA\n" +
        "LANZAR (MANTER E SOLTAR)\tESPAZO / RETROCESO\tRT\n" +
        "PAUSA / CONTINUAR\tESC / P\tSTART\n" +
        (arcade ? "SAÍR AO TÍTULO" : "SAÍR AO MENÚ") + "\tRETROCESO\tB\n" +
        "SAÍR DO XOGO\tQ\tY";

    private void CrearPanel()
    {
        TMP_FontAsset fTitulo = Resources.Load<TMP_FontAsset>("Fonts/Cowboy Movie SDF");
        TMP_FontAsset fTexto = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        panel = new GameObject("PanelPausa");
        panel.transform.SetParent(transform, false);
        Canvas c = panel.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 32000; // por riba do HUD e dos bocadillos dos camellos
        CanvasScaler cs = panel.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        GameObject f = new GameObject("Fondo", typeof(RectTransform));
        f.transform.SetParent(panel.transform, false);
        Image im = f.AddComponent<Image>();
        im.color = new Color(0f, 0f, 0f, opacidadeFondo); im.raycastTarget = false;
        RectTransform rf = im.rectTransform; rf.anchorMin = Vector2.zero; rf.anchorMax = Vector2.one; rf.offsetMin = rf.offsetMax = Vector2.zero;

        TextMeshProUGUI t = Texto("Titulo", fTitulo != null ? fTitulo : fTexto, 130, corTitulo, 0.72f, 0.9f);
        t.text = "PAUSA";
        t.outlineWidth = 0.2f; t.outlineColor = new Color32(0, 0, 0, 255);

        bool arcade = ArcadeXeringas.PartidaArcade;
        if (ControisTactilesXeringas.Activo)
        {
            btnContinuarTactil = BotonPausaTactil(fTexto, "BtnContinuar", "CONTINUAR", new Color(0.24f, 0.74f, 0.34f, 0.92f), new Color(0.04f, 0.04f, 0.04f), 80f);
            btnSairTactil = BotonPausaTactil(fTexto, "BtnSairTitulo", arcade ? "SAÍR AO TÍTULO" : "SAÍR AO MENÚ", new Color(0.24f, 0.25f, 0.30f, 0.92f), corTexto, -60f);
            btnSairXogoTactil = BotonPausaTactil(fTexto, "BtnSairXogo", "SAÍR DO XOGO", new Color(0.72f, 0.16f, 0.14f, 0.92f), Color.white, -200f);
            return;
        }
        string[] filas = Lenda(arcade).Split('\n');
        float y1 = 0.66f, alto = 0.075f;
        for (int i = 0; i < filas.Length; i++)
        {
            string[] col = filas[i].Split('\t');
            float a = y1 - (i + 1) * alto, b = y1 - i * alto;
            Color cor = i == 0 ? corTitulo : corTexto;
            Columna("Fila" + i + "_Accion", fTexto, col[0], cor, 0.12f, 0.5f, a, b, TextAlignmentOptions.Right);
            Columna("Fila" + i + "_Teclado", fTexto, col.Length > 1 ? col[1] : "", cor, 0.515f, 0.755f, a, b, TextAlignmentOptions.Center);
            Columna("Fila" + i + "_Mando", fTexto, col.Length > 2 ? col[2] : "", cor, 0.755f, 0.92f, a, b, TextAlignmentOptions.Center);
        }
        TextMeshProUGUI pe = Texto("Pe", fTexto, 34, corTexto, 0.08f, 0.16f);
        pe.text = "START / ESC / P: CONTINUAR";
        pe.alpha = 0.8f;
    }

    private TextMeshProUGUI Texto(string nome, TMP_FontAsset f, float tam, Color cor, float y0, float y1)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (f != null) t.font = f;
        t.fontSize = tam; t.color = cor; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.05f, y0); rt.anchorMax = new Vector2(0.95f, y1); rt.offsetMin = rt.offsetMax = Vector2.zero;
        return t;
    }

    private void Columna(string nome, TMP_FontAsset f, string txt, Color cor, float x0, float x1, float y0, float y1, TextAlignmentOptions al)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (f != null) t.font = f;
        t.text = txt; t.fontSize = 40; t.color = cor; t.alignment = al; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1); rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private RectTransform BotonPausaTactil(TMP_FontAsset f, string nome, string txt, Color corFondo, Color corTxt, float y)
    {
        RectTransform rt = ControisTactilesXeringas.CrearBotonUI(panel.transform, nome, txt, f, corFondo, corTxt, 44f, out _, out _);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(560f, 108f);
        rt.anchoredPosition = new Vector2(0f, y);
        return rt;
    }

    // Probas (Pipeline)
    public void ProbaPausar() { Pausar(); }
    public void ProbaContinuar() { Continuar(); }
}
