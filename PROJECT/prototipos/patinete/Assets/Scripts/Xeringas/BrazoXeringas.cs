using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Brazo low-poly d'O Punti. Lateral rápido en X (stick / cruceta / A-D / frechas).
// O avance polo corredor xa NON é manual: XogoXeringas manda "pasos" (PasoA) ao durmir cada camello e
// o brazo móvese suave ata alí (o Xogador, pai do brazo e da cámara, é o que avanza en Z).
// Botóns:
//  - COLLER (A no mando / Enter ou Enter do teclado numérico no teclado): xesto de roubar (zarpazo de carteirista:
//    a man sae, ábrese, pecha os dedos e retírase cara ao corpo). Mentres a man está fóra, se unha
//    xeringa que cae pasa á altura da man, cóllese. Pódense almacenar ata "maxChutas".
//  - LANZAR (RT no mando / Espazo ou Backspace no teclado): MANTER = cargar (barra e punto de mira),
//    SOLTAR = lanza UNHA chuta cara adiante en parábola.
public class BrazoXeringas : MonoBehaviour
{
    [Header("Movemento lateral")]
    [Tooltip("Velocidade máxima en X (m/s)")]
    public float velocidade = 4.5f;
    [Tooltip("Aceleración / freada en m/s²")]
    public float aceleracion = 28f;
    [Tooltip("O brazo non sae de [-limiteX, limiteX] (mundo)")]
    public float limiteX = 4.2f;
    [Tooltip("Zona morta do stick")]
    [Range(0f, 0.9f)] public float zonaMorta = 0.2f;
    [Tooltip("Graos que se inclina o brazo ao moverse")]
    public float inclinacionMovemento = 6f;

    [Header("Paso polo corredor (automático)")]
    [Tooltip("Pai do brazo e da cámara: é o que avanza en Z")]
    public Transform xogador;
    public PasilloXeringas pasillo;
    [Tooltip("Velocidade media do paso automático (m/s). A duración do paso = distancia / esta velocidade")]
    [Min(0.1f)] public float velocidadePaso = 2.2f;
    [Tooltip("Duración mínima dun paso (s), aínda que sexa curto")]
    [Min(0.05f)] public float duracionPasoMin = 0.8f;
    [Tooltip("Velocidade lateral coa que se aparta dunha columna que bloquea o paso (m/s)")]
    public float velocidadeEsquivar = 3f;
    [Tooltip("Suavizado da altura nos chanzos (s)")]
    public float suavizadoChan = 0.12f;

    [Header("Colisión")]
    public Transform codo;
    public Transform pulso;
    public Transform puno;
    public Transform ombro;
    public float radioAntebrazo = 0.06f;
    public float radioPuno = 0.11f;
    public float radioBrazo = 0.07f;

    [Header("Picotazo")]
    [Tooltip("Onde se crava a xeringa (no codo)")]
    public Transform puntoInxeccion;
    [Tooltip("Segundos sen poder recibir outro picotazo")]
    public float invulnerable = 0.3f;
    [Tooltip("Amplitude da sacudida ao recibir un picotazo (m)")]
    public float sacudida = 0.06f;
    public Transform malla;
    [Tooltip("Segmento dianteiro (antebrazo + puño), pivote no codo")]
    public Transform antebrazo;
    [Tooltip("Dedos (fillo do antebrazo, pivote na base dos dedos): ábrense e péchanse no xesto de roubar")]
    public Transform dedos;

    [Header("Xesto de roubar (coller)")]
    [Tooltip("Duración total do zarpazo (s)")]
    [Min(0.1f)] public float duracionRoubo = 0.42f;
    [Tooltip("Fracción do xesto na que a man xa está fóra e pecha (0-1)")]
    [Range(0.1f, 0.9f)] public float momentoPeche = 0.38f;
    [Tooltip("Graos que o antebrazo sae cara adiante ao estirar a man")]
    public float anguloAlcance = 48f;
    [Tooltip("Graos que o antebrazo vai cara atrás (cara ao corpo) ao retirar")]
    public float anguloRetirada = 38f;
    [Tooltip("Graos que xira o pulso (zarpazo de lado)")]
    public float xiroZarpazo = 34f;
    [Tooltip("Desprazamento da man ao estirar (local: X lado, Y arriba, Z adiante)")]
    public Vector3 desprazamentoAlcance = new Vector3(0.18f, 0.22f, 0.4f);
    [Tooltip("Desprazamento ao retirar a man cara ao corpo")]
    public Vector3 desprazamentoRetirada = new Vector3(-0.16f, -0.14f, -0.3f);
    [Tooltip("Graos que se abren os dedos ao estirar a man")]
    public float aperturaDedos = 110f;

