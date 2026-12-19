using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Minixogo das xeringas (escena Xeringas): O Punti avanza polo corredor da galería ata a luz da rúa do
// fondo á esquerda (a META) mentres caen xeringas. O avance é automático por PASOS: ao empezar vai ata
// o primeiro camello; cada camello durmido = un paso ata o seguinte; tras o último, paso ata a meta.
// Só se ve un camello á vez: o seguinte aparece (entrando desde o lado) cando durmes o actual.
// - Chute normal (unha xeringa que te pica sen collela): resta diñeiro (ProgressService, pode quedar
//   en negativo), sobe o efecto drogado e salta o resplandor (o escuro vólvese luz uns segundos).
// - Coller: A xusto cando a xeringa que cae está á altura da man (almacénanse). Lanzar: manter RT e soltar.
// - Camellos: bloquean o paso ata que os durmes cunha xeringa lanzada; disparan (avisan co láser).
// Fin:
// - Chegar á meta con diñeiro > 0: gañas (gárdase e vaise á seguinte escena; baleiro = Main).
// - Chegar á meta con diñeiro <= 0: perdes (chegas sen cartos; a partida nova empeza co fiado),
//   igual que antes ao rematar o tempo en negativo.
// - Negro total do efecto drogado: derrota por desmaio. "impactosParaMorrer" disparos: derrota.
// - Coa cámara libre (F1 / Select) o xogo queda en pausa.
// - Billetes: cada camello durmido solta billetes (BilletesXeringas) que suman diñeiro ao collelos.
// - Pausa: Start / Esc / P (PausaXeringas), co panel da lenda de botóns.
[DefaultExecutionOrder(-100)]
public class XogoXeringas : MonoBehaviour
{
    public enum Motivo { Ningun, Desmaio, Disparo, SenCartos }

    public static XogoXeringas Instance { get; private set; }

    [Tooltip("Agardar a A / Enter / Backspace / Espazo antes de empezar (despois da pantalla de carga)")]
    public bool agardarInicio = true;

    [Header("Diñeiro")]
    [Tooltip("Céntimos que resta cada picotazo (600 = 6 €). O diñeiro pode quedar en negativo (fiado)")]
    [Min(0)] public int custoPicotazoCents = 600;
    [Tooltip("Todo chute normal (non collido) dispara o resplandor, como antes o vaivén")]
    public bool chuteConResplandor = true;
    [Tooltip("Segundos mínimos entre gardados mentres se xoga")]
    public float autosaveInterval = 2f;

    [Header("Derrota")]
    [Tooltip("Se o efecto drogado chega a negro total, pérdese por desmaio")]
    public bool derrotaPorDesmaio = true;
    [Tooltip("Disparos dos camellos que matan (legado)")]
    [Min(1)] public int impactosParaMorrer = 3;
    [Tooltip("Vida máxima do xogador (os proxectís dos camellos quitan 1.5, 2, 3 ou 5)")]
    [Min(1f)] public float vidaMaxima = 10f;
    [Tooltip("Segundos sen poder recibir outro disparo")]
    public float invulnerableDisparo = 0.8f;
    [Tooltip("Chegar á meta con diñeiro <= 0 é derrota (fiado)")]
    public bool metaSenCartosPerde = true;

    [Header("Fin")]
    [Tooltip("Escena que se carga ao superar. Baleiro = volver ao menú (Main)")]
    public string escenaSeguinte = "";
    [Tooltip("Segundos que se ve a mensaxe de fin antes de cambiar de escena")]
    [Min(0f)] public float demoraFin = 2.5f;

    [Header("Modo historia (o arcade configúrase en ArcadeXeringas)")]
    [Tooltip("Diñeiro (céntimos) co que empeza a partida en modo historia (5000 = 50 €). -1 = non tocar o que xa teña o xogador")]
    public int dineiroInicialHistoriaCents = -1;
    [Tooltip("Escena tras perder en historia. Baleiro = menú (Main), que despois segue á Playa")]
    public string escenaTrasDerrota = "";

