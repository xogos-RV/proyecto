using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// BOTÓN DE MUTE (altavoz) do arcade «Non me xiringues».
// Instálase só (RuntimeInitializeOnLoadMethod), sen tocar escenas nin prefabs.
// Aparece só no arcade: escena ArcadeXeringas (título, récords, intro, final, iniciais, game over)
// e na escena Xeringas cando é unha partida ou demo do arcade (PartidaArcade / DemoArcade).
// Non aparece no modo historia (Xeringas desde Main) nin en Main / Playa / Patinete / Negociacion.
// Posición: arriba á dereita, dentro de Screen.safeArea, DEBAIXO do botón II de pausa (móbil, en partida)
// e dos botóns SAÍR / SALTAR (móbil, título / intro): eses ocupan de -24 a -120 px desde arriba.
// Alí non hai nada do HUD (as chutas están arriba á dereita, a ~-42 px).
// Mute real con AudioListener.volume = 0 (tamén cala a música, que usa ignoreListenerPause para a pausa).
// O estado gárdase en PlayerPrefs "Xeringas_Mute" e aplícase ao entrar no arcade; ao saír restáurase o volume.
// Entrada: clic esquerdo (PC) ou toque (móbil), sen EventSystem. Os toques sobre o botón ignóranse en
// ControisTactilesXeringas.TocouPantalla / TocouForaDe e o clic en RepeticionXeringas (saír da demo),
// para que pulsar o altavoz non empece, avance nin saia de nada.
// Sen atallo de teclado: M escribiría "M" nas iniciais e calquera tecla sae da demo.
[DefaultExecutionOrder(-3100)]
public class BotonMuteXeringas : MonoBehaviour
{
    public const string ClavePrefs = "Xeringas_Mute";
    private const string EscenaArcade = "ArcadeXeringas";
    private const string EscenaXogo = "Xeringas";

    public static BotonMuteXeringas Instance { get; private set; }
    public static bool Muteado { get; private set; }

    // RectTransform do botón se está visible (para que outros scripts ignoren toques sobre el)
    public static RectTransform RectBoton =>
        Instance != null && Instance.visible && Instance.rtBoton != null && Instance.rtBoton.gameObject.activeInHierarchy
            ? Instance.rtBoton : null;

