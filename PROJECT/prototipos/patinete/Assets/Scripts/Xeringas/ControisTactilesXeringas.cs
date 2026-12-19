using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

// Controis táctiles para Android / móbil en «Non me xiringues» (Xeringas + ArcadeXeringas).
// En PC (Application.isMobilePlatform == false) non se crea nada nin cambia o comportamento.
// Execútase antes de PausaXeringas (-2000), RepeticionXeringas (-1000), XogoXeringas (-100) e BrazoXeringas (0)
// para que todos lean o estado táctil do frame actual sen retardo.
// Multitouch directo con Touchscreen.current (por touchId e RectTransformUtility), sen depender de EventSystem:
//  - Calquera zona libre da pantalla: arrastrar en horizontal para mover o brazo 1:1.
//  - Abaixo á dereita: botóns redondos PILLAR AO VOO (verde) e LANZAR (laranxa, manter para cargar e soltar).
//  - Arriba á dereita (respectando Screen.safeArea): botón discreto de PAUSA (II).
[DefaultExecutionOrder(-3000)]
public class ControisTactilesXeringas : MonoBehaviour
{
    // Só para probas manuais no Editor se fixese falta; en PC sempre é false.
    public static bool ForzarTactil;
    public static bool Activo => Application.isMobilePlatform || ForzarTactil;

    public static ControisTactilesXeringas Instance { get; private set; }

    // Estado táctil de partida do frame actual (lido por BrazoXeringas e PausaXeringas)
    public static float EixoX { get; private set; }
    public static float DeltaMundoX { get; private set; }
    public static bool Arrastando => Instance != null && Instance.idMover >= 0;
    public static bool CollerPulsado { get; private set; }
    public static bool LanzarPulsado { get; private set; }
    public static bool LanzarMantido { get; private set; }
    public static bool PausaPulsada { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigurarOrientacion()
    {
        if (!Application.isMobilePlatform) return;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.orientation = ScreenOrientation.AutoRotation;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Inicializar()
    {
        if (!Activo || Instance != null) return;
        GameObject go = new GameObject("ControisTactilesXeringas");
        DontDestroyOnLoad(go);
        go.AddComponent<ControisTactilesXeringas>();
    }

    // ---------------- Utilidades táctiles (Input System Touchscreen.current)
    public static bool TocouPantalla()
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return false;
        var touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
            if (touches[i].phase.ReadValue() == InputTouchPhase.Began && !BotonMuteXeringas.PuntoSobreBoton(touches[i].position.ReadValue())) return true;
        return false;
    }

    public static bool HaiToqueActivo()
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return false;
        var touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
        {
            InputTouchPhase p = touches[i].phase.ReadValue();
            if (p == InputTouchPhase.Began || p == InputTouchPhase.Moved || p == InputTouchPhase.Stationary)
                return true;
        }
        return false;
    }