    [Header("Coller")]
    [Tooltip("Segundos despois de pulsar nos que unha xeringa á altura da man se colle")]
    public float ventaColler = 0.15f;
    [Tooltip("Distancia máxima en X entre a xeringa e a man (m)")]
    public float radioColler = 0.4f;
    [Tooltip("Banda de altura da punta da xeringa respecto da man (m): (abaixo, arriba)")]
    public Vector2 bandaColler = new Vector2(-0.35f, 0.3f);
    [Tooltip("Máximo de chutas almacenadas (collidas sen lanzar)")]
    [Min(1)] public int maxChutas = 5;

    [Header("Lanzar")]
    [Tooltip("Segundos mantendo para a carga máxima")]
    public float cargaMax = 1.0f;
    [Tooltip("Alcance sen carga (m)")]
    public float alcanceMin = 2.5f;
    [Tooltip("Alcance coa carga máxima (m)")]
    public float alcanceMax = 14f;
    [Tooltip("Ángulo de saída (graos sobre a horizontal)")]
    public float anguloLanzamento = 22f;
    public float gravidadeLanzamento = 9.8f;
    [Tooltip("Graos que o antebrazo vai cara atrás coa carga máxima")]
    public float anguloCarga = 40f;
    [Tooltip("Segundos sen poder lanzar outra despois de lanzar")]
    public float esperaTrasLanzar = 0.25f;
    [Tooltip("Altura do chan para calcular onde cae (mundo)")]
    public float chanLanzamento = -0.28f;

    public bool PunoActivo => tRoubo >= 0f;
    public bool Roubando => tRoubo >= 0f;
    public float Roubo01 => tRoubo >= 0f ? Mathf.Clamp01(tRoubo / duracionRoubo) : -1f;

    public float Velocidade => vel;
    public float VelocidadeZ => velZ;
    public float X => transform.position.x;
    public float Z => transform.position.z;
    public Xeringa EnMan { get; private set; }
    private readonly List<ProxectilCamello> proxectis = new List<ProxectilCamello>();
    // Obxectos do camello collidos ao voo, na orde en que se lanzan (o primeiro é o da man)
    public IReadOnlyList<ProxectilCamello> ProxectisEnMan => proxectis;
    public ProxectilCamello ProxectilEnMan => proxectis.Count > 0 ? proxectis[0] : null;
    public int Chutas { get; private set; }
    public bool Cargando { get; private set; }
    public float Carga01 => cargaMax > 0f ? Mathf.Clamp01(carga / cargaMax) : 1f;
    public int Collidas { get; private set; }
    public int Lanzadas { get; private set; }
    public float AlcanceActual => Mathf.Lerp(alcanceMin, alcanceMax, Carga01);
    public bool EnPaso => pasoActivo;

    private float vel;
    private float velZ;
    private float velY;
    private float ultimoPicotazo = float.NegativeInfinity;
    private float tempoSacudida;
    private Quaternion rotMalla;
    private Vector3 posMalla;
    private Quaternion rotAntebrazo = Quaternion.identity;
    private Quaternion rotDedos = Quaternion.identity;
    private float tRoubo = -1f;
    private float tColler = -1f;
    private float carga;
    private float tLanzado = -1f;
    private float yBaseXogador;
    // paso
    private bool pasoActivo;
    private float pasoZ0, pasoZ1, pasoT, pasoDur, pasoXMax = float.PositiveInfinity;

    // Entrada simulada (probas por Pipeline)
    [System.NonSerialized] public float eixoSimuladoX;
    [System.NonSerialized] public bool accionSimulada;
    [System.NonSerialized] public bool lanzarSimulado;
    private bool accionSimuladaPrevia;
    private bool lanzarSimuladoPrevio;

