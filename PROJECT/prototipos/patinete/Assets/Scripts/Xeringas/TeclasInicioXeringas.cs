using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Gráfico do teclado que se ve ao principio da pista, mentres sae "PREPÁRATE…" (intro da música).
// v20b: teclado español ISO completo (QWERTY con Ñ), debuxado por código con rectángulos e textos.
// As teclas que non se usan van en gris escuro con letra tenue; as do xogo, na súa posición real, en tres cores:
//  - moverse: W A S D e frechas (azul)
//  - pillar ao voo: Enter (verde, Enter ISO en L)
//  - lanzar: Retroceso (arriba á dereita da fila de números) e barra espaciadora (laranxa)
// Debaixo, a lenda coas tres cores. Créao MusicaXeringas cando amosa o texto da intro.
public class TeclasInicioXeringas : MonoBehaviour
{
    public static readonly Color CorMover = new Color(0.25f, 0.62f, 1f);
    public static readonly Color CorColler = new Color(0.30f, 0.85f, 0.38f);
    public static readonly Color CorLanzar = new Color(1f, 0.55f, 0.15f);
    public static readonly Color CorNeutra = new Color(0.20f, 0.21f, 0.24f);
    public static readonly Color CorTextoTenue = new Color(0.55f, 0.56f, 0.60f);
    public static readonly Color CorTextoActiva = new Color(0.04f, 0.04f, 0.04f);

    private const float U = 52f;    // lado dunha tecla de 1u
    private const float G = 6f;     // separación entre teclas
    private const float Paso = U + G;

    private GameObject canvas;
    private TMP_FontAsset fonte;

    public bool Visible => canvas != null && canvas.activeSelf;

    public void Amosar(bool v)
    {
        if (!v) { if (canvas != null) canvas.SetActive(false); return; }
        if (canvas == null) Crear();
        canvas.SetActive(true);
    }

    private void Crear()
    {
        CrearSprites();
        fonte = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        canvas = new GameObject("CanvasTeclasInicio");
        canvas.transform.SetParent(transform, false);
        Canvas c = canvas.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 55;
        CanvasScaler cs = canvas.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        const float anchoPrincipal = 15f;          // bloque principal
        const float ocoFrechas = 0.5f;             // separación co bloque de frechas
        const float xFrechas = anchoPrincipal + ocoFrechas;
        const float anchoTotal = xFrechas + 3f;    // 18,5 u
        const float altoTotal = 5f;                // 5 filas
        float anchoPx = anchoTotal * Paso - G;
        float altoPx = altoTotal * Paso - G;

        // panel escuro semitransparente para que se lea sobre a escena
        Image fondo = Panel("Fondo", canvas.transform, new Color(0f, 0f, 0f, 0.66f));
        RectTransform rf = fondo.rectTransform;
        rf.anchorMin = rf.anchorMax = new Vector2(0.5f, 0.5f);
        rf.sizeDelta = new Vector2(anchoPx + 70f, altoPx + 150f);
        rf.anchoredPosition = new Vector2(0f, -10f);

        // contedor do teclado: orixe na esquina superior esquerda
        GameObject gk = new GameObject("Teclado", typeof(RectTransform));
        gk.transform.SetParent(rf, false);
        RectTransform rk = gk.GetComponent<RectTransform>();
        rk.anchorMin = rk.anchorMax = new Vector2(0.5f, 0.5f);
        rk.pivot = new Vector2(0f, 1f);
        rk.sizeDelta = new Vector2(anchoPx, altoPx);
        rk.anchoredPosition = new Vector2(-anchoPx * 0.5f, rf.sizeDelta.y * 0.5f - 30f);

        Color N = CorNeutra, M = CorMover, C = CorColler, L = CorLanzar;

        // --- fila 0: números
        float x = 0f;
        foreach (string s in new[] { "º", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "'", "¡" }) { Tecla(rk, s, x, 0f, 1f, 1f, N); x += 1f; }
        Image tb = Tecla(rk, "", x, 0f, 2f, 1f, L, 20f);   // v20d: retroceso, só a frecha
        Simbolo(tb.rectTransform, spriteFrechaEsq, 46f, 30f);

        // --- fila 1: QWERTY
        Tecla(rk, "TAB", 0f, 1f, 1.5f, 1f, N, 20f);
        x = 1.5f;
        foreach (string s in new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "\u0060", "+" })
        { Tecla(rk, s, x, 1f, 1f, 1f, s == "W" ? M : N); x += 1f; }
        Tecla(rk, "", 13.5f, 1f, 1.5f, 1f, C);          // Enter ISO, parte superior