    public static bool TocouRect(RectTransform rt)
    {
        if (rt == null || !rt.gameObject.activeInHierarchy) return false;
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return false;
        var touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
        {
            TouchControl tc = touches[i];
            if (tc.phase.ReadValue() != InputTouchPhase.Began) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, tc.position.ReadValue(), null))
                return true;
        }
        return false;
    }

    public static bool TocouForaDe(params RectTransform[] excluidos)
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return false;
        var touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
        {
            TouchControl tc = touches[i];
            if (tc.phase.ReadValue() != InputTouchPhase.Began) continue;
            Vector2 pos = tc.position.ReadValue();
            if (BotonMuteXeringas.PuntoSobreBoton(pos)) continue; // toque sobre o botón de mute: non conta
            bool dentro = false;
            if (excluidos != null)
            {
                for (int j = 0; j < excluidos.Length; j++)
                {
                    RectTransform rt = excluidos[j];
                    if (rt != null && rt.gameObject.activeInHierarchy &&
                        RectTransformUtility.RectangleContainsScreenPoint(rt, pos, null))
                    {
                        dentro = true;
                        break;
                    }
                }
            }
            if (!dentro) return true;
        }
        return false;
    }

    public static void AplicarSafeArea(RectTransform rt)
    {
        if (rt == null || Screen.width <= 0 || Screen.height <= 0) return;
        Rect sa = Screen.safeArea;
        Vector2 min = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
        Vector2 max = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Sprite spriteTrianguloCache;
    public static Sprite CrearSpriteTriangulo()
    {
        if (spriteTrianguloCache != null) return spriteTrianguloCache;
        const int w = 64, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float fy = y / (float)(h - 1);
            float metade = (1f - fy) * 0.48f + 0.02f;
            for (int x = 0; x < w; x++)
            {
                float fx = x / (float)(w - 1);
                bool dentro = Mathf.Abs(fx - 0.5f) <= metade && fy >= 0.06f && fy <= 0.94f;
                px[y * w + x] = dentro ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        spriteTrianguloCache = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return spriteTrianguloCache;
    }

    private static Sprite spriteCirculoCache;
    public static Sprite CrearSpriteCirculo()
    {
        if (spriteCirculoCache != null) return spriteCirculoCache;
        const int sz = 128;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[sz * sz];
        float c = (sz - 1) * 0.5f;
        float rExt = c - 1.5f;
        float rBordo = rExt - 5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float alpha = Mathf.Clamp01((rExt - d) * 0.9f + 0.5f);
                if (alpha <= 0.001f) { px[y * sz + x] = Color.clear; continue; }
                float interior = Mathf.Clamp01((rBordo - d) * 0.9f + 0.5f);
                float lum = Mathf.Lerp(0.28f, 1f, interior);
                px[y * sz + x] = new Color(lum, lum, lum, alpha);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        spriteCirculoCache = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return spriteCirculoCache;
    }

    public static RectTransform CrearBotonUI(
        Transform pai, string nome, string texto, TMP_FontAsset fonte,
        Color corFondo, Color corTexto, float tamFonte,
        out Image fondoImg, out TextMeshProUGUI label)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        fondoImg = go.AddComponent<Image>();
        fondoImg.color = corFondo;
        fondoImg.raycastTarget = false;
        Outline o = go.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.75f);
        o.effectDistance = new Vector2(3f, -3f);

        GameObject gt = new GameObject("Texto", typeof(RectTransform));
        gt.transform.SetParent(go.transform, false);
        label = gt.AddComponent<TextMeshProUGUI>();
        if (fonte != null) label.font = fonte;
        label.text = texto;
        label.fontSize = tamFonte;
        label.fontStyle = FontStyles.Bold;
        label.color = corTexto;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform tr = label.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(8f, 4f);
        tr.offsetMax = new Vector2(-8f, -4f);

        return go.GetComponent<RectTransform>();
    }

    // ---------------- HUD táctil en partida (Xeringas)
    private GameObject canvasGo;
    private RectTransform safeAreaRt;
    private RectTransform rtColler, rtLanzar, rtPausa;
    private Image imgColler, imgLanzar, imgCargaLanzar;
    private TextMeshProUGUI txtColler, txtLanzar;
    private Rect ultimoSafeArea;
    private int ultimoW, ultimoH;

    // Seguimento por dedo (touchId)
    private int idMover = -1;
    private float moverPrevX;
    private int idColler = -1;
    private int idLanzar = -1;

    private static readonly Color CorCollerBase = new Color(0.30f, 0.85f, 0.38f, 0.80f);
    private static readonly Color CorCollerPreme = new Color(0.45f, 0.98f, 0.52f, 0.96f);
    private static readonly Color CorLanzarBase = new Color(1.00f, 0.55f, 0.15f, 0.82f);
    private static readonly Color CorLanzarPreme = new Color(1.00f, 0.72f, 0.25f, 0.97f);
    private static readonly Color CorLanzarSenChutas = new Color(0.42f, 0.36f, 0.32f, 0.48f);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            LimparEstado();
            Instance = null;
        }
    }

    private void LimparEstado()
    {
        EixoX = 0f;
        DeltaMundoX = 0f;
        CollerPulsado = false;
        LanzarPulsado = false;
        LanzarMantido = false;
        PausaPulsada = false;
        idMover = -1;
        idColler = -1;
        idLanzar = -1;
    }

    private void Update()
    {
        DeltaMundoX = 0f;
        CollerPulsado = false;
        LanzarPulsado = false;
        PausaPulsada = false;

        if (!Activo)
        {
            if (canvasGo != null && canvasGo.activeSelf) canvasGo.SetActive(false);
            LimparEstado();
            return;
        }

        XogoXeringas xogo = XogoXeringas.Instance;
        bool enPartida = xogo != null
            && xogo.Xogando
            && !PausaXeringas.EnPausa
            && !RepeticionXeringas.EnRepeticion
            && !ArcadeXeringas.DemoArcade;

        if (!enPartida)
        {
            if (canvasGo != null && canvasGo.activeSelf) canvasGo.SetActive(false);
            LimparEstado();
            return;
        }

        if (canvasGo == null) CrearHUDPartida();
        if (!canvasGo.activeSelf) canvasGo.SetActive(true);
        ActualizarSafeAreaSeCambiou();

        LerToquesPartida(xogo);
        ActualizarFeedbackVisual(xogo);
    }

    private void ActualizarSafeAreaSeCambiou()
    {
        if (safeAreaRt == null) return;
        if (ultimoSafeArea != Screen.safeArea || ultimoW != Screen.width || ultimoH != Screen.height)
        {
            ultimoSafeArea = Screen.safeArea;
            ultimoW = Screen.width;
            ultimoH = Screen.height;
            AplicarSafeArea(safeAreaRt);
        }
    }

    private void LerToquesPartida(XogoXeringas xogo)
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null)
        {
            EixoX = 0f;
            LanzarMantido = false;
            idMover = idColler = idLanzar = -1;
            return;
        }

        bool moverVivo = false;
        bool collerVivo = false;
        bool lanzarVivo = false;
        float moverPosX = moverPrevX;

        var touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
        {
            TouchControl tc = touches[i];
            InputTouchPhase phase = tc.phase.ReadValue();
            if (phase == InputTouchPhase.None) continue;

            int id = tc.touchId.ReadValue();
            Vector2 pos = tc.position.ReadValue();
            bool activo = phase == InputTouchPhase.Began || phase == InputTouchPhase.Moved || phase == InputTouchPhase.Stationary;

            if (phase == InputTouchPhase.Began)
            {
                if (BotonMuteXeringas.PuntoSobreBoton(pos)) continue;
                if (rtPausa != null && RectTransformUtility.RectangleContainsScreenPoint(rtPausa, pos, null))
                {
                    PausaPulsada = true;
                    continue;
                }
                if (rtColler != null && RectTransformUtility.RectangleContainsScreenPoint(rtColler, pos, null))
                {
                    CollerPulsado = true;
                    idColler = id;
                    collerVivo = true;
                    continue;
                }
                if (rtLanzar != null && RectTransformUtility.RectangleContainsScreenPoint(rtLanzar, pos, null))
                {
                    LanzarPulsado = true;
                    idLanzar = id;
                    lanzarVivo = true;
                    continue;
                }
                // Calquera zona libre da pantalla: arrastre horizontal directo para mover o brazo
                if (idMover < 0)
                {
                    idMover = id;
                    moverPrevX = pos.x;
                    moverPosX = pos.x;
                    moverVivo = true;
                }
            }
            else if (activo)
            {
                if (id == idMover) { moverVivo = true; moverPosX = pos.x; }
                if (id == idColler) collerVivo = true;
                if (id == idLanzar) lanzarVivo = true;
            }
        }

        if (!collerVivo) idColler = -1;
        if (!lanzarVivo) idLanzar = -1;
        LanzarMantido = idLanzar >= 0;

        if (moverVivo && Screen.width > 0)
        {
            float dxPx = moverPosX - moverPrevX;
            moverPrevX = moverPosX;

            BrazoXeringas brazo = xogo != null ? xogo.brazo : null;
            float limX = brazo != null ? brazo.limiteX : 4.2f;

            // Un arrastre do 55 % do ancho da pantalla percorre todo o corredor (-limiteX .. +limiteX) 1:1
            float metrosPorPx = (2f * limX) / (Screen.width * 0.55f);
            DeltaMundoX = dxPx * metrosPorPx;
            EixoX = 0f;
        }
        else
        {
            idMover = -1;
            DeltaMundoX = 0f;
            EixoX = 0f;
        }
    }

    private void ActualizarFeedbackVisual(XogoXeringas xogo)
    {
        BrazoXeringas brazo = xogo != null ? xogo.brazo : null;
        bool tenChutas = brazo == null || brazo.Chutas > 0 || brazo.ProxectilEnMan != null;
        float carga01 = brazo != null && brazo.Cargando ? brazo.Carga01 : 0f;

        if (imgColler != null)
        {
            imgColler.color = idColler >= 0 ? CorCollerPreme : CorCollerBase;
            rtColler.localScale = idColler >= 0 ? Vector3.one * 0.93f : Vector3.one;
        }

        if (imgLanzar != null)
        {
            if (!tenChutas) imgLanzar.color = CorLanzarSenChutas;
            else imgLanzar.color = idLanzar >= 0 ? CorLanzarPreme : CorLanzarBase;
            rtLanzar.localScale = idLanzar >= 0 ? Vector3.one * 0.94f : Vector3.one;
        }

        if (imgCargaLanzar != null)
        {
            imgCargaLanzar.fillAmount = carga01;
            imgCargaLanzar.enabled = carga01 > 0.01f;
        }
    }

    private void CrearHUDPartida()
    {
        TMP_FontAsset fonte = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        canvasGo = new GameObject("CanvasControisTactiles");
        canvasGo.transform.SetParent(transform, false);
        Canvas c = canvasGo.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 100; // por riba do HUD (0) e da intro (55), por debaixo de Pausa (32000)
        CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        GameObject saGo = new GameObject("SafeArea", typeof(RectTransform));
        saGo.transform.SetParent(canvasGo.transform, false);
        safeAreaRt = saGo.GetComponent<RectTransform>();
        AplicarSafeArea(safeAreaRt);
        ultimoSafeArea = Screen.safeArea;
        ultimoW = Screen.width;
        ultimoH = Screen.height;

        // --- Botón PAUSA (arriba á dereita, libre de vidas e tempo)
        rtPausa = CrearBotonUI(
            safeAreaRt, "BtnPausa", "II", fonte,
            new Color(0.08f, 0.08f, 0.10f, 0.68f), Color.white, 42f,
            out _, out _);
        rtPausa.anchorMin = rtPausa.anchorMax = new Vector2(1f, 1f);
        rtPausa.pivot = new Vector2(1f, 1f);
        rtPausa.sizeDelta = new Vector2(96f, 96f);
        rtPausa.anchoredPosition = new Vector2(-28f, -24f);

        Sprite circulo = CrearSpriteCirculo();

        // --- Botón redondo LANZAR (abaixo á dereita, por riba do marcador de cartos/xeringas)
        rtLanzar = CrearBotonUI(
            safeAreaRt, "BtnLanzar", "LANZAR", fonte,
            CorLanzarBase, new Color(0.04f, 0.04f, 0.04f), 34f,
            out imgLanzar, out txtLanzar);
        imgLanzar.sprite = circulo;
        Outline oL = rtLanzar.GetComponent<Outline>();
        if (oL != null) Destroy(oL);
        rtLanzar.anchorMin = rtLanzar.anchorMax = new Vector2(1f, 0f);
        rtLanzar.pivot = new Vector2(1f, 0f);
        rtLanzar.sizeDelta = new Vector2(210f, 210f);
        rtLanzar.anchoredPosition = new Vector2(-36f, 170f);

        // Recheo circular de carga dentro do botón LANZAR
        GameObject bcGo = new GameObject("BarraCargaTactil", typeof(RectTransform));
        bcGo.transform.SetParent(rtLanzar, false);
        bcGo.transform.SetSiblingIndex(0);
        imgCargaLanzar = bcGo.AddComponent<Image>();
        imgCargaLanzar.sprite = circulo;
        imgCargaLanzar.type = Image.Type.Filled;
        imgCargaLanzar.fillMethod = Image.FillMethod.Radial360;
        imgCargaLanzar.fillOrigin = (int)Image.Origin360.Top;
        imgCargaLanzar.fillClockwise = true;
        imgCargaLanzar.fillAmount = 0f;
        imgCargaLanzar.color = new Color(1f, 0.96f, 0.65f, 0.55f);
        imgCargaLanzar.raycastTarget = false;
        imgCargaLanzar.enabled = false;
        RectTransform bcr = imgCargaLanzar.rectTransform;
        bcr.anchorMin = Vector2.zero;
        bcr.anchorMax = Vector2.one;
        bcr.offsetMin = Vector2.zero;
        bcr.offsetMax = Vector2.zero;

        // --- Botón redondo PILLAR AO VOO (á esquerda de LANZAR)
        rtColler = CrearBotonUI(
            safeAreaRt, "BtnPillar", "PILLAR\nAO VOO", fonte,
            CorCollerBase, new Color(0.04f, 0.04f, 0.04f), 30f,
            out imgColler, out txtColler);
        imgColler.sprite = circulo;
        txtColler.textWrappingMode = TextWrappingModes.Normal;
        Outline oC = rtColler.GetComponent<Outline>();
        if (oC != null) Destroy(oC);
        rtColler.anchorMin = rtColler.anchorMax = new Vector2(1f, 0f);
        rtColler.pivot = new Vector2(1f, 0f);
        rtColler.sizeDelta = new Vector2(210f, 210f);
        rtColler.anchoredPosition = new Vector2(-280f, 170f);
    }
}
