using TMPro;
using UnityEngine;

// Música da escena das xeringuillas (A_la_Espera). Soa desde que se ve a escena; durante a intro
// (duracionIntro, medida no audio: ~12,1 s) a escena vese pero a partida non empeza.
// Despois segue e, ao chegar ao final, volve ao punto de bucle (fin da intro) para non repetir a intro.
// Ao gañar ou perder baixa cun fade. Vive entre escenas (DontDestroyOnLoad) para que no arcade
// poida empezar xa coas cartelas da intro.
public class MusicaXeringas : MonoBehaviour
{
    public static MusicaXeringas Instance { get; private set; }

    [Tooltip("Clip (se é null cárgase Resources/Audio/A_la_Espera)")]
    public AudioClip clip;
    [Tooltip("Segundo do audio no que remata a intro e pode empezar a partida")]
    [Min(0f)] public float duracionIntro = 12.1f;
    [Tooltip("Volume de fondo (baixo para non tapar os efectos)")]
    [Range(0f, 1f)] public float volume = 0.05f;
    [Tooltip("Ao rematar a canción, volver ao fin da intro (se non, ao principio)")]
    public bool bucleDesdeFinIntro = true;
    [Tooltip("Segundos do fade ao gañar ou perder")]
    [Min(0f)] public float duracionFade = 1.5f;
    [Tooltip("Texto sutil durante a intro")]
    public string textoIntro = "PREPÁRATE…";
    [Tooltip("Mixer (se é null cárgase Resources/Audio/XeringasMixer)")]
    public UnityEngine.Audio.AudioMixer mixer;
    [Tooltip("Grupo do mixer ao que vai a música")]
    public string grupoMusica = "Musica";

    public AudioSource Fonte => src;
    public float Tempo => src != null ? src.time : 0f;
    public bool IntroRematada => src == null || clip == null || rematouIntro;
    // Segundos desde que empezou a música
    public float TempoMusica => inicio < 0f ? 0f : Time.realtimeSinceStartup - inicio;

    private AudioSource src;
    private float inicio = -1f;
    private bool rematouIntro;
    private bool fade;
    private float tFade;
    private float ultimoTempo;
    private TextMeshProUGUI texto;
    private GameObject canvasTexto;
    private TeclasInicioXeringas teclas;

    public static MusicaXeringas Obter()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("MusicaXeringas");
        return go.AddComponent<MusicaXeringas>();
    }

    // Empeza a música se aínda non soa (arcade: ao entrar nas cartelas)
    public static MusicaXeringas Arrancar()
    {
        MusicaXeringas m = Obter();
        m.Play();
        return m;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (clip == null) clip = Resources.Load<AudioClip>("Audio/A_la_Espera");
        src = gameObject.AddComponent<AudioSource>();
        src.clip = clip;
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.volume = volume;
        if (mixer == null) mixer = Resources.Load<UnityEngine.Audio.AudioMixer>("Audio/XeringasMixer");
        if (mixer != null)
        {
            var gs = mixer.FindMatchingGroups(grupoMusica);
            if (gs != null && gs.Length > 0) src.outputAudioMixerGroup = gs[0];
        }
        if (clip == null) Debug.LogWarning("[Musica] non se atopou Resources/Audio/A_la_Espera");
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void Play()
    {
        if (src == null || clip == null || src.isPlaying) return;
        src.volume = volume;
        fade = false;
        src.Play();
        inicio = Time.realtimeSinceStartup;
        rematouIntro = duracionIntro <= 0f;
    }

    private void Update()
    {
        if (src == null || clip == null) return;
        // A intro péchase cando o xogador completa o teclado interactivo (TeclasInicioXeringas)

        // bucle manual desde o fin da intro
        if (src.isPlaying)
        {
            float t = src.time;
            if (t + 0.5f < ultimoTempo) { } // saltos
            ultimoTempo = t;
        }
        else if (inicio >= 0f && !fade)
        {
            src.time = bucleDesdeFinIntro ? Mathf.Min(duracionIntro, clip.length - 0.1f) : 0f;
            src.Play();
        }
        if (bucleDesdeFinIntro && src.isPlaying && src.time >= clip.length - 0.05f)
        {
            src.time = Mathf.Min(duracionIntro, clip.length - 0.1f);
        }

        if (fade)
        {
            tFade += Time.unscaledDeltaTime;
            src.volume = duracionFade > 0f ? volume * Mathf.Clamp01(1f - tFade / duracionFade) : 0f;
            if (tFade >= duracionFade) { src.Stop(); fade = false; inicio = -1f; }
        }
        else if (src.isPlaying) src.volume = volume;

        if (canvasTexto != null && canvasTexto.activeSelf && texto != null)
            texto.alpha = 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f);
    }

    public void FadeFin()
    {
        if (src == null || !src.isPlaying) return;
        fade = true;
        tFade = 0f;
    }

    // Para ao saír da escena (sen fade)
    public void Parar()
    {
        if (src != null) src.Stop();
        inicio = -1f;
        fade = false;
        AmosarTexto(false);
    }

    public void AmosarTexto(bool v)
    {
        if (!v) { if (canvasTexto != null) canvasTexto.SetActive(false); if (teclas != null) teclas.Amosar(false); return; }
        if (Application.platform == RuntimePlatform.Android || Application.isMobilePlatform)
        {
            CompletarIntro();
            return;
        }
        if (string.IsNullOrEmpty(textoIntro)) return;
        if (canvasTexto == null)
        {
            canvasTexto = new GameObject("CanvasIntroMusica");
            canvasTexto.transform.SetParent(transform, false);
            Canvas c = canvasTexto.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 50;
            UnityEngine.UI.CanvasScaler cs = canvasTexto.AddComponent<UnityEngine.UI.CanvasScaler>();
            cs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            GameObject tg = new GameObject("Texto");
            tg.transform.SetParent(canvasTexto.transform, false);
            texto = tg.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset fonte = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fonte != null) texto.font = fonte;
            texto.fontSize = 40;
            texto.alignment = TextAlignmentOptions.Center;
            texto.color = new Color(1f, 1f, 1f, 0.7f);
            texto.raycastTarget = false;
            texto.characterSpacing = 6f;
            RectTransform rt = texto.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 70f);
            rt.sizeDelta = new Vector2(800f, 60f);
        }
        texto.text = textoIntro;
        canvasTexto.SetActive(true);
        // v20: gráfico do teclado (moverse / pillar ao voo / lanzar) mentres dura a intro
        rematouIntro = false;
        if (teclas == null) teclas = gameObject.AddComponent<TeclasInicioXeringas>();
        teclas.AoCompletar = CompletarIntro;
        teclas.Amosar(true);
    }

    private void CompletarIntro()
    {
        rematouIntro = true;
        AmosarTexto(false);
    }
}