        // --- fila 2: ASDF con Ñ
        Tecla(rk, "BLOQ", 0f, 2f, 1.75f, 1f, N, 18f);
        x = 1.75f;
        foreach (string s in new[] { "A", "S", "D", "F", "G", "H", "J", "K", "L", "Ñ", "´", "Ç" })
        { Tecla(rk, s, x, 2f, 1f, 1f, (s == "A" || s == "S" || s == "D") ? M : N); x += 1f; }
        Tecla(rk, "", 13.75f, 2f, 1.25f, 1f, C);         // Enter ISO, parte inferior

        // Unión do Enter en L: tapa a separación entre as dúas partes
        Tapa(rk, C);
        SimboloEnter(rk);   // v20d: sen texto, frecha en ángulo

        // --- fila 3: ZXCV
        Tecla(rk, "MAYÚS", 0f, 3f, 1.25f, 1f, N, 16f);
        Tecla(rk, "< >", 1.25f, 3f, 1f, 1f, N, 20f);
        x = 2.25f;
        foreach (string s in new[] { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "-" }) { Tecla(rk, s, x, 3f, 1f, 1f, N); x += 1f; }
        Tecla(rk, "MAYÚS", 12.25f, 3f, 2.75f, 1f, N, 18f);

        // --- fila 4: inferior coa barra espaciadora
        string[] mods = { "CTRL", "WIN", "ALT" };
        for (int i = 0; i < 3; i++) Tecla(rk, mods[i], i * 1.25f, 4f, 1.25f, 1f, N, 16f);
        Tecla(rk, "", 3.75f, 4f, 6.25f, 1f, L, 22f);   // v20d: barra sen texto
        string[] mods2 = { "ALT GR", "WIN", "MENÚ", "CTRL" };
        for (int i = 0; i < 4; i++) Tecla(rk, mods2[i], 10f + i * 1.25f, 4f, 1.25f, 1f, N, 15f);

        // --- bloque de frechas en T invertida, aliñado coas dúas filas inferiores
        // v20d: frechas debuxadas con UI (triángulos), todas do mesmo estilo
        Simbolo(Tecla(rk, "", xFrechas + 1f, 3f, 1f, 1f, M).rectTransform, spriteTriangulo, 26f, 24f, 0f);
        Simbolo(Tecla(rk, "", xFrechas, 4f, 1f, 1f, M).rectTransform, spriteTriangulo, 26f, 24f, 90f);
        Simbolo(Tecla(rk, "", xFrechas + 1f, 4f, 1f, 1f, M).rectTransform, spriteTriangulo, 26f, 24f, 180f);
        Simbolo(Tecla(rk, "", xFrechas + 2f, 4f, 1f, 1f, M).rectTransform, spriteTriangulo, 26f, 24f, -90f);