    private void Awake()
    {
        if (antebrazo != null) rotAntebrazo = antebrazo.localRotation;
        if (dedos != null) rotDedos = dedos.localRotation;
        if (malla != null)
        {
            rotMalla = malla.localRotation;
            posMalla = malla.localPosition;
        }
        if (xogador != null) yBaseXogador = xogador.position.y;
    }

    private float tPasos; // temporizador dos pasos (son)

    // Paso automático ata zObx (Z do brazo). xMax: se o destino o pide (meta á esquerda), o brazo vai
    // á esquerda desta X durante o paso.
    public void PasoA(float zObx, float xMax = float.PositiveInfinity)
    {
        pasoZ0 = Z;
        pasoZ1 = zObx;
        pasoT = 0f;
        pasoDur = Mathf.Max(duracionPasoMin, Mathf.Abs(zObx - pasoZ0) / Mathf.Max(0.1f, velocidadePaso));
        pasoXMax = xMax;
        pasoActivo = Mathf.Abs(zObx - pasoZ0) > 0.01f;
        if (pasoActivo) { SonsXeringas.Tocar(SomXer.WhooshAvance); tPasos = 0f; }
    }

    private void Update()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        bool xogando = xogo == null || xogo.Xogando;
        float dt = xogando ? Time.deltaTime : 0f;
        bool inicio = xogo != null && Time.frameCount == xogo.FrameInicio;

        bool ent = EntradaXeringas.Activa;
        bool pulsou = xogando && (ent ? EntradaXeringas.Coller : PulsouColler()) && !inicio;
        bool pulsouLanzar = xogando && (ent ? EntradaXeringas.LanzarPulsado : PulsouLanzar());
        bool mantenLanzar = xogando && (ent ? EntradaXeringas.LanzarMantido : MantenLanzar());
        accionSimuladaPrevia = accionSimulada;
        lanzarSimuladoPrevio = lanzarSimulado;
        ActualizarColler(pulsou, dt);
        ActualizarLanzar(pulsouLanzar, mantenLanzar, dt);
        if (tRoubo >= 0f) { tRoubo += dt; if (tRoubo >= duracionRoubo) tRoubo = -1f; }

        // --- lateral (rápido; en táctil segue directamente o arrastre do dedo en pantalla)
        Vector3 p = transform.position;
        float nx;
        if (xogando && !ent && ControisTactilesXeringas.Activo && ControisTactilesXeringas.Arrastando)
        {
            float dx = ControisTactilesXeringas.DeltaMundoX;
            nx = p.x + dx;
            vel = dt > 0.0001f ? Mathf.Clamp(dx / dt, -velocidade, velocidade) : 0f;
        }
        else
        {
            float eixo = xogando ? (ent ? EntradaXeringas.EixoF : LerEixo()) : 0f;
            float obxVel = eixo * velocidade;
            if (pasoActivo && p.x > pasoXMax) obxVel = -velocidade; // a meta está á esquerda
            vel = Mathf.MoveTowards(vel, obxVel, aceleracion * dt);
            nx = p.x + vel * dt;
        }
        if (Mathf.Abs(nx) >= limiteX)
        {
            nx = Mathf.Clamp(nx, -limiteX, limiteX);
            vel = 0f;
        }
        if (pasillo != null && nx != p.x && pasillo.BloqueaBrazo(nx, p.z) && !pasillo.BloqueaBrazo(p.x, p.z))
        {
            nx = p.x;
            vel = 0f;
        }
        p.x = nx;
        transform.position = p;

