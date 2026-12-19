using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Gráfico interactivo do teclado ao principio da partida.
// Teclado español ISO completo (QWERTY con Ñ), debuxado por código con rectángulos e textos.
// As teclas que non se usan van en gris escuro con letra tenue; as do xogo, na súa posición real, en tres cores:
//  - moverse: W A S D e frechas (azul) / stick esquerdo ou D-pad no mando
//  - pillar ao voo: Enter en L (verde) / botón A no mando
//  - lanzar: Retroceso e barra espaciadora (laranxa) / gatillo RT no mando
// O xogador debe pulsar polo menos unha tecla de cada cor: vense as pulsacións en tempo real,
// cada grupo satisfeito pasa a cor ouro (cun check na lenda e son de moeda) e, ao completar
// os tres grupos, péchase tras unha breve pausa e arranca a partida.
public class TeclasInicioXeringas : MonoBehaviour
{
    public enum Grupo { Mover = 0, Coller = 1, Lanzar = 2 }

    public static readonly Color CorMover = new Color(0.25f, 0.62f, 1f);
    public static readonly Color CorColler = new Color(0.30f, 0.85f, 0.38f);
    public static readonly Color CorLanzar = new Color(1f, 0.55f, 0.15f);
    public static readonly Color CorOuro = new Color(1f, 0.84f, 0.20f);
    public static readonly Color CorOuroTexto = new Color(1f, 0.90f, 0.38f);
    public static readonly Color CorBordoOuro = new Color(0.38f, 0.24f, 0f, 0.95f);
    public static readonly Color CorBordoNormal = new Color(0f, 0f, 0f, 0.8f);
    public static readonly Color CorNeutra = new Color(0.20f, 0.21f, 0.24f);
    public static readonly Color CorTextoTenue = new Color(0.55f, 0.56f, 0.60f);
    public static readonly Color CorTextoActiva = new Color(0.04f, 0.04f, 0.04f);

    private const float U = 52f;    // lado dunha tecla de 1u
    private const float G = 6f;     // separación entre teclas
    private const float Paso = U + G;
    private const float EsperaFin = 0.55f;
    private const float UmbralMando = 0.35f;

    public Action AoCompletar;

    private GameObject canvas;
    private TMP_FontAsset fonte;

    private class TeclaVisual
    {
        public Grupo grupo;
        public Key[] teclas;
        public Color corBase;
        public RectTransform rect;
        public Image[] imaxes;
        public Outline[] bordes;
        public float pulso;
        public bool premida;
    }

    private class LendaVisual
    {
        public Grupo grupo;
        public Color corBase;
        public Image cadro;
        public Image check;
        public TextMeshProUGUI texto;
        public float pulso;
    }

    private class TarxetaTactil
    {
        public Grupo grupo;
        public Color corBase;
        public RectTransform rect;
        public Image caixa;
        public Image check;
        public TextMeshProUGUI textoAccion;
        public float pulso;
    }

    private readonly List<TeclaVisual> teclasVisuais = new List<TeclaVisual>();
    private readonly LendaVisual[] lendas = new LendaVisual[3];
    private readonly TarxetaTactil[] tarxetas = new TarxetaTactil[3];
    private readonly bool[] satisfeito = new bool[3];

    private TeclaVisual teclaFrechaArriba, teclaFrechaAbaixo, teclaFrechaEsq, teclaFrechaDer;
    private TeclaVisual teclaEnter, teclaEspazo, teclaRetroceso;

    private bool mandoMoverPrevio, mandoLanzarPrevio;
    private bool completado;
    private float tFin;

    private AudioSource fonteMoeda;
    private AudioClip clipMoedaFallback;

    public bool Visible => canvas != null && canvas.activeSelf;
    public bool Completado => completado;

    public void Amosar(bool v)
    {
        if (!v)
        {
            if (canvas != null) canvas.SetActive(false);
            return;
        }
        if (canvas == null) Crear();
        ReiniciarEstado();
        canvas.SetActive(true);
    }

