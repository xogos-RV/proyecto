using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Xestor de efectos de son de Xiringas (e do arcade). Vive entre escenas (DontDestroyOnLoad) e créase
// só: ao cargar unha escena con XogoXeringas arranca o ambiente; en calquera escena créase ao primeiro son.
// Usa a táboa Resources/Audio/SonsXeringas (SonsXeringasConfig) e, se existe, o grupo "SFX" do mixer
// Resources/Audio/XeringasMixer (a música vai ao grupo "Musica": os efectos soan por riba).
// Non usa UnityEngine.Random (así non altera a secuencia determinista das repeticións).
// Uso: SonsXeringas.Tocar(SomXer.Agarrar); Tocar(SomXer.Disparo, posicion); Drogado(nivel01, xogando); Fin(...)
public class SonsXeringas : MonoBehaviour
{
    public static SonsXeringas Instance { get; private set; }

    [Tooltip("Táboa de sons (se é null cárgase Resources/Audio/SonsXeringas)")]
    public SonsXeringasConfig config;
    [Tooltip("Mixer (se é null cárgase Resources/Audio/XeringasMixer)")]
    public AudioMixer mixer;
    [Tooltip("Fontes simultáneas para efectos curtos")]
    [Min(2)] public int voces = 12;
    [Tooltip("Subida/baixada do volume dos bucles (por segundo)")]
    [Min(0.1f)] public float velocidadeBucles = 3f;
    [Tooltip("Volume do ambiente mentres soa un final")]
    [Range(0f, 1f)] public float ambienteNoFin = 0.3f;

    private class EstadoBucle
    {
        public AudioSource fonte;
        public float obxectivo, actual, base_;
    }

    private AudioSource[] pool;
    private int seguinte;
    private readonly Dictionary<SomXer, SonsXeringasConfig.Entrada> taboa = new Dictionary<SomXer, SonsXeringasConfig.Entrada>();
    private readonly Dictionary<SomXer, EstadoBucle> bucles = new Dictionary<SomXer, EstadoBucle>();
    private readonly Dictionary<SomXer, int> ultimo = new Dictionary<SomXer, int>();
    private readonly System.Random rng = new System.Random();
    private AudioMixerGroup grupo;
    private AudioSource carga;
    private bool cargaFade;
    private float volumeMestre = 1f;
    private static bool avisou;