    [Header("Avance por pasos")]
    [Tooltip("Camellos en orde de encontro (o constructor énchea). Só se ve un á vez")]
    public CamelloXeringas[] camellos = new CamelloXeringas[0];
    [Tooltip("Cor do chándal de cada camello (por orde; se hai máis camellos ca cores, repítense). A raia segue branca")]
    public Color[] coresChandal = { new Color(0.05f, 0.28f, 0.95f), new Color(0.85f, 0.06f, 0.05f), new Color(0.05f, 0.62f, 0.16f), new Color(0.97f, 0.8f, 0.05f) };
    [Tooltip("O primeiro camello tamén chega en patinete ao empezar (se non, xa está alí)")]
    public bool primeiroChegaEnPatinete = true;
    [Tooltip("Ao empezar, dar o primeiro paso ata o primeiro camello")]
    public bool pasoInicial = true;
    [Tooltip("Segundos desde que durmes un camello ata que empeza o paso (para velo caer)")]
    [Min(0f)] public float pausaAntesPaso = 0.7f;
    [Tooltip("Metros antes da meta (Z) onde remata o último paso; negativo = pasa a liña da meta")]
    public float marxeMeta = -0.15f;

    [Header("Referencias")]
    public BrazoXeringas brazo;
    public XeradorXeringas xerador;
    public EfectoDrogado efecto;
    public HUDXeringas hud;
    public CamaraLibreXeringas camaraLibre;
    public PasilloXeringas pasillo;

    public float TempoXogo { get; private set; }
    public int Picotazos { get; private set; }
    public int Impactos { get; private set; }
    public float DanoRecibido { get; private set; }
    public int Durmidos { get; private set; }
    public float VidaActual => Mathf.Max(0f, vidaMaxima - DanoRecibido);
    public float Vida01 => vidaMaxima > 0f ? Mathf.Clamp01(VidaActual / vidaMaxima) : 0f;
    public int VidaRestante => Mathf.CeilToInt(VidaActual);
    public bool Empezado { get; private set; }
    public bool Rematado { get; private set; }
    public bool Gañou { get; private set; }
    public Motivo MotivoFin { get; private set; }
    public int FrameInicio { get; private set; } = -1;
    public bool PausaPercorrido => camaraLibre != null && camaraLibre.Activa;
    // O xogo avanza: empezado, sen rematar e sen a cámara libre (a pausa do menú xa pon timeScale = 0)
    public bool Xogando => Empezado && !Rematado && !PausaPercorrido;
    // Progreso polo corredor (sobe a dificultade das xeringas)
    public float Progreso => pasillo != null && brazo != null ? pasillo.Progreso(brazo.Z) : 0f;
    public float DistanciaMeta => pasillo != null && brazo != null ? pasillo.DistanciaMeta(brazo.Z) : 0f;

    private float ultimoDisparo = float.NegativeInfinity;
    private MusicaXeringas musica;
    private bool inicioPendente;
    // Intro da música: a escena vese pero a partida non pode empezar (agás nas repeticións)
    public bool EnIntroMusica => musica != null && !musica.IntroRematada && !RepeticionXeringas.EnRepeticion;
    private int indiceCamello;

    // Camello do encontro actual (o único visible e esperto); null tras o último
    public CamelloXeringas CamelloActual => camellos != null && indiceCamello < camellos.Length ? camellos[indiceCamello] : null;
    public int IndiceCamello => indiceCamello;

    // Distancia brazo-camello en cada encontro e distancia cámara-brazo
    public const float DistanciaEncontro = 6f;
    // Distancia de referencia só para escoller a Z do brazo nos encontros (a cámara real non se move)
    public const float DistanciaCamaraXogo = 2f;

    // Z do brazo no encontro co camello i: DistanciaEncontro por diante del
    public float ZEncontro(int i) => camellos[i].PosicionDestino.z - DistanciaEncontro;

    // Z do brazo para un camello en zCamello: a cámara queda xusto pasada a columna anterior (ningunha
    // columna entre cámara e brazo) e o brazo fóra da marxe da columna seguinte.
    private float ZBrazoAxustado(float zCamello)
    {
        float zb = zCamello - DistanciaEncontro;
        if (pasillo == null || pasillo.obstaculos == null) return zb;
        for (int iter = 0; iter < 4; iter++)
        {
            bool cambio = false;
            foreach (PasilloXeringas.Obstaculo o in pasillo.obstaculos)
            {
                if (o.medioZ > 1.5f) continue; // murete do fondo
                float zc = zb - DistanciaCamaraXogo;
                float desdeCam = o.z + o.medioZ + pasillo.marxeCamara + 0.05f;
                float ataBrazo = o.z - o.medioZ - pasillo.marxeBrazo - 0.05f;
                // columna entre cámara e brazo, ou cámara/brazo dentro da súa marxe: avanzar
                if (zc < desdeCam && zb > ataBrazo) { zb = desdeCam + DistanciaCamaraXogo; cambio = true; }
            }
            if (!cambio) break;
        }
        return zb;
    }