    private void ReiniciarEstado()
    {
        for (int i = 0; i < 3; i++) satisfeito[i] = false;
        completado = false;
        tFin = 0f;
        mandoMoverPrevio = false;
        mandoLanzarPrevio = false;

        for (int i = 0; i < teclasVisuais.Count; i++)
        {
            TeclaVisual tv = teclasVisuais[i];
            tv.pulso = 0f;
            tv.premida = false;
            tv.rect.localScale = Vector3.one;
            for (int j = 0; j < tv.imaxes.Length; j++) tv.imaxes[j].color = tv.corBase;
            for (int j = 0; j < tv.bordes.Length; j++) tv.bordes[j].effectColor = CorBordoNormal;
        }

        for (int i = 0; i < lendas.Length; i++)
        {
            LendaVisual lv = lendas[i];
            if (lv == null) continue;
            lv.pulso = 0f;
            lv.cadro.color = lv.corBase;
            lv.cadro.rectTransform.localScale = Vector3.one;
            if (lv.check != null) lv.check.gameObject.SetActive(false);
            lv.texto.color = Color.white;
        }

        for (int i = 0; i < tarxetas.Length; i++)
        {
            TarxetaTactil tt = tarxetas[i];
            if (tt == null) continue;
            tt.pulso = 0f;
            tt.caixa.color = tt.corBase;
            tt.rect.localScale = Vector3.one;
            if (tt.check != null) tt.check.gameObject.SetActive(false);
            if (tt.textoAccion != null) tt.textoAccion.color = Color.white;
        }
    }