        // --- lenda
        float ly = -rf.sizeDelta.y * 0.5f + 42f;
        Lenda(rf, -400f, ly, CorMover, "MOVERSE");
        Lenda(rf, -60f, ly, CorColler, "PILLAR AO VOO");
        Lenda(rf, 360f, ly, CorLanzar, "LANZAR");
    }

    // Rectángulo sen bordo que une as dúas partes do Enter ISO a través da separación entre filas.
    // A parte superior (13,5..15) sobresae 0,25 u pola esquerda respecto da inferior (13,75..15).
    private void Tapa(RectTransform rk, Color cor)
    {
        Image im = Panel("Enter_union", rk, cor);
        RectTransform rt = im.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(1.5f * Paso - G, G + 2f);
        rt.anchoredPosition = new Vector2(13.5f * Paso, -(Paso + U - 1f));
    }

    // ---------------- símbolos debuxados con UI (a fonte non ten eses glifos)
    private Sprite spriteTriangulo, spriteFrechaEsq, spriteEnter;

    private void CrearSprites()
    {
        spriteTriangulo = SpriteDe(64, 64, (x, y) =>
        {
            float fy = y / 63f;                 // 0 abaixo, 1 arriba
            float metade = (1f - fy) * 0.5f + 0.02f;
            return Mathf.Abs(x / 63f - 0.5f) <= metade && fy >= 0.04f && fy <= 0.96f;
        });
        spriteFrechaEsq = SpriteDe(96, 64, (x, y) =>
        {
            float fx = x / 95f, fy = y / 63f;
            bool hasta = Mathf.Abs(fy - 0.5f) <= 0.09f && fx >= 0.36f && fx <= 0.94f;
            bool cabeza = fx >= 0.06f && fx <= 0.40f && Mathf.Abs(fy - 0.5f) <= (fx - 0.06f) / 0.34f * 0.36f;
            return hasta || cabeza;
        });
        spriteEnter = SpriteDe(80, 72, (x, y) =>
        {
            float fx = x / 79f, fy = y / 71f;   // fy 0 abaixo
            bool vert = fx >= 0.76f && fx <= 0.88f && fy >= 0.40f && fy <= 0.90f;
            bool horz = fy >= 0.34f && fy <= 0.46f && fx >= 0.30f && fx <= 0.88f;
            bool cabeza = fx >= 0.08f && fx <= 0.34f && Mathf.Abs(fy - 0.40f) <= (fx - 0.08f) / 0.26f * 0.24f;
            return vert || horz || cabeza;
        });
    }

    private static Sprite SpriteDe(int w, int h, System.Func<int, int, bool> dentro)
    {
        Texture2D tx = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tx.filterMode = FilterMode.Bilinear; tx.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int n = 0;
                for (int sy = 0; sy < 3; sy++) for (int sx = 0; sx < 3; sx++)
                {
                    int xx = Mathf.Clamp(x + (sx - 1), 0, w - 1), yy = Mathf.Clamp(y + (sy - 1), 0, h - 1);
                    if (dentro(xx, yy)) n++;
                }
                px[y * w + x] = new Color32(255, 255, 255, (byte)(n * 255 / 9));
            }
        tx.SetPixels32(px); tx.Apply();
        return Sprite.Create(tx, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    private void Simbolo(RectTransform tecla, Sprite sp, float w, float h, float xiro = 0f)
    {
        GameObject go = new GameObject("Simbolo", typeof(RectTransform));
        go.transform.SetParent(tecla, false);
        Image im = go.AddComponent<Image>();
        im.sprite = sp; im.color = CorTextoActiva; im.raycastTarget = false;
        RectTransform rt = im.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = Vector2.zero;
        rt.localRotation = Quaternion.Euler(0f, 0f, xiro);
    }

    // Frecha en ángulo centrada no conxunto do Enter en L
    private void SimboloEnter(RectTransform rk)
    {
        GameObject go = new GameObject("Enter_simbolo", typeof(RectTransform));
        go.transform.SetParent(rk, false);
        Image im = go.AddComponent<Image>();
        im.sprite = spriteEnter; im.color = CorTextoActiva; im.raycastTarget = false;
        RectTransform rt = im.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(44f, 40f);
        float cx = 13.75f * Paso + (1.25f * Paso - G) * 0.5f;
        float cy = -1.5f * Paso;
        rt.anchoredPosition = new Vector2(cx, cy);
    }

    private Image Panel(string nome, Transform pai, Color cor)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        Image im = go.AddComponent<Image>();
        im.color = cor; im.raycastTarget = false;
        return im;
    }

    // Tecla en coordenadas de unidades: (x, y) esquina superior esquerda, (w, h) tamaño en u
    private Image Tecla(RectTransform pai, string txt, float xu, float yu, float wu, float hu, Color cor, float tam = 24f)
    {
        bool activa = cor != CorNeutra;
        Image im = Panel("Tecla_" + (txt.Length > 0 ? txt : "Enter"), pai, cor);
        RectTransform rt = im.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(wu * Paso - G, hu * Paso - G);
        rt.anchoredPosition = new Vector2(xu * Paso, -yu * Paso);
        Outline o = im.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, activa ? 0.8f : 0.55f); o.effectDistance = new Vector2(2f, -2f);
        if (txt.Length == 0) return im;
        GameObject gt = new GameObject("Texto", typeof(RectTransform));
        gt.transform.SetParent(rt, false);
        TextMeshProUGUI t = gt.AddComponent<TextMeshProUGUI>();
        if (fonte != null) t.font = fonte;
        t.text = txt; t.fontSize = tam; t.fontStyle = activa ? FontStyles.Bold : FontStyles.Normal;
        t.color = activa ? CorTextoActiva : CorTextoTenue;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform tr = t.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        return im;
    }

    private void Lenda(RectTransform pai, float x, float y, Color cor, string txt)
    {
        Image im = Panel("Cor_" + txt, pai, cor);
        RectTransform rt = im.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(40f, 40f);
        rt.anchoredPosition = new Vector2(x - 120f, y);
        GameObject gt = new GameObject("Lenda_" + txt, typeof(RectTransform));
        gt.transform.SetParent(pai, false);
        TextMeshProUGUI t = gt.AddComponent<TextMeshProUGUI>();
        if (fonte != null) t.font = fonte;
        t.text = txt; t.fontSize = 34; t.fontStyle = FontStyles.Bold;
        t.color = Color.white; t.alignment = TextAlignmentOptions.Left; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform tr = t.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(300f, 50f);
        tr.anchoredPosition = new Vector2(x + 60f, y);
    }
}