    // --- Arranque ---
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= AoCargarEscena;
        SceneManager.sceneLoaded += AoCargarEscena;
        AoCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void AoCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single) return;
        if (UnityEngine.Object.FindFirstObjectByType<XogoXeringas>() != null)
        {
            SonsXeringas s = Obter();
            s.PararBucles(false);
            s.Bucle(SomXer.Ambiente, 1f);
        }
        else if (Instance != null) Instance.PararBucles(true);
    }

    public static SonsXeringas Obter()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("SonsXeringas");
        return go.AddComponent<SonsXeringas>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (config == null) config = Resources.Load<SonsXeringasConfig>("Audio/SonsXeringas");
        if (mixer == null) mixer = Resources.Load<AudioMixer>("Audio/XeringasMixer");
        if (config == null)
        {
            if (!avisou) { avisou = true; Debug.LogWarning("[Sons] non se atopou Resources/Audio/SonsXeringas (Tools/Xeringas/Construir sons)"); }
        }
        else
        {
            volumeMestre = config.volumeMestre;
            foreach (SonsXeringasConfig.Entrada e in config.entradas) if (e != null) taboa[e.son] = e;
            if (mixer != null && !string.IsNullOrEmpty(config.grupoSfx))
            {
                AudioMixerGroup[] gs = mixer.FindMatchingGroups(config.grupoSfx);
                if (gs != null && gs.Length > 0) grupo = gs[0];
            }
        }
        RexistrarFxExtra();
        pool = new AudioSource[Mathf.Max(2, voces)];
        for (int i = 0; i < pool.Length; i++) pool[i] = NovaFonte("Voz" + i);
        carga = NovaFonte("Carga");
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void RexistrarFxExtra()
    {
        RexistrarSeFalta(SomXer.BotellaChan, 0.90f, 0.06f, true, "Audio/FX/botella_chan");
        RexistrarSeFalta(SomXer.BotellaCamello, 0.95f, 0.06f, true, "Audio/FX/botella_camello");
        RexistrarSeFalta(SomXer.HachaChan, 0.95f, 0.06f, true, "Audio/FX/hacha_chan");
        RexistrarSeFalta(SomXer.HachaCamello, 1.00f, 0.06f, true, "Audio/FX/hacha_camello");
        RexistrarSeFalta(SomXer.GemidoCamello, 0.90f, 0.07f, true, "Audio/FX/gemido_camello_1", "Audio/FX/gemido_camello_2");
        RexistrarSeFalta(SomXer.GemidoXogador, 0.85f, 0.07f, false, "Audio/FX/gemido_xogador_1", "Audio/FX/gemido_xogador_2");
    }

    private void RexistrarSeFalta(SomXer son, float vol, float pitch, bool espacial, params string[] rutas)
    {
        SonsXeringasConfig.Entrada existente;
        if (taboa.TryGetValue(son, out existente) && existente != null && existente.clips != null && existente.clips.Length > 0) return;
        List<AudioClip> lista = new List<AudioClip>();
        for (int i = 0; i < rutas.Length; i++)
        {
            AudioClip c = Resources.Load<AudioClip>(rutas[i]);
            if (c != null) lista.Add(c);
        }
        if (lista.Count == 0) return;
        taboa[son] = new SonsXeringasConfig.Entrada
        {
            nome = son.ToString(),
            son = son,
            clips = lista.ToArray(),
            volume = vol,
            pitchAleatorio = pitch,
            espacial = espacial
        };
    }

    private AudioSource NovaFonte(string nome)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(transform, false);
        AudioSource a = go.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0f;
        a.rolloffMode = AudioRolloffMode.Linear;
        a.minDistance = 4f;
        a.maxDistance = 30f;
        if (grupo != null) a.outputAudioMixerGroup = grupo;
        return a;
    }

    // --- Efectos curtos ---
    public static void Tocar(SomXer son, float escala = 1f) { Obter().Reproducir(son, escala, false, Vector3.zero); }
    public static void Tocar(SomXer son, Vector3 posicion, float escala = 1f) { Obter().Reproducir(son, escala, true, posicion); }
    public static void TocarRetraso(SomXer son, float segundos, float escala = 1f) { Obter().StartCoroutine(Obter().Retraso(son, segundos, escala)); }

    private IEnumerator Retraso(SomXer son, float segundos, float escala)
    {
        yield return new WaitForSecondsRealtime(segundos);
        Reproducir(son, escala, false, Vector3.zero);
    }

    private SonsXeringasConfig.Entrada Buscar(SomXer son)
    {
        SonsXeringasConfig.Entrada e;
        return taboa.TryGetValue(son, out e) && e != null && e.clips != null && e.clips.Length > 0 ? e : null;
    }

    private AudioClip Escoller(SomXer son, SonsXeringasConfig.Entrada e)
    {
        int n = e.clips.Length;
        int i = 0;
        if (n > 1)
        {
            int ult;
            ultimo.TryGetValue(son, out ult);
            i = rng.Next(n - 1);
            if (i >= ult) i++;
        }
        ultimo[son] = i;
        return e.clips[i];
    }

    private float PitchAleatorio(SonsXeringasConfig.Entrada e)
    {
        return 1f + ((float)rng.NextDouble() * 2f - 1f) * e.pitchAleatorio;
    }

    private void Reproducir(SomXer son, float escala, bool conPos, Vector3 pos)
    {
        SonsXeringasConfig.Entrada e = Buscar(son);
        if (e == null) return;
        AudioClip clip = Escoller(son, e);
        if (clip == null) return;
        AudioSource a = FonteLibre();
        a.Stop();
        a.clip = clip;
        a.loop = false;
        a.volume = Mathf.Clamp01(e.volume * escala * volumeMestre);
        if (e.volume * escala * volumeMestre > 1f) a.volume = 1f;
        a.pitch = PitchAleatorio(e);
        bool esp = conPos && e.espacial;
        a.spatialBlend = esp ? 0.8f : 0f;
        if (esp) a.transform.position = pos;
        a.Play();
    }

    private AudioSource FonteLibre()
    {
        for (int k = 0; k < pool.Length; k++)
        {
            int i = (seguinte + k) % pool.Length;
            if (!pool[i].isPlaying) { seguinte = (i + 1) % pool.Length; return pool[i]; }
        }
        AudioSource a = pool[seguinte];
        seguinte = (seguinte + 1) % pool.Length;
        return a;
    }

    // --- Carga do lanzamento (unha soa, cortada ao soltar) ---
    public static void CargaIniciar() { Obter().IniciarCarga(); }
    public static void CargaParar() { if (Instance != null) Instance.cargaFade = true; }

    private void IniciarCarga()
    {
        SonsXeringasConfig.Entrada e = Buscar(SomXer.LanzarCarga);
        if (e == null) return;
        AudioClip clip = Escoller(SomXer.LanzarCarga, e);
        carga.Stop();
        carga.clip = clip;
        carga.loop = false;
        carga.pitch = PitchAleatorio(e);
        carga.volume = Mathf.Clamp01(e.volume * volumeMestre);
        cargaFade = false;
        carga.Play();
    }

    // --- Bucles (ambiente, ronquido, latido, zumbido) ---
    public static void RonquidoIniciar() { Obter().Bucle(SomXer.Ronquido, 1f); }
    public static void RonquidoParar() { if (Instance != null) Instance.Bucle(SomXer.Ronquido, 0f); }

    // Efecto drogado: k = intensidade 0-1. Latido desde o principio, zumbido cando xa vai forte.
    public static void Drogado(float k, bool xogando)
    {
        if (Instance == null) { if (k <= 0.01f || !xogando) return; Obter(); }
        Instance.ActualizarDrogado(xogando ? k : 0f);
    }

    private void ActualizarDrogado(float k)
    {
        float l = Mathf.Clamp01((k - 0.04f) / 0.5f);
        float z = Mathf.Clamp01((k - 0.3f) / 0.5f);
        if (l <= 0f && !bucles.ContainsKey(SomXer.Latido) && z <= 0f && !bucles.ContainsKey(SomXer.Zumbido)) return;
        Bucle(SomXer.Latido, l * l * (3f - 2f * l));
        Bucle(SomXer.Zumbido, z * z * (3f - 2f * z));
        EstadoBucle b;
        if (bucles.TryGetValue(SomXer.Latido, out b) && b.fonte != null) b.fonte.pitch = Mathf.Lerp(0.9f, 1.35f, Mathf.Clamp01(k));
    }

    private void Bucle(SomXer son, float obxectivo)
    {
        EstadoBucle b;
        if (!bucles.TryGetValue(son, out b))
        {
            if (obxectivo <= 0f) return;
            SonsXeringasConfig.Entrada e = Buscar(son);
            if (e == null) return;
            b = new EstadoBucle();
            b.fonte = NovaFonte("Bucle_" + son);
            b.fonte.clip = Escoller(son, e);
            b.fonte.loop = true;
            b.fonte.volume = 0f;
            b.base_ = e.volume * volumeMestre;
            bucles[son] = b;
        }
        b.obxectivo = obxectivo;
    }

    private void PararBucles(bool conFade)
    {
        foreach (KeyValuePair<SomXer, EstadoBucle> kv in bucles)
        {
            kv.Value.obxectivo = 0f;
            if (!conFade) { kv.Value.actual = 0f; if (kv.Value.fonte != null) { kv.Value.fonte.volume = 0f; kv.Value.fonte.Stop(); } }
        }
        if (!conFade) { carga.Stop(); }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        foreach (KeyValuePair<SomXer, EstadoBucle> kv in bucles)
        {
            EstadoBucle b = kv.Value;
            if (b.fonte == null) continue;
            b.actual = Mathf.MoveTowards(b.actual, b.obxectivo, velocidadeBucles * dt);
            b.fonte.volume = Mathf.Clamp01(b.actual * b.base_);
            if (b.actual > 0f && !b.fonte.isPlaying) b.fonte.Play();
            else if (b.actual <= 0f && b.obxectivo <= 0f && b.fonte.isPlaying) b.fonte.Stop();
        }
        if (cargaFade && carga.isPlaying)
        {
            carga.volume = Mathf.MoveTowards(carga.volume, 0f, 8f * dt);
            if (carga.volume <= 0.001f) { carga.Stop(); cargaFade = false; }
        }
    }

    // --- Consulta (probas) ---
    public AudioMixerGroup Grupo => grupo;

    // ¿Está soando agora algún clip deste evento?
    public static bool Soa(SomXer son)
    {
        if (Instance == null) return false;
        return Instance.EstaSoando(son);
    }

    private bool EstaSoando(SomXer son)
    {
        SonsXeringasConfig.Entrada e = Buscar(son);
        if (e == null) return false;
        foreach (AudioSource a in pool) if (a.isPlaying && System.Array.IndexOf(e.clips, a.clip) >= 0) return true;
        if (carga.isPlaying && System.Array.IndexOf(e.clips, carga.clip) >= 0) return true;
        EstadoBucle b;
        if (bucles.TryGetValue(son, out b) && b.fonte != null && b.fonte.isPlaying && b.fonte.volume > 0f) return true;
        return false;
    }

    // Volume actual do bucle (probas)
    public float VolumeBucle(SomXer son)
    {
        EstadoBucle b;
        return bucles.TryGetValue(son, out b) && b.fonte != null ? b.fonte.volume : 0f;
    }

    // --- Fin da partida (chámase desde HUDXeringas.MostrarFin) ---
    public static void Fin(bool ganou, XogoXeringas.Motivo motivo)
    {
        SonsXeringas s = Obter();
        s.CargaFinal(ganou, motivo);
    }

    private void CargaFinal(bool ganou, XogoXeringas.Motivo motivo)
    {
        Bucle(SomXer.Ronquido, 0f);
        Bucle(SomXer.Latido, 0f);
        Bucle(SomXer.Zumbido, 0f);
        cargaFade = true;
        EstadoBucle b;
        if (bucles.TryGetValue(SomXer.Ambiente, out b)) b.obxectivo = ambienteNoFin;
        if (ganou)
        {
            Tocar(SomXer.Vitoria);
            TocarRetraso(SomXer.Billetes, 0.5f);
            return;
        }
        switch (motivo)
        {
            case XogoXeringas.Motivo.Desmaio:
                Tocar(SomXer.Desmaio);
                TocarRetraso(SomXer.Derrota, 1.4f, 0.8f);
                break;
            case XogoXeringas.Motivo.Disparo:
                Tocar(SomXer.Disparos);
                TocarRetraso(SomXer.Derrota, 0.9f);
                break;
            default:
                Tocar(SomXer.Derrota);
                break;
        }
    }
}