    public static bool PuntoSobreBoton(Vector2 pantalla)
    {
        RectTransform rt = RectBoton;
        return rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, pantalla, null);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Inicializar()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("BotonMuteXeringas");
        DontDestroyOnLoad(go);
        go.AddComponent<BotonMuteXeringas>();
    }

    private GameObject canvasGo;
    private RectTransform safeAreaRt, rtBoton;
    private Image imgFondo, imgIcona;
    private Sprite sprFondo, sprConSon, sprMute;
    private bool visible;
    private bool aplicouVolume;
    private float volumeAntes = 1f;
    private Rect ultimoSafeArea;
    private int ultimoW, ultimoH;
    private float feedbackAta;

    private static readonly Color CorFondo = new Color(0.08f, 0.08f, 0.10f, 0.68f);
    private static readonly Color CorFondoPreme = new Color(0.22f, 0.22f, 0.26f, 0.85f);
    private static readonly Color CorIcona = new Color(0.96f, 0.95f, 0.92f, 0.95f);
    private static readonly Color CorIconaMute = new Color(0.95f, 0.35f, 0.30f, 0.95f);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Muteado = PlayerPrefs.GetInt(ClavePrefs, 0) == 1;
        SceneManager.sceneLoaded += AoCargarEscena;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= AoCargarEscena;
            RestaurarVolume();
            Instance = null;
        }
    }

    private void Start() { ActualizarVisibilidade(); }

    private void AoCargarEscena(Scene s, LoadSceneMode modo) { ActualizarVisibilidade(); }

    private static bool EnArcade()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            if (s.name == EscenaArcade) return true;
            if (s.name == EscenaXogo && (ArcadeXeringas.PartidaArcade || ArcadeXeringas.DemoArcade)) return true;
        }
        return false;
    }

    private void ActualizarVisibilidade()
    {
        visible = EnArcade();
        if (visible)
        {
            if (canvasGo == null) CrearUI();
            if (!canvasGo.activeSelf) canvasGo.SetActive(true);
            AplicarVolume();
            Pintar();
        }
        else
        {
            if (canvasGo != null && canvasGo.activeSelf) canvasGo.SetActive(false);
            RestaurarVolume();
        }
    }

    // ---------------- audio
    private void AplicarVolume()
    {
        if (Muteado)
        {
            if (!aplicouVolume)
            {
                volumeAntes = AudioListener.volume > 0f ? AudioListener.volume : 1f;
                aplicouVolume = true;
            }
            if (AudioListener.volume != 0f) AudioListener.volume = 0f;
        }
        else if (aplicouVolume)
        {
            AudioListener.volume = volumeAntes;
            aplicouVolume = false;
        }
    }

    private void RestaurarVolume()
    {
        if (!aplicouVolume) return;
        AudioListener.volume = volumeAntes;
        aplicouVolume = false;
    }

    public void Alternar()
    {
        Muteado = !Muteado;
        PlayerPrefs.SetInt(ClavePrefs, Muteado ? 1 : 0);
        PlayerPrefs.Save();
        if (visible) AplicarVolume();
        Pintar();
        feedbackAta = Time.unscaledTime + 0.12f;
    }

    // ---------------- entrada e estado
    private void Update()
    {
        // por se a escena cambiou sen evento (ou o estado arcade cambiou dentro da mesma escena)
        bool debe = EnArcade();
        if (debe != visible) ActualizarVisibilidade();
        if (!visible) return;

        if (Muteado) AplicarVolume(); // manter o silencio se algo máis tocase o volume

        if (safeAreaRt != null && (ultimoSafeArea != Screen.safeArea || ultimoW != Screen.width || ultimoH != Screen.height))
        {
            ultimoSafeArea = Screen.safeArea; ultimoW = Screen.width; ultimoH = Screen.height;
            ControisTactilesXeringas.AplicarSafeArea(safeAreaRt);
        }

        bool premeu = false;
        Mouse m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame && PuntoSobreBoton(m.position.ReadValue())) premeu = true;
        if (!premeu)
        {
            Touchscreen ts = Touchscreen.current;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    if (touches[i].phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Began) continue;
                    if (PuntoSobreBoton(touches[i].position.ReadValue())) { premeu = true; break; }
                }
            }
        }
        if (premeu) Alternar();

        if (imgFondo != null)
        {
            bool fb = Time.unscaledTime < feedbackAta;
            imgFondo.color = fb ? CorFondoPreme : CorFondo;
            rtBoton.localScale = fb ? Vector3.one * 0.92f : Vector3.one;
        }
    }

    private void Pintar()
    {
        if (imgIcona == null) return;
        imgIcona.sprite = Muteado ? sprMute : sprConSon;
        imgIcona.color = Muteado ? CorIconaMute : CorIcona;
    }

    // ---------------- UI
    private void CrearUI()
    {
        canvasGo = new GameObject("CanvasBotonMute");
        canvasGo.transform.SetParent(transform, false);
        Canvas c = canvasGo.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 32100; // por riba da pausa (32000), para poder mutear tamén en pausa
        CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        GameObject saGo = new GameObject("SafeArea", typeof(RectTransform));
        saGo.transform.SetParent(canvasGo.transform, false);
        safeAreaRt = saGo.GetComponent<RectTransform>();
        ControisTactilesXeringas.AplicarSafeArea(safeAreaRt);
        ultimoSafeArea = Screen.safeArea; ultimoW = Screen.width; ultimoH = Screen.height;

        sprFondo = CrearSpriteFondo(128);
        sprConSon = CrearSpriteAltavoz(128, false);
        sprMute = CrearSpriteAltavoz(128, true);

        GameObject b = new GameObject("BtnMute", typeof(RectTransform));
        b.transform.SetParent(safeAreaRt, false);
        imgFondo = b.AddComponent<Image>();
        imgFondo.sprite = sprFondo;
        imgFondo.type = Image.Type.Sliced;
        imgFondo.color = CorFondo;
        imgFondo.raycastTarget = false;
        rtBoton = imgFondo.rectTransform;
        rtBoton.anchorMin = rtBoton.anchorMax = new Vector2(1f, 1f);
        rtBoton.pivot = new Vector2(1f, 1f);
        rtBoton.sizeDelta = new Vector2(92f, 92f);
        rtBoton.anchoredPosition = new Vector2(-28f, -140f);

        GameObject ic = new GameObject("Icona", typeof(RectTransform));
        ic.transform.SetParent(rtBoton, false);
        imgIcona = ic.AddComponent<Image>();
        imgIcona.raycastTarget = false;
        RectTransform ri = imgIcona.rectTransform;
        ri.anchorMin = Vector2.zero; ri.anchorMax = Vector2.one;
        ri.offsetMin = new Vector2(12f, 12f); ri.offsetMax = new Vector2(-12f, -12f);
    }

    // ---------------- debuxo procedural (SDF + antialiasing)
    private static float Cobertura(float distancia, float suavizado)
    {
        return Mathf.Clamp01(0.5f - distancia / suavizado);
    }

    // Caixa redondeada centrada; devolve distancia con signo
    private static float SdCaixaRedondeada(Vector2 p, Vector2 centro, Vector2 metade, float radio)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - centro.x), Mathf.Abs(p.y - centro.y)) - metade + new Vector2(radio, radio);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radio;
    }

    private static float SdSegmento(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude;
    }

    // Polígono convexo (sentido antihorario): distancia con signo
    private static float SdPoligono(Vector2 p, Vector2[] v)
    {
        float d = float.MaxValue;
        bool dentro = true;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
            d = Mathf.Min(d, b.sqrMagnitude);
            bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) dentro = !dentro;
        }
        return Mathf.Sqrt(d) * (dentro ? 1f : -1f); // o test de dentro sae ao revés co percorrido antihorario
    }

    private static Sprite CrearSpriteFondo(int n)
    {
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[n * n];
        float bordo = n * 0.035f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = SdCaixaRedondeada(p, new Vector2(n * 0.5f, n * 0.5f), new Vector2(n * 0.5f - 1.5f, n * 0.5f - 1.5f), n * 0.22f);
                float dentro = Cobertura(d, 1.5f);
                float interior = Cobertura(d + bordo, 1.5f);
                // bordo claro sutil + recheo
                float a = dentro * (0.55f + 0.45f * (1f - interior)) ;
                float luz = 1f - interior; // 1 no bordo
                Color col = Color.Lerp(new Color(0.1f, 0.1f, 0.12f), new Color(1f, 1f, 1f), 0.55f * luz);
                col.a = Mathf.Clamp01(a + dentro * 0.0f);
                px[y * n + x] = col;
            }
        tex.SetPixels(px);
        tex.Apply();
        // bordos de 9-slice para que as esquinas non se deformen
        float b9 = n * 0.3f;
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b9, b9, b9, b9));
    }

    private static Sprite CrearSpriteAltavoz(int n, bool mute)
    {
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[n * n];
        float s = n;
        // altofalante: caixa + cono (mirando á dereita)
        Vector2[] cono = {
            new Vector2(0.30f * s, 0.36f * s), new Vector2(0.52f * s, 0.15f * s),
            new Vector2(0.52f * s, 0.85f * s), new Vector2(0.30f * s, 0.64f * s)
        };
        Vector2 centroOndas = new Vector2(0.50f * s, 0.50f * s);
        float grosoOnda = 0.045f * s;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dCaixa = SdCaixaRedondeada(p, new Vector2(0.22f * s, 0.50f * s), new Vector2(0.11f * s, 0.14f * s), 0.025f * s);
                float d = Mathf.Min(dCaixa, SdPoligono(p, cono));
                float a = Cobertura(d, 1.5f);

                if (!mute)
                {
                    Vector2 v = p - centroOndas;
                    float r = v.magnitude;
                    float ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                    if (Mathf.Abs(ang) < 55f)
                    {
                        float d1 = Mathf.Abs(r - 0.15f * s) - grosoOnda * 0.5f;
                        float d2 = Mathf.Abs(r - 0.27f * s) - grosoOnda * 0.5f;
                        a = Mathf.Max(a, Cobertura(Mathf.Min(d1, d2), 1.5f));
                    }
                }
                else
                {
                    // X á dereita do altofalante
                    float g = 0.04f * s;
                    float dx1 = SdSegmento(p, new Vector2(0.64f * s, 0.36f * s), new Vector2(0.88f * s, 0.64f * s)) - g;
                    float dx2 = SdSegmento(p, new Vector2(0.64f * s, 0.64f * s), new Vector2(0.88f * s, 0.36f * s)) - g;
                    a = Mathf.Max(a, Cobertura(Mathf.Min(dx1, dx2), 1.5f));
                }
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