    private void Update()
    {
        if (!Visible || PausaXeringas.EnPausa) return;

        float dt = Time.unscaledDeltaTime;

        if (ControisTactilesXeringas.Activo) ActualizarTactil(dt);
        else ActualizarTecladoEMando(dt);

        if (TodosSatisfeitos() && !completado)
        {
            tFin += dt;
            if (tFin >= EsperaFin)
            {
                completado = true;
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.backspaceKey.isPressed) BrazoXeringas.IgnorarBackspaceAtaSoltar();
                Amosar(false);
                AoCompletar?.Invoke();
            }
        }
    }

    private void ActualizarTecladoEMando(float dt)
    {
        Keyboard kb = Keyboard.current;

        // Estado das teclas do teclado
        for (int i = 0; i < teclasVisuais.Count; i++)
        {
            TeclaVisual tv = teclasVisuais[i];
            bool down = false;
            bool held = false;
            if (kb != null && tv.teclas != null)
            {
                for (int k = 0; k < tv.teclas.Length; k++)
                {
                    var ctrl = kb[tv.teclas[k]];
                    if (ctrl.wasPressedThisFrame) down = true;
                    if (ctrl.isPressed) held = true;
                }
            }
            tv.premida = held;
            if (down)
            {
                tv.pulso = 1f;
                Satisfacer(tv.grupo);
            }
        }

        // Controis equivalentes no mando (stick / D-pad, A, RT)
        bool mandoMoverAgora = false;
        bool mandoLanzarAgora = false;
        foreach (Gamepad g in Gamepad.all)
        {
            Vector2 st = g.leftStick.ReadValue();
            Vector2 dp = g.dpad.ReadValue();
            Vector2 dir = st.sqrMagnitude >= dp.sqrMagnitude ? st : dp;
            if (dir.sqrMagnitude > UmbralMando * UmbralMando)
            {
                mandoMoverAgora = true;
                if (dir.y > UmbralMando && teclaFrechaArriba != null) { teclaFrechaArriba.premida = true; if (!mandoMoverPrevio) teclaFrechaArriba.pulso = 1f; }
                if (dir.y < -UmbralMando && teclaFrechaAbaixo != null) { teclaFrechaAbaixo.premida = true; if (!mandoMoverPrevio) teclaFrechaAbaixo.pulso = 1f; }
                if (dir.x < -UmbralMando && teclaFrechaEsq != null) { teclaFrechaEsq.premida = true; if (!mandoMoverPrevio) teclaFrechaEsq.pulso = 1f; }
                if (dir.x > UmbralMando && teclaFrechaDer != null) { teclaFrechaDer.premida = true; if (!mandoMoverPrevio) teclaFrechaDer.pulso = 1f; }
            }

            if (g.buttonSouth.wasPressedThisFrame)
            {
                if (teclaEnter != null) teclaEnter.pulso = 1f;
                Satisfacer(Grupo.Coller);
            }
            if (g.buttonSouth.isPressed && teclaEnter != null) teclaEnter.premida = true;

            float rt = g.rightTrigger.ReadValue();
            if (rt > UmbralMando || g.rightTrigger.isPressed)
            {
                mandoLanzarAgora = true;
                if (teclaEspazo != null) { teclaEspazo.premida = true; if (!mandoLanzarPrevio) teclaEspazo.pulso = 1f; }
                if (teclaRetroceso != null) { teclaRetroceso.premida = true; if (!mandoLanzarPrevio) teclaRetroceso.pulso = 1f; }
            }
        }

        if (mandoMoverAgora && !mandoMoverPrevio) Satisfacer(Grupo.Mover);
        if (mandoLanzarAgora && !mandoLanzarPrevio) Satisfacer(Grupo.Lanzar);
        mandoMoverPrevio = mandoMoverAgora;
        mandoLanzarPrevio = mandoLanzarAgora;

        // Animación visual das teclas en tempo real
        for (int i = 0; i < teclasVisuais.Count; i++)
        {
            TeclaVisual tv = teclasVisuais[i];
            if (tv.pulso > 0f) tv.pulso = Mathf.Max(0f, tv.pulso - dt * 4.5f);

            bool ok = satisfeito[(int)tv.grupo];
            Color baseCor = ok ? CorOuro : tv.corBase;
            Color c = tv.pulso > 0f
                ? Color.Lerp(baseCor, Color.white, tv.pulso * 0.72f)
                : (tv.premida ? Color.Lerp(baseCor, Color.white, 0.35f) : baseCor);

            for (int j = 0; j < tv.imaxes.Length; j++) tv.imaxes[j].color = c;
            Color bordo = ok ? CorBordoOuro : CorBordoNormal;
            for (int j = 0; j < tv.bordes.Length; j++) tv.bordes[j].effectColor = bordo;

            float escala = tv.pulso > 0f
                ? 1f + 0.16f * Mathf.Sin(tv.pulso * Mathf.PI)
                : (tv.premida ? 0.93f : 1f);
            tv.rect.localScale = new Vector3(escala, escala, 1f);
        }

        // Animación visual da lenda
        for (int i = 0; i < lendas.Length; i++)
        {
            LendaVisual lv = lendas[i];
            if (lv == null) continue;
            if (lv.pulso > 0f) lv.pulso = Mathf.Max(0f, lv.pulso - dt * 4f);
            bool ok = satisfeito[i];
            Color baseCor = ok ? CorOuro : lv.corBase;
            lv.cadro.color = lv.pulso > 0f ? Color.Lerp(baseCor, Color.white, lv.pulso * 0.7f) : baseCor;
            float esc = lv.pulso > 0f ? 1f + 0.22f * Mathf.Sin(lv.pulso * Mathf.PI) : 1f;
            lv.cadro.rectTransform.localScale = new Vector3(esc, esc, 1f);
        }
    }

    private void ActualizarTactil(float dt)
    {
        for (int i = 0; i < tarxetas.Length; i++)
        {
            TarxetaTactil tt = tarxetas[i];
            if (tt == null) continue;
            if (ControisTactilesXeringas.TocouRect(tt.rect))
            {
                tt.pulso = 1f;
                Satisfacer(tt.grupo);
            }
            if (tt.pulso > 0f) tt.pulso = Mathf.Max(0f, tt.pulso - dt * 4.5f);
            bool ok = satisfeito[i];
            Color baseCor = ok ? CorOuro : tt.corBase;
            tt.caixa.color = tt.pulso > 0f ? Color.Lerp(baseCor, Color.white, tt.pulso * 0.7f) : baseCor;
            float esc = tt.pulso > 0f ? 1f + 0.12f * Mathf.Sin(tt.pulso * Mathf.PI) : 1f;
            tt.rect.localScale = new Vector3(esc, esc, 1f);
        }
    }

    private void Satisfacer(Grupo g)
    {
        int idx = (int)g;
        if (satisfeito[idx]) return;
        satisfeito[idx] = true;

        // Destello ouro en todas as teclas dese grupo
        for (int i = 0; i < teclasVisuais.Count; i++)
        {
            if (teclasVisuais[i].grupo == g && teclasVisuais[i].pulso < 0.7f)
                teclasVisuais[i].pulso = 0.7f;
        }

        LendaVisual lv = lendas[idx];
        if (lv != null)
        {
            lv.pulso = 1f;
            if (lv.check != null) lv.check.gameObject.SetActive(true);
            lv.texto.color = CorOuroTexto;
        }

        TarxetaTactil tt = tarxetas[idx];
        if (tt != null)
        {
            tt.pulso = 1f;
            if (tt.check != null) tt.check.gameObject.SetActive(true);
            if (tt.textoAccion != null) tt.textoAccion.color = CorOuroTexto;
        }

        TocarMoeda();
    }

    private bool TodosSatisfeitos() => satisfeito[0] && satisfeito[1] && satisfeito[2];

    private void TocarMoeda()
    {
        if (AudioListener.pause || AudioListener.volume <= 0.001f) return;
        SonsXeringas.Tocar(SomXer.ArcadeMoeda);
        if (SonsXeringas.Soa(SomXer.ArcadeMoeda)) return;

        // Fallback procedural curto tipo moeda arcade (B5 -> E6) se o clip non estivese cargado
        if (fonteMoeda == null)
        {
            fonteMoeda = gameObject.AddComponent<AudioSource>();
            fonteMoeda.playOnAwake = false;
            fonteMoeda.spatialBlend = 0f;
            fonteMoeda.volume = 0.45f;
        }
        if (clipMoedaFallback == null) clipMoedaFallback = CrearClipMoeda();
        fonteMoeda.PlayOneShot(clipMoedaFallback);
    }

    private static AudioClip CrearClipMoeda()
    {
        const int sr = 44100;
        const float dur = 0.20f;
        const float tCambio = 0.055f;
        int n = Mathf.RoundToInt(sr * dur);
        float[] datos = new float[n];
        double fase = 0.0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float freq = t < tCambio ? 987.77f : 1318.51f; // B5 -> E6
            fase += 2.0 * Math.PI * freq / sr;
            float env = t < tCambio
                ? Mathf.Clamp01(t / 0.004f)
                : Mathf.Exp(-(t - tCambio) * 14f);
            float onda = (float)(0.75 * Math.Sin(fase) + 0.25 * Math.Sin(fase * 2.0));
            datos[i] = onda * env * 0.55f;
        }
        AudioClip c = AudioClip.Create("MoedaTeclado", n, 1, sr, false);
        c.SetData(datos, 0);
        return c;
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
        if (ControisTactilesXeringas.Activo) { CrearTactil(); return; }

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
        Image tb = Tecla(rk, "", x, 0f, 2f, 1f, L, 20f);   // retroceso, só a frecha
        Simbolo(tb.rectTransform, spriteFrechaEsq, 46f, 30f);
        teclaRetroceso = RexistrarTecla(Grupo.Lanzar, L, tb, Key.Backspace);

        // --- fila 1: QWERTY
        Tecla(rk, "TAB", 0f, 1f, 1.5f, 1f, N, 20f);
        x = 1.5f;
        foreach (string s in new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "\u0060", "+" })
        {
            Image im = Tecla(rk, s, x, 1f, 1f, 1f, s == "W" ? M : N);
            if (s == "W") RexistrarTecla(Grupo.Mover, M, im, Key.W);
            x += 1f;
        }

        // --- fila 2: ASDF con Ñ
        Tecla(rk, "BLOQ", 0f, 2f, 1.75f, 1f, N, 18f);
        x = 1.75f;
        foreach (string s in new[] { "A", "S", "D", "F", "G", "H", "J", "K", "L", "Ñ", "´", "Ç" })
        {
            bool mov = s == "A" || s == "S" || s == "D";
            Image im = Tecla(rk, s, x, 2f, 1f, 1f, mov ? M : N);
            if (s == "A") RexistrarTecla(Grupo.Mover, M, im, Key.A);
            else if (s == "S") RexistrarTecla(Grupo.Mover, M, im, Key.S);
            else if (s == "D") RexistrarTecla(Grupo.Mover, M, im, Key.D);
            x += 1f;
        }

        // Enter ISO en L agrupado nun contedor centrado para escalar en bloque
        teclaEnter = CrearEnterISO(rk, C);

        // --- fila 3: ZXCV
        Tecla(rk, "MAYÚS", 0f, 3f, 1.25f, 1f, N, 16f);
        Tecla(rk, "< >", 1.25f, 3f, 1f, 1f, N, 20f);
        x = 2.25f;
        foreach (string s in new[] { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "-" }) { Tecla(rk, s, x, 3f, 1f, 1f, N); x += 1f; }
        Tecla(rk, "MAYÚS", 12.25f, 3f, 2.75f, 1f, N, 18f);

        // --- fila 4: inferior coa barra espaciadora
        string[] mods = { "CTRL", "WIN", "ALT" };
        for (int i = 0; i < 3; i++) Tecla(rk, mods[i], i * 1.25f, 4f, 1.25f, 1f, N, 16f);
        Image tEsp = Tecla(rk, "", 3.75f, 4f, 6.25f, 1f, L, 22f);   // barra sen texto
        teclaEspazo = RexistrarTecla(Grupo.Lanzar, L, tEsp, Key.Space);
        string[] mods2 = { "ALT GR", "WIN", "MENÚ", "CTRL" };
        for (int i = 0; i < 4; i++) Tecla(rk, mods2[i], 10f + i * 1.25f, 4f, 1.25f, 1f, N, 15f);

        // --- bloque de frechas en T invertida, aliñado coas dúas filas inferiores
        Image fArr = Tecla(rk, "", xFrechas + 1f, 3f, 1f, 1f, M);
        Simbolo(fArr.rectTransform, spriteTriangulo, 26f, 24f, 0f);
        teclaFrechaArriba = RexistrarTecla(Grupo.Mover, M, fArr, Key.UpArrow);

        Image fEsq = Tecla(rk, "", xFrechas, 4f, 1f, 1f, M);
        Simbolo(fEsq.rectTransform, spriteTriangulo, 26f, 24f, 90f);
        teclaFrechaEsq = RexistrarTecla(Grupo.Mover, M, fEsq, Key.LeftArrow);

        Image fAba = Tecla(rk, "", xFrechas + 1f, 4f, 1f, 1f, M);
        Simbolo(fAba.rectTransform, spriteTriangulo, 26f, 24f, 180f);
        teclaFrechaAbaixo = RexistrarTecla(Grupo.Mover, M, fAba, Key.DownArrow);

        Image fDer = Tecla(rk, "", xFrechas + 2f, 4f, 1f, 1f, M);
        Simbolo(fDer.rectTransform, spriteTriangulo, 26f, 24f, -90f);
        teclaFrechaDer = RexistrarTecla(Grupo.Mover, M, fDer, Key.RightArrow);

        // --- lenda
        float ly = -rf.sizeDelta.y * 0.5f + 42f;
        lendas[(int)Grupo.Mover] = Lenda(rf, -400f, ly, Grupo.Mover, CorMover, "MOVERSE");
        lendas[(int)Grupo.Coller] = Lenda(rf, -60f, ly, Grupo.Coller, CorColler, "PILLAR AO VOO");
        lendas[(int)Grupo.Lanzar] = Lenda(rf, 360f, ly, Grupo.Lanzar, CorLanzar, "LANZAR");
    }

    private TeclaVisual RexistrarTecla(Grupo grupo, Color corBase, Image im, params Key[] teclas)
    {
        Outline o = im.GetComponent<Outline>();
        TeclaVisual tv = new TeclaVisual
        {
            grupo = grupo,
            teclas = teclas,
            corBase = corBase,
            rect = im.rectTransform,
            imaxes = new[] { im },
            bordes = o != null ? new[] { o } : Array.Empty<Outline>()
        };
        teclasVisuais.Add(tv);
        return tv;
    }

    private TeclaVisual CrearEnterISO(RectTransform rk, Color cor)
    {
        float x0 = 13.5f * Paso;
        float y0 = Paso;
        float wTotal = 1.5f * Paso - G;
        float hTotal = 2f * Paso - G;

        GameObject go = new GameObject("Enter_Grupo", typeof(RectTransform));
        go.transform.SetParent(rk, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(wTotal, hTotal);
        rt.anchoredPosition = new Vector2(x0 + wTotal * 0.5f, -(y0 + hTotal * 0.5f));

        // Parte superior (1,5 u x 1 u)
        Image sup = Panel("Enter_sup", rt, cor);
        RectTransform rSup = sup.rectTransform;
        rSup.anchorMin = rSup.anchorMax = new Vector2(0f, 1f);
        rSup.pivot = new Vector2(0f, 1f);
        rSup.sizeDelta = new Vector2(wTotal, U);
        rSup.anchoredPosition = Vector2.zero;
        Outline oSup = sup.gameObject.AddComponent<Outline>();
        oSup.effectColor = CorBordoNormal; oSup.effectDistance = new Vector2(2f, -2f);

        // Parte inferior (1,25 u x 1 u, desprazada 0,25 u á dereita)
        Image inf = Panel("Enter_inf", rt, cor);
        RectTransform rInf = inf.rectTransform;
        rInf.anchorMin = rInf.anchorMax = new Vector2(0f, 1f);
        rInf.pivot = new Vector2(0f, 1f);
        rInf.sizeDelta = new Vector2(1.25f * Paso - G, U);
        rInf.anchoredPosition = new Vector2(0.25f * Paso, -Paso);
        Outline oInf = inf.gameObject.AddComponent<Outline>();
        oInf.effectColor = CorBordoNormal; oInf.effectDistance = new Vector2(2f, -2f);

        // Unión sen bordo que tapa a separación entre as dúas partes
        Image uni = Panel("Enter_union", rt, cor);
        RectTransform rUni = uni.rectTransform;
        rUni.anchorMin = rUni.anchorMax = new Vector2(0f, 1f);
        rUni.pivot = new Vector2(0f, 1f);
        rUni.sizeDelta = new Vector2(1.25f * Paso - G, G + 2f);
        rUni.anchoredPosition = new Vector2(0.25f * Paso, -(U - 1f));

        // Frecha en ángulo centrada no conxunto do Enter en L
        GameObject gs = new GameObject("Enter_simbolo", typeof(RectTransform));
        gs.transform.SetParent(rt, false);
        Image ims = gs.AddComponent<Image>();
        ims.sprite = spriteEnter; ims.color = CorTextoActiva; ims.raycastTarget = false;
        RectTransform rts = ims.rectTransform;
        rts.anchorMin = rts.anchorMax = new Vector2(0f, 1f);
        rts.pivot = new Vector2(0.5f, 0.5f);
        rts.sizeDelta = new Vector2(44f, 40f);
        float cx = 0.25f * Paso + (1.25f * Paso - G) * 0.5f;
        float cy = -0.5f * Paso - U * 0.5f;
        rts.anchoredPosition = new Vector2(cx, cy);

        TeclaVisual tv = new TeclaVisual
        {
            grupo = Grupo.Coller,
            teclas = new[] { Key.Enter, Key.NumpadEnter },
            corBase = cor,
            rect = rt,
            imaxes = new[] { sup, inf, uni },
            bordes = new[] { oSup, oInf }
        };
        teclasVisuais.Add(tv);
        return tv;
    }

    // Tarxeta de controis táctiles en Android/móbil (mesmas 3 cores que o teclado de PC)
    private void CrearTactil()
    {
        Image fondo = Panel("FondoTactil", canvas.transform, new Color(0f, 0f, 0f, 0.72f));
        RectTransform rf = fondo.rectTransform;
        rf.anchorMin = rf.anchorMax = new Vector2(0.5f, 0.5f);
        rf.sizeDelta = new Vector2(1320f, 440f);
        rf.anchoredPosition = new Vector2(0f, -10f);

        tarxetas[(int)Grupo.Mover] = TarxetaControlTactil(rf, -420f, Grupo.Mover, CorMover, "MOVER", "ARRASTRAR ESQUERDA", "MOVERSE", true);
        tarxetas[(int)Grupo.Coller] = TarxetaControlTactil(rf, 0f, Grupo.Coller, CorColler, "PILLAR", "TOCAR BOTÓN", "PILLAR AO VOO", false);
        tarxetas[(int)Grupo.Lanzar] = TarxetaControlTactil(rf, 420f, Grupo.Lanzar, CorLanzar, "LANZAR", "MANTER E SOLTAR", "LANZAR", false);
    }

    private TarxetaTactil TarxetaControlTactil(RectTransform pai, float x, Grupo grupo, Color cor, string txtIcona, string subtitulo, string accion, bool frechas)
    {
        Image caixa = Panel("Ctrl_" + accion, pai, cor);
        RectTransform rc = caixa.rectTransform;
        rc.anchorMin = rc.anchorMax = new Vector2(0.5f, 0.5f);
        rc.sizeDelta = frechas ? new Vector2(310f, 136f) : new Vector2(220f, 150f);
        rc.anchoredPosition = new Vector2(x, 68f);
        Outline o = caixa.gameObject.AddComponent<Outline>();
        o.effectColor = CorBordoNormal;
        o.effectDistance = new Vector2(3f, -3f);

        GameObject gt = new GameObject("TxtIcona", typeof(RectTransform));
        gt.transform.SetParent(rc, false);
        TextMeshProUGUI ti = gt.AddComponent<TextMeshProUGUI>();
        if (fonte != null) ti.font = fonte;
        ti.text = txtIcona;
        ti.fontSize = 36f;
        ti.fontStyle = FontStyles.Bold;
        ti.color = CorTextoActiva;
        ti.alignment = TextAlignmentOptions.Center;
        ti.raycastTarget = false;
        ti.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform tir = ti.rectTransform;
        tir.anchorMin = Vector2.zero; tir.anchorMax = Vector2.one; tir.offsetMin = tir.offsetMax = Vector2.zero;

        if (frechas && spriteTriangulo != null)
        {
            Simbolo(rc, spriteTriangulo, 28f, 26f, 90f);
            rc.GetChild(rc.childCount - 1).GetComponent<RectTransform>().anchoredPosition = new Vector2(-115f, 0f);
            Simbolo(rc, spriteTriangulo, 28f, 26f, -90f);
            rc.GetChild(rc.childCount - 1).GetComponent<RectTransform>().anchoredPosition = new Vector2(115f, 0f);
        }

        // Check na esquina superior dereita da tarxeta ao completala
        Image chk = Simbolo(rc, spriteCheck, 34f, 34f, 0f);
        chk.rectTransform.anchorMin = chk.rectTransform.anchorMax = new Vector2(1f, 1f);
        chk.rectTransform.anchoredPosition = new Vector2(-24f, -24f);
        chk.gameObject.SetActive(false);

        GameObject gs = new GameObject("Sub_" + accion, typeof(RectTransform));
        gs.transform.SetParent(pai, false);
        TextMeshProUGUI ts = gs.AddComponent<TextMeshProUGUI>();
        if (fonte != null) ts.font = fonte;
        ts.text = subtitulo;
        ts.fontSize = 26f;
        ts.color = new Color(0.85f, 0.86f, 0.90f);
        ts.alignment = TextAlignmentOptions.Center;
        ts.raycastTarget = false;
        ts.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform tsr = ts.rectTransform;
        tsr.anchorMin = tsr.anchorMax = new Vector2(0.5f, 0.5f);
        tsr.sizeDelta = new Vector2(360f, 44f);
        tsr.anchoredPosition = new Vector2(x, -56f);

        GameObject ga = new GameObject("Acc_" + accion, typeof(RectTransform));
        ga.transform.SetParent(pai, false);
        TextMeshProUGUI ta = ga.AddComponent<TextMeshProUGUI>();
        if (fonte != null) ta.font = fonte;
        ta.text = accion;
        ta.fontSize = 36f;
        ta.fontStyle = FontStyles.Bold;
        ta.color = Color.white;
        ta.alignment = TextAlignmentOptions.Center;
        ta.raycastTarget = false;
        ta.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform tar = ta.rectTransform;
        tar.anchorMin = tar.anchorMax = new Vector2(0.5f, 0.5f);
        tar.sizeDelta = new Vector2(360f, 52f);
        tar.anchoredPosition = new Vector2(x, -118f);

        return new TarxetaTactil
        {
            grupo = grupo,
            corBase = cor,
            rect = rc,
            caixa = caixa,
            check = chk,
            textoAccion = ta
        };
    }

    // ---------------- símbolos debuxados con UI (a fonte non ten eses glifos)
    private Sprite spriteTriangulo, spriteFrechaEsq, spriteEnter, spriteCheck;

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
        spriteCheck = SpriteDe(64, 64, (x, y) =>
        {
            float fx = x / 63f, fy = y / 63f;   // 0 abaixo, 1 arriba
            return DistSegmento(fx, fy, 0.16f, 0.48f, 0.40f, 0.22f) <= 0.085f
                || DistSegmento(fx, fy, 0.40f, 0.22f, 0.86f, 0.78f) <= 0.085f;
        });
    }

    private static float DistSegmento(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
        float cx = ax + t * dx, cy = ay + t * dy;
        return Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
    }

    private static Sprite SpriteDe(int w, int h, Func<int, int, bool> dentro)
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

    private Image Simbolo(RectTransform tecla, Sprite sp, float w, float h, float xiro = 0f)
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
        return im;
    }

    private Image Panel(string nome, Transform pai, Color cor)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        Image im = go.AddComponent<Image>();
        im.color = cor; im.raycastTarget = false;
        return im;
    }

    // Tecla en coordenadas de unidades: (x, y) esquina superior esquerda, (w, h) tamaño en u.
    // Pivote centrado para que a animación de escala ao pulsar creza desde o centro.
    private Image Tecla(RectTransform pai, string txt, float xu, float yu, float wu, float hu, Color cor, float tam = 24f)
    {
        bool activa = cor != CorNeutra;
        Image im = Panel("Tecla_" + (txt.Length > 0 ? txt : "Icona"), pai, cor);
        RectTransform rt = im.rectTransform;
        float w = wu * Paso - G;
        float h = hu * Paso - G;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(xu * Paso + w * 0.5f, -(yu * Paso + h * 0.5f));
        Outline o = im.gameObject.AddComponent<Outline>();
        o.effectColor = activa ? CorBordoNormal : new Color(0f, 0f, 0f, 0.55f); o.effectDistance = new Vector2(2f, -2f);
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

    private LendaVisual Lenda(RectTransform pai, float x, float y, Grupo grupo, Color cor, string txt)
    {
        Image im = Panel("Cor_" + txt, pai, cor);
        RectTransform rt = im.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(40f, 40f);
        rt.anchoredPosition = new Vector2(x - 120f, y);
        Image chk = Simbolo(rt, spriteCheck, 28f, 28f, 0f);
        chk.gameObject.SetActive(false);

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

        return new LendaVisual
        {
            grupo = grupo,
            corBase = cor,
            cadro = im,
            check = chk,
            texto = t
        };
    }
}