        // --- paso automático: móvese o Xogador (brazo + cámara)
        velZ = 0f;
        if (xogador != null)
        {
            if (pasoActivo && dt > 0f)
            {
                float z = Z;
                float k = Mathf.Clamp01((pasoT + dt) / pasoDur);
                float e = k * k * (3f - 2f * k); // smoothstep: arranca e frea suave
                float nz = Mathf.Lerp(pasoZ0, pasoZ1, e);
                if (pasillo != null && pasillo.Bloquea(p.x, nz) && !pasillo.Bloquea(p.x, z))
                {
                    // unha columna no camiño: apártase cara ao lado no que xa está e agarda
                    float lado = p.x < 0f || (p.x == 0f) ? -1f : 1f;
                    float ex = Mathf.Clamp(p.x + lado * velocidadeEsquivar * dt, -limiteX, limiteX);
                    if (!pasillo.Bloquea(ex, z)) { p.x = ex; transform.position = p; }
                }
                else
                {
                    pasoT += dt;
                    velZ = (nz - z) / dt;
                    tPasos -= dt;
                    if (tPasos <= 0f) { SonsXeringas.Tocar(SomXer.Pasos, 0.8f); tPasos = 1.25f; }
                    xogador.position += Vector3.forward * (nz - z);
                    if (k >= 1f) { pasoActivo = false; pasoXMax = float.PositiveInfinity; }
                }
            }
            if (pasillo != null)
            {
                Vector3 xp = xogador.position;
                float obxY = yBaseXogador + pasillo.DesnivelEn(transform.position.x, transform.position.z);
                xp.y = Mathf.SmoothDamp(xp.y, obxY, ref velY, suavizadoChan);
                xogador.position = xp;
            }
        }