    // Afasta cada camello para que quede a DistanciaEncontro do brazo axustado
    private void ColocarCamellos()
    {
        if (camellos == null) return;
        for (int i = 0; i < camellos.Length; i++)
        {
            CamelloXeringas c = camellos[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            float zb = ZBrazoAxustado(p.z);
            float zNovo = zb + DistanciaEncontro;
            if (pasillo != null) zNovo = Mathf.Min(zNovo, pasillo.zEscalon - 0.5f);
            c.transform.position = new Vector3(p.x, p.y, zNovo);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _ = ProgressService.Data;
        // repeticións (gravación / reprodución): engádese só se a escena non o trae
        if (GetComponent<RepeticionXeringas>() == null) gameObject.AddComponent<RepeticionXeringas>();
        // billetes dos camellos e pausa propia (Start / Esc / P): engádense se a escena non os trae
        if (GetComponent<BilletesXeringas>() == null) gameObject.AddComponent<BilletesXeringas>();
        if (GetComponent<PausaXeringas>() == null) gameObject.AddComponent<PausaXeringas>();
        // música da escena (A_la_Espera): créase se non vén xa do arcade
        musica = MusicaXeringas.Obter(); // carga o progreso se aínda non se cargou
    }

    private void Start()
    {
        // A cámara mantén a distancia e altura da escena; só se colocan os camellos.
        ColocarCamellos();
        // só o primeiro camello á vista
        if (camellos != null)
            for (int i = 0; i < camellos.Length; i++)
                if (camellos[i] != null)
                {
                    if (coresChandal != null && coresChandal.Length > 0) camellos[i].PorCorChandal(coresChandal[i % coresChandal.Length]);
                    camellos[i].Configurar(i); // vida segundo a orde
                    camellos[i].gameObject.SetActive(i == 0 && !primeiroChegaEnPatinete);
                }
        // modo historia: diñeiro inicial configurable (nin en arcade nin en repetición)
        if (dineiroInicialHistoriaCents >= 0 && !ArcadeXeringas.PartidaArcade && !RepeticionXeringas.EnRepeticion && ProgressService.MoneyCents != dineiroInicialHistoriaCents)
            ProgressService.AddMoneyCents(dineiroInicialHistoriaCents - ProgressService.MoneyCents);
        // a pausa da partida é a de PausaXeringas (panel con lenda): a xeral do SceneController (menú Main) queda bloqueada
        if (!RepeticionXeringas.EnRepeticion) SceneController.PausaBloqueada = true;
        if (!RepeticionXeringas.EnRepeticion && musica != null)
        {
            musica.Play();
            if (!musica.IntroRematada) musica.AmosarTexto(true);
        }
        if (!agardarInicio) { if (EnIntroMusica) inicioPendente = true; else Empezar(); }
        else if (hud != null) hud.MostrarInicio(true);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            if (!RepeticionXeringas.BloquearGardado) ProgressService.SaveIfDirty(0f);
            if (!RepeticionXeringas.EnRepeticion) SceneController.PausaBloqueada = false;
            if (musica != null) musica.Parar();
            Instance = null;
        }
    }

    private void Update()
    {
        if (!Empezado && !Rematado && !PausaPercorrido && (EntradaXeringas.Activa ? EntradaXeringas.Inicio : PulsouAccion())) Empezar();
        if (inicioPendente && !EnIntroMusica) { inicioPendente = false; Empezar(); }

        if (Xogando)
        {
            TempoXogo += Time.deltaTime;
            if (pasillo != null && brazo != null && pasillo.EnMeta(brazo.X, brazo.Z))
            {
                if (ProgressService.MoneyCents > 0 || !metaSenCartosPerde) Superar();
                else Perder(Motivo.SenCartos);
            }
            else if (derrotaPorDesmaio && efecto != null && efecto.NegroTotal)
            {
                Perder(Motivo.Desmaio);
            }
        }

        if (!RepeticionXeringas.BloquearGardado) ProgressService.SaveIfDirty(autosaveInterval);
    }

    // A (mando) ou Backspace / Espazo (teclado), como nos outros minixogos
    public static bool PulsouAccion()
    {
        if (ControisTactilesXeringas.Activo && ControisTactilesXeringas.TocouPantalla()) return true;
        Keyboard k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
        foreach (Gamepad g in Gamepad.all)
        {
            if (g.buttonSouth.wasPressedThisFrame) return true;
        }
        return false;
    }

    public void Empezar()
    {
        if (Empezado || Rematado) return;
        if (EnIntroMusica) return; // a intro da música aínda non rematou
        if (musica != null) musica.AmosarTexto(false);
        Empezado = true;
        FrameInicio = Time.frameCount;
        if (hud != null) hud.MostrarInicio(false);
        if (primeiroChegaEnPatinete && CamelloActual != null)
        {
            CamelloActual.gameObject.SetActive(true);
            CamelloActual.Aparecer();
        }
        if (pasoInicial && brazo != null) brazo.PasoA(CamelloActual != null ? ZEncontro(indiceCamello) : ZFinal(), CamelloActual != null ? float.PositiveInfinity : XFinal());
    }

    private float ZFinal() => pasillo != null ? pasillo.metaZ - marxeMeta : (brazo != null ? brazo.Z : 0f);
    private float XFinal() => pasillo != null ? pasillo.metaXMax - 0.8f : float.PositiveInfinity;

    // Z máxima á que pode chegar o brazo: o camello esperto máis próximo bloquea
    public float LimiteAvance()
    {
        float lim = float.PositiveInfinity;
        foreach (CamelloXeringas c in CamelloXeringas.Todos)
        {
            if (c == null || !c.Esperto) continue;
            float z = c.transform.position.z - c.distanciaBloqueo;
            if (brazo != null && z < brazo.Z - 0.5f) continue; // xa quedou atrás (non debería pasar)
            if (z < lim) lim = z;
        }
        return lim;
    }

    // Chamado polo brazo cando unha xeringa o pica (chute normal)
    public void RexistrarPicotazo(Vector3 puntoMundo, bool conPunoActivo = false)
    {
        Picotazos++;
        ProgressService.AddMoneyCents(-custoPicotazoCents); // sen tope: pode quedar en negativo
        if (hud != null) hud.Popup(puntoMundo, custoPicotazoCents);
        if (efecto != null) efecto.Picotazo(conPunoActivo || chuteConResplandor);
    }

    // Chamado por un camello ou proxectil cando acerta ao xogador
    public void RecibirDisparo(CamelloXeringas quen, float dano = 1f)
    {
        if (!Xogando || TempoXogo - ultimoDisparo < invulnerableDisparo) return;
        ultimoDisparo = TempoXogo;
        Impactos++;
        DanoRecibido += Mathf.Max(0.1f, dano);
        if (brazo != null) brazo.RecibirDisparo();
        if (hud != null) hud.Dano();
        if (DanoRecibido >= vidaMaxima - 0.001f) Perder(Motivo.Disparo);
    }

    public void CamelloDurmido(CamelloXeringas c)
    {
        Durmidos++;
        if (c == null || c != CamelloActual) return;
        // billetes disparados desde o camello: cóllense no avance ata o seguinte
        BilletesXeringas billetes = GetComponent<BilletesXeringas>();
        if (billetes != null) billetes.Soltar(c, indiceCamello);
        indiceCamello++;
        CamelloXeringas seguinte = CamelloActual;
        if (seguinte != null)
        {
            seguinte.gameObject.SetActive(true);
            seguinte.Aparecer();
        }
        StartCoroutine(PasoTrasPausa(seguinte != null ? ZEncontro(indiceCamello) : ZFinal(), seguinte != null ? float.PositiveInfinity : XFinal()));
    }

    private IEnumerator PasoTrasPausa(float z, float xMax)
    {
        float t = 0f;
        while (t < pausaAntesPaso) { if (Xogando) t += Time.deltaTime; yield return null; }
        if (!Rematado && brazo != null) brazo.PasoA(z, xMax);
    }

    private void Superar()
    {
        if (Rematado) return;
        Rematado = true;
        if (musica != null) musica.FadeFin();
        Gañou = true;
        MotivoFin = Motivo.Ningun;
        if (!RepeticionXeringas.BloquearGardado) ProgressService.Save();
        if (hud != null) hud.MostrarFin(true, Motivo.Ningun);
        StartCoroutine(SairTrasDemora(false));
    }

    // Derrota: a partida remata. A seguinte empeza coa débeda (fiado) que quede.
    private void Perder(Motivo motivo)
    {
        if (Rematado) return;
        Rematado = true;
        if (musica != null) musica.FadeFin();
        Gañou = false;
        MotivoFin = motivo;
        if (!RepeticionXeringas.BloquearGardado) ProgressService.Save();
        if (hud != null) hud.MostrarFin(false, motivo);
        StartCoroutine(SairTrasDemora(true));
    }

    private IEnumerator SairTrasDemora(bool derrota)
    {
        float t = 0f;
        while (t < demoraFin)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (RepeticionXeringas.EnRepeticion) { RepeticionXeringas.Instance.Sair(); yield break; }
        if (ArcadeXeringas.PartidaArcade) { ArcadeXeringas.FinPartida(this); yield break; } // modo arcade: final, puntuación e iniciais
        if (ArcadeXeringas.SesionArcade) { ArcadeXeringas.VolverAoTitulo(); yield break; } // arcade solto sen partida lanzada: nunca a Main/Playa
        SceneController.PausaBloqueada = false;
        SceneController sc = FindAnyObjectByType<SceneController>();
        if (derrota)
        {
            // partida nova co fiado: bórrase o resto do progreso pero a débeda queda
            ProgressService.NovaPartida();
            if (!string.IsNullOrEmpty(escenaTrasDerrota)) { if (sc != null) sc.ChangeGameScene(escenaTrasDerrota); else SceneManager.LoadScene(escenaTrasDerrota); }
            else if (sc != null) sc.ReturnToMenu();
            else SceneManager.LoadScene("Main");
        }
        else if (!string.IsNullOrEmpty(escenaSeguinte))
        {
            if (sc != null) sc.ChangeGameScene(escenaSeguinte);
            else SceneManager.LoadScene(escenaSeguinte);
        }
        else
        {
            if (sc != null) sc.ReturnToMenu();
            else SceneManager.LoadScene("Main"); // probando Xeringas soa no Editor
        }
    }

    // --- Foto do estado (repeticións) ---
    public void FotoEscribir(BufXer w)
    {
        w.WF(TempoXogo); w.WI(Picotazos); w.WI(Impactos); w.WF(DanoRecibido); w.WI(Durmidos); w.WI(indiceCamello); w.WF(ultimoDisparo); w.WI(ProgressService.MoneyCents);
    }

    // devolve a diferenza de diñeiro (céntimos) antes de corrixir
    public int FotoLer(BufXer r, bool aplicar)
    {
        float tx = r.RF(); int pi = r.RI(), im = r.RI(); float dr = r.RF(); int du = r.RI(), ic = r.RI(); float ud = r.RF(); int m = r.RI();
        int dif = m - ProgressService.MoneyCents;
        if (!aplicar) return dif;
        TempoXogo = tx; Picotazos = pi; Impactos = im; DanoRecibido = dr; Durmidos = du; ultimoDisparo = ud;
        if (dif != 0) ProgressService.AddMoneyCents(dif);
        return dif;
    }

    // --- Probas (Inspector / Pipeline) ---
    [ContextMenu("Probas/Forzar picotazo")]
    public void ForzarPicotazo()
    {
        if (brazo != null) brazo.RecibirPicotazo(null);
    }

    [ContextMenu("Probas/Picotazo co puño activo")]
    public void ForzarPicotazoResplandor()
    {
        if (brazo == null) return;
        brazo.Roubar();
        brazo.RecibirPicotazo(null, true);
    }

    // Leva o xogador a unha Z (probas): move o Xogador sen pasar polos bloqueos
    public void LevarA(float zBrazo)
    {
        if (brazo == null || brazo.xogador == null) return;
        brazo.xogador.position += Vector3.forward * (zBrazo - brazo.Z);
    }
}