        AnimarBrazo(dt);
    }

    // ---- poses: xesto de roubar, carga e latigazo do lanzamento
    private void AnimarBrazo(float dt)
    {
        if (malla == null) return;
        tempoSacudida = Mathf.Max(0f, tempoSacudida - dt);
        float s = tempoSacudida / 0.35f;
        Vector3 off = new Vector3(Mathf.Sin(Time.time * 70f), Mathf.Sin(Time.time * 53f) * 0.5f, 0f) * (sacudida * s * s);
        float incl = velocidade > 0f ? -vel / velocidade * inclinacionMovemento : 0f;

        // Xesto de roubar: 0..peche = sae rápido e abre a man; peche..peche+0.12 = pecha de golpe;
        // despois retírase cara ao corpo e volve ao repouso.
        float alc = 0f, ret = 0f, abre = 0f;
        if (tRoubo >= 0f)
        {
            float u = Mathf.Clamp01(tRoubo / duracionRoubo);
            float pc = momentoPeche;
            if (u < pc)
            {
                float a = u / pc;
                alc = 1f - (1f - a) * (1f - a); // ease-out: sae disparada
                abre = Mathf.Clamp01(a * 1.6f);
            }
            else
            {
                float b = (u - pc) / (1f - pc);
                abre = Mathf.Clamp01(1f - b / 0.18f); // pecha os dedos de golpe
                alc = Mathf.Clamp01(1f - b / 0.35f);
                alc = alc * alc;
                ret = Mathf.Sin(Mathf.PI * Mathf.Clamp01(b)) * Mathf.Clamp01(b / 0.25f); // tira cara a si e volve
            }
        }
        float angCarga = 0f;
        if (Cargando) angCarga = anguloCarga * Carga01;
        else if (tLanzado >= 0f) { float k = Mathf.Clamp01(tLanzado / 0.18f); angCarga = -anguloAlcance * 0.7f * Mathf.Sin(Mathf.PI * k); }
        if (tLanzado >= 0f) { tLanzado += dt; if (tLanzado > esperaTrasLanzar) tLanzado = -1f; }

        Vector3 desp = desprazamentoAlcance * alc + desprazamentoRetirada * ret;
        malla.localPosition = posMalla + off + desp;
        malla.localRotation = Quaternion.Euler(0f, 0f, incl + s * 4f + xiroZarpazo * (alc - 0.6f * ret)) * rotMalla;
        if (antebrazo != null)
        {
            // + = adiante (lonxe da cámara), - = atrás (cara ao corpo / á cámara)
            float ang = anguloAlcance * alc - anguloRetirada * ret - angCarga;
            antebrazo.localRotation = Quaternion.Euler(ang, 0f, 0f) * rotAntebrazo;
        }
        if (dedos != null) dedos.localRotation = Quaternion.Euler(aperturaDedos * abre, 0f, 0f) * rotDedos;
    }

    // Pulsar = xesto de roubar e ventá curta para coller
    private void ActualizarColler(bool pulsou, float dt)
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (pulsou)
        {
            if (tRoubo < 0f || tRoubo > duracionRoubo * 0.7f) Roubar();
            tColler = 0f;
        }
        if (tColler >= 0f)
        {
            ProxectilCamello prox = puno != null
                ? ProxectilCamello.BuscarParaColler(puno.position, Mathf.Max(radioColler * 1.8f, 0.75f))
                : null;
            if (prox != null)
            {
                CollerProxectil(prox);
            }
            else
            {
                XeradorXeringas xer = xogo != null ? xogo.xerador : null;
                Xeringa x = Chutas < maxChutas && xer != null && puno != null ? xer.BuscarParaColler(puno.position, radioColler, bandaColler) : null;
                if (x != null) Coller(x);
                else
                {
                    tColler += dt;
                    if (tColler > ventaColler) tColler = -1f;
                }
            }
        }
    }

    // Manter RT = cargar, soltar = lanzar unha
    private void ActualizarLanzar(bool pulsou, bool mantido, float dt)
    {
        if (Chutas <= 0 && ProxectilEnMan == null) { Cargando = false; carga = 0f; return; }
        if (pulsou && tLanzado < 0f) { Cargando = true; carga = 0f; SonsXeringas.CargaIniciar(); }
        if (Cargando)
        {
            if (mantido) carga = Mathf.Min(cargaMax, carga + dt);
            else Lanzar();
        }
    }

    public void Coller(Xeringa x)
    {
        if (x == null || Chutas >= maxChutas) return;
        tColler = -1f;
        Chutas++;
        Collidas++;
        SonsXeringas.Tocar(SomXer.Agarrar);
        // a man pecha xusto agora: o xesto salta ao momento do peche
        if (tRoubo < duracionRoubo * momentoPeche) tRoubo = duracionRoubo * momentoPeche;
        if (EnMan == null)
        {
            EnMan = x;
            x.Coller(this);
            if (ProxectilEnMan != null) EnMan.gameObject.SetActive(false);
        }
        else x.Devolver(); // a que xa hai na man representa a morea; esta vai ao "peto"
    }

    public void CollerProxectil(ProxectilCamello prox)
    {
        if (prox == null || proxectis.Contains(prox)) return;
        tColler = -1f;
        proxectis.Add(prox);
        if (EnMan != null) EnMan.gameObject.SetActive(false);
        prox.Coller(this);
        if (proxectis.Count > 1) prox.gameObject.SetActive(false); // agarda no peto ata que lle toque
        SonsXeringas.Tocar(SomXer.Agarrar);
        if (tRoubo < duracionRoubo * momentoPeche) tRoubo = duracionRoubo * momentoPeche;
    }

    private void OnDestroy()
    {
        foreach (ProxectilCamello p in proxectis) if (p != null) Destroy(p.gameObject);
        proxectis.Clear();
    }

    // Lanza unha chuta coa carga actual (tamén desde probas)
    public void Lanzar()
    {
        Cargando = false;
        SonsXeringas.CargaParar();
        XogoXeringas xogo = XogoXeringas.Instance;
        if (ProxectilEnMan != null)
        {
            ProxectilCamello prox = ProxectilEnMan;
            proxectis.RemoveAt(0);
            Vector3 orixeP, velP;
            Traxectoria(out orixeP, out velP, AlcanceProxectil(prox));
            prox.LanzarDeVolta(orixeP, velP, gravidadeLanzamento);
            SonsXeringas.Tocar(SomXer.LanzarSoltar);
            carga = 0f;
            tLanzado = 0f;
            Lanzadas++;
            proxectis.RemoveAll(p => p == null);
            if (proxectis.Count > 0) proxectis[0].gameObject.SetActive(true);
            else if (Chutas > 0)
            {
                if (EnMan != null) EnMan.gameObject.SetActive(true);
                else if (xogo != null && xogo.xerador != null) EnMan = xogo.xerador.NovaNaMan(this);
            }
            return;
        }
        if (Chutas <= 0) return;
        Xeringa x = EnMan;
        if (x == null && xogo != null && xogo.xerador != null) x = xogo.xerador.NovaNaMan(this);
        EnMan = null;
        Chutas--;
        if (x != null)
        {
            Vector3 orixe, vel0;
            Traxectoria(out orixe, out vel0);
            x.Lanzar(orixe, vel0, gravidadeLanzamento);
            SonsXeringas.Tocar(SomXer.LanzarSoltar);
        }
        carga = 0f;
        tLanzado = 0f;
        Lanzadas++;
        if (Chutas > 0 && xogo != null && xogo.xerador != null) EnMan = xogo.xerador.NovaNaMan(this);
    }

    // O patinete pesa moito: distancia (no chan) de 1,8 m sen carga a 4,8 m ao 94 %, sen chegar nunca
    // ao camello; só coa carga a tope (>= 95 %) chega xusto aos pés do camello esperto (máx. 6,2 m).
    public const float PatineteAlcanceMin = 1.8f;
    public const float PatineteAlcanceParcial = 4.8f;
    public const float PatineteAlcanceTope = 6.2f;
    public const float PatineteCargaTope = 0.95f;

    private float AlcanceProxectil(ProxectilCamello prox)
    {
        if (prox == null || prox.TipoActual != ProxectilCamello.Tipo.Patinete) return -1f;
        float k = Carga01;
        if (k < PatineteCargaTope)
            return Mathf.Lerp(PatineteAlcanceMin, PatineteAlcanceParcial, Mathf.Clamp01(k / 0.94f));
        float alc = PatineteAlcanceTope;
        XogoXeringas xogo = XogoXeringas.Instance;
        CamelloXeringas c = xogo != null ? xogo.CamelloActual : null;
        if (c != null && c.gameObject.activeInHierarchy)
        {
            float dz = c.transform.position.z - Z;
            if (dz > 0.5f) alc = Mathf.Min(dz, PatineteAlcanceTope);
        }
        return alc;
    }

    // alcanceChan > 0: velocidade exacta para caer no chan (chanLanzamento) a esa distancia en Z
    private void Traxectoria(out Vector3 orixe, out Vector3 vel0, float alcanceChan = -1f)
    {
        float th = anguloLanzamento * Mathf.Deg2Rad;
        orixe = puno != null ? puno.position : transform.position + Vector3.up;
        float v;
        if (alcanceChan > 0f)
        {
            float dy = Mathf.Max(0f, orixe.y - chanLanzamento);
            float c = Mathf.Cos(th);
            float den = 2f * c * c * (alcanceChan * Mathf.Tan(th) + dy);
            v = Mathf.Sqrt(gravidadeLanzamento * alcanceChan * alcanceChan / Mathf.Max(0.01f, den));
        }
        else v = Mathf.Sqrt(AlcanceActual * gravidadeLanzamento / Mathf.Max(0.05f, Mathf.Sin(2f * th)));
        vel0 = new Vector3(0f, Mathf.Sin(th), Mathf.Cos(th)) * v;
    }

    // Punto de mira: onde vai a chuta coa carga actual. Se hai un camello esperto diante ao seu alcance,
    // o punto onde a parábola cruza o plano do camello (e se lle daría); se non, onde cae no chan.
    public bool PuntoMira(out Vector3 punto, out bool daAoCamello)
    {
        Traxectoria(out Vector3 o, out Vector3 v0, AlcanceProxectil(ProxectilEnMan));
        float g = gravidadeLanzamento;
        float dy = o.y - chanLanzamento;
        float tChan = (v0.y + Mathf.Sqrt(Mathf.Max(0f, v0.y * v0.y + 2f * g * dy))) / g;
        float tFin = tChan;
        daAoCamello = false;
        XogoXeringas xogo = XogoXeringas.Instance;
        CamelloXeringas c = xogo != null ? xogo.CamelloActual : null;
        if (c != null && c.Esperto && v0.z > 0.01f)
        {
            float tc = (c.transform.position.z - o.z) / v0.z;
            if (tc > 0f && tc < tChan)
            {
                tFin = tc;
                Vector3 pc = o + v0 * tc + Vector3.down * (0.5f * g * tc * tc);
                Vector3 b = c.transform.position;
                daAoCamello = Mathf.Abs(pc.x - b.x) < c.radioCorpo && pc.y > b.y - 0.05f && pc.y < b.y + c.altoCorpo;
            }
        }
        punto = o + v0 * tFin + Vector3.down * (0.5f * g * tFin * tFin);
        return true;
    }

    // Para probas: lanzar cunha carga concreta (0-1)
    public void LanzarCon(float carga01)
    {
        carga = Mathf.Clamp01(carga01) * cargaMax;
        Lanzar();
    }

    // Lanza o xesto de roubar (tamén desde Pipeline / probas)
    public void Roubar()
    {
        tRoubo = 0f;
        SonsXeringas.Tocar(SomXer.RouboCarteira);
    }

    // Para probas: pon o xesto nun instante concreto (0-1) e conxélao alí mentres dure a proba
    public void PorRoubo01(float u) { tRoubo = Mathf.Clamp01(u) * duracionRoubo; }

    public bool PulsouColler()
    {
        if (accionSimulada && !accionSimuladaPrevia) return true;
        if (ControisTactilesXeringas.CollerPulsado) return true;
        Keyboard k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) return true;
        foreach (Gamepad g in Gamepad.all)
            if (g.buttonSouth.wasPressedThisFrame) return true;
        return false;
    }

    // Backspace que saíu da pausa: non lanza ata que se solte
    private static bool ignorarBackspace;
    public static void IgnorarBackspaceAtaSoltar() { ignorarBackspace = true; }
    private static bool BackspaceLanzar(Keyboard k, bool mantido)
    {
        if (k == null) { ignorarBackspace = false; return false; }
        if (ignorarBackspace)
        {
            if (k.backspaceKey.isPressed || k.backspaceKey.wasPressedThisFrame) return false;
            ignorarBackspace = false;
        }
        return mantido ? k.backspaceKey.isPressed : k.backspaceKey.wasPressedThisFrame;
    }

    public bool PulsouLanzar()
    {
        if (lanzarSimulado && !lanzarSimuladoPrevio) return true;
        if (ControisTactilesXeringas.LanzarPulsado) return true;
        Keyboard k = Keyboard.current;
        if (k != null && k.spaceKey.wasPressedThisFrame) return true;
        if (BackspaceLanzar(k, false)) return true;
        foreach (Gamepad g in Gamepad.all)
            if (g.rightTrigger.wasPressedThisFrame) return true;
        return false;
    }

    public bool MantenLanzar()
    {
        if (lanzarSimulado) return true;
        if (ControisTactilesXeringas.LanzarMantido) return true;
        Keyboard k = Keyboard.current;
        if (k != null && k.spaceKey.isPressed) return true;
        if (BackspaceLanzar(k, true)) return true;
        foreach (Gamepad g in Gamepad.all)
            if (g.rightTrigger.isPressed) return true;
        return false;
    }

    public float LerEixo()
    {
        float x = eixoSimuladoX;
        if (ControisTactilesXeringas.Activo) x += ControisTactilesXeringas.EixoX;
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        }
        foreach (Gamepad g in Gamepad.all)
        {
            float s = g.leftStick.ReadValue().x;
            if (Mathf.Abs(s) > zonaMorta) x += Mathf.Sign(s) * Mathf.InverseLerp(zonaMorta, 1f, Mathf.Abs(s));
            x += g.dpad.ReadValue().x;
        }
        return Mathf.Clamp(x, -1f, 1f);
    }

    // --- Foto do estado (repeticións)
    public void FotoEscribir(BufXer w)
    {
        w.WV(transform.position); w.WV(xogador != null ? xogador.position : Vector3.zero);
        w.WF(vel); w.WF(velY); w.WBool(pasoActivo); w.WF(pasoZ0); w.WF(pasoZ1); w.WF(pasoT); w.WF(pasoDur); w.WF(pasoXMax);
        w.WF(tRoubo); w.WF(tColler); w.WF(carga); w.WBool(Cargando); w.WF(tLanzado);
        w.WI(Chutas); w.WI(Collidas); w.WI(Lanzadas); w.WF(ultimoPicotazo); w.WF(tempoSacudida);
    }

    public void FotoLer(BufXer r, bool aplicar)
    {
        Vector3 p = r.RV(), xp = r.RV();
        float v = r.RF(), vy = r.RF(); bool pa = r.RBool(); float z0 = r.RF(), z1 = r.RF(), pt = r.RF(), pd = r.RF(), pxm = r.RF();
        float tr = r.RF(), tc = r.RF(), ca = r.RF(); bool cg = r.RBool(); float tl = r.RF();
        int ch = r.RI(), co = r.RI(), la = r.RI(); float up = r.RF(), ts = r.RF();
        if (!aplicar) return;
        if (xogador != null) xogador.position = xp;
        transform.position = p;
        vel = v; velY = vy; pasoActivo = pa; pasoZ0 = z0; pasoZ1 = z1; pasoT = pt; pasoDur = pd; pasoXMax = pxm;
        tRoubo = tr; tColler = tc; carga = ca; Cargando = cg; tLanzado = tl;
        Chutas = ch; Collidas = co; Lanzadas = la; ultimoPicotazo = up; tempoSacudida = ts;
    }

    // Disparo dun camello: sacudida forte
    public void RecibirDisparo()
    {
        SonsXeringas.Tocar(SomXer.ImpactoCarne, 0.65f);
        SonsXeringas.Tocar(SomXer.GemidoXogador, 0.9f);
        tempoSacudida = 0.35f;
    }

    // ¿O segmento [a, b] de radio r toca o brazo?
    public bool Colide(Vector3 a, Vector3 b, float r)
    {
        if (codo != null && pulso != null && DistSegSeg(a, b, codo.position, pulso.position) < r + radioAntebrazo) return true;
        if (puno != null && DistPuntoSeg(puno.position, a, b) < r + radioPuno) return true;
        if (codo != null && ombro != null && DistSegSeg(a, b, codo.position, ombro.position) < r + radioBrazo) return true;
        return false;
    }

    // Devolve true se o picotazo conta (fóra da invulnerabilidade)
    public bool RecibirPicotazo(Xeringa xeringa, bool forzarPunoActivo = false)
    {
        float agora = XogoXeringas.Instance != null ? XogoXeringas.Instance.TempoXogo : Time.time;
        if (!forzarPunoActivo && agora - ultimoPicotazo < invulnerable) return false;
        ultimoPicotazo = agora;
        tempoSacudida = 0.35f;
        Vector3 punto = puntoInxeccion != null ? puntoInxeccion.position : transform.position;
        SonsXeringas.Tocar(SomXer.ImpactoCarne);
        SonsXeringas.Tocar(SomXer.GemidoXogador, 0.8f);
        SonsXeringas.TocarRetraso(SomXer.Moedas, 0.25f);
        if (XogoXeringas.Instance != null) XogoXeringas.Instance.RexistrarPicotazo(punto, PunoActivo || forzarPunoActivo);
        if (xeringa == null && XogoXeringas.Instance != null && XogoXeringas.Instance.xerador != null)
        {
            // picotazo forzado (probas): crava unha xeringa igualmente para ver a animación
            XogoXeringas.Instance.xerador.CravarNova(this);
        }
        return true;
    }

    private static float DistPuntoSeg(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
        return Vector3.Distance(p, a + ab * t);
    }

    private static float DistSegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
        float s, t;
        if (a <= 1e-6f && e <= 1e-6f) return r.magnitude;
        if (a <= 1e-6f) { s = 0f; t = Mathf.Clamp01(f / e); }
        else
        {
            float c = Vector3.Dot(d1, r);
            if (e <= 1e-6f) { t = 0f; s = Mathf.Clamp01(-c / a); }
            else
            {
                float b = Vector3.Dot(d1, d2), den = a * e - b * b;
                s = den > 1e-6f ? Mathf.Clamp01((b * f - c * e) / den) : 0f;
                t = (b * s + f) / e;
                if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
            }
        }
        return Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        if (codo != null && pulso != null) { Gizmos.DrawWireSphere(codo.position, radioAntebrazo); Gizmos.DrawWireSphere(pulso.position, radioAntebrazo); Gizmos.DrawLine(codo.position, pulso.position); }
        if (puno != null) Gizmos.DrawWireSphere(puno.position, radioPuno);
        if (codo != null && ombro != null) Gizmos.DrawLine(codo.position, ombro.position);
    }
}

