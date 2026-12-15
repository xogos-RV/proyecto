using System.Collections.Generic;
using UnityEngine;

// PILOTO AUTOMÁTICO (só probas / gravación de vídeo). NON está na escena: GrabarPartidaXeringas
// engádeo en Play e desaparece ao saír. Xoga Xeringas só cos campos de entrada simulada do brazo
// (eixoSimuladoX, accionSimulada = coller, lanzarSimulado = lanzar), como faría unha persoa:
//  - colle xeringas á altura da man (varias seguidas) e deixa que unha pique para ver o resplandor;
//  - cando ten abondo chutas, aliña a man co camello, mantén a carga e solta cando o punto de mira se
//    pon vermello (dá);
//  - esquiva o disparo cando o camello avisa (láser que escintila);
//  - ao final, o paso automático leva á meta.
// Usa tempo de xogo (Time.deltaTime), así vai igual coa captura a frame rate constante.
[DefaultExecutionOrder(-1500)] // antes ca RepeticionXeringas (-1000), que mostra a entrada simulada
public class PilotoXeringas : MonoBehaviour
{
    public static bool Terminado;
    public static string Resultado = "";

    [Header("Piloto (só probas)")]
    [Tooltip("Segundos de xogo antes de pulsar empezar (para ver o texto de inicio)")]
    public float inicioEn = 2.0f;
    [Tooltip("Diñeiro co que empeza (céntimos); a meta esixe > 0")]
    public int dineiroInicialCents = 9000;
    [Tooltip("Chutas que xunta antes de lanzar a cada camello (por orde)")]
    public int[] chutasParaLanzar = { 4, 3, 3 };
    [Tooltip("Chutes normais (xeringa que se deixa picar) para ver o resplandor")]
    public int chutesNormais = 1;
    [Tooltip("Segundos de xogo que se segue gravando tras rematar")]
    public float colaFin = 4.5f;
    [Tooltip("Tempo máximo de xogo (s)")]
    public float maxSegundos = 300f;
    [Tooltip("Suavidade do seguimento lateral (s)")]
    public float suavizadoLateral = 0.16f;

    private XogoXeringas xogo;
    private BrazoXeringas brazo;
    private float t, tFin = -1f;
    private bool empezou;
    private float alvo, alvoSuave, vAlvo;
    private float offsetPuno = 0.2f;
    private int framesPulsar;
    private float proxPulsar;
    private readonly List<Xeringa> caendo = new List<Xeringa>();
    private float tBusca;
    private Xeringa ignorada;
    private float tIgnorada;
    private bool esquivando;
    private float desvioT, desvioX;
    private float alvoEsquiva, tEsquiva;
    private float tCarga = -1f, tPostLanzar;
    private float tEncontro;
    private int idxVisto = -1;
    private int picotazos0;
    private int log;
    private int impactos0;
    private float tLog;
    private static readonly System.Reflection.FieldInfo fObx = typeof(CamelloXeringas).GetField("obxectivo", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    private void L(string m) { if (!string.IsNullOrEmpty(LogRuta)) System.IO.File.AppendAllText(LogRuta, t.ToString("0.00") + " " + m + "\n"); }
    public static string LogRuta = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "xer", "piloto_log.txt");

    private void Start()
    {
        xogo = XogoXeringas.Instance;
        brazo = xogo != null ? xogo.brazo : null;
        Terminado = false;
        Resultado = "";
        if (xogo == null || brazo == null) { Terminado = true; Resultado = "sen XogoXeringas"; enabled = false; return; }
        ProgressService.AddMoneyCents(dineiroInicialCents - ProgressService.MoneyCents);
        xogo.demoraFin = 600f; // non sair á escena seguinte mentres se grava
        alvo = alvoSuave = brazo.X;
    }

    private void OnDisable()
    {
        if (brazo != null) { brazo.eixoSimuladoX = 0f; brazo.accionSimulada = false; brazo.lanzarSimulado = false; }
    }

    private void Update()
    {
        if (xogo == null || brazo == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        t += dt;
        if (!empezou)
        {
            if (t >= inicioEn) { empezou = true; picotazos0 = xogo.Picotazos; xogo.Empezar(); }
            return;
        }
        if (xogo.Rematado)
        {
            brazo.eixoSimuladoX = 0f; brazo.accionSimulada = false; brazo.lanzarSimulado = false;
            if (tFin < 0f) { tFin = t; Resultado = (xogo.Gañou ? "VITORIA" : "DERROTA " + xogo.MotivoFin) + " z=" + brazo.Z.ToString("0.0") + " cents=" + ProgressService.MoneyCents + " durmidos=" + xogo.Durmidos + " impactos=" + xogo.Impactos + " picotazos=" + xogo.Picotazos + " lanzadas=" + brazo.Lanzadas + " t=" + t.ToString("0.0"); }
            if (t - tFin >= colaFin) { Terminado = true; enabled = false; }
            return;
        }
        if (t > maxSegundos) { Resultado = "TEMPO MÁXIMO z=" + brazo.Z.ToString("0.0") + " durmidos=" + xogo.Durmidos; Terminado = true; enabled = false; return; }

        if (xogo.Impactos != impactos0) { impactos0 = xogo.Impactos; string es = ""; foreach (CamelloXeringas k in CamelloXeringas.Todos) if (k != null && k.gameObject.activeSelf) es += k.EstadoActual + " "; L("IMPACTO x=" + brazo.X.ToString("0.00") + " esq=" + esquivando + " desvio=" + desvioT.ToString("0.0") + " carga=" + tCarga.ToString("0.0") + " est=" + es + "alvoEsq=" + alvoEsquiva.ToString("0.00")); }
        if (!brazo.Roubando) offsetPuno = brazo.puno.position.x - brazo.X;
        if (tBusca <= 0f) { Buscar(); tBusca = 0.07f; } else tBusca -= dt;
        tIgnorada -= dt;

        CamelloXeringas c = xogo.CamelloActual;
        if (xogo.IndiceCamello != idxVisto) { idxVisto = xogo.IndiceCamello; tEncontro = 0f; }
        tEncontro += dt;

        bool movido = false;
        float eixoDirecto = float.NaN;

        // --- esquivar disparo (o camello avisa co láser que escintila)
        bool aviso = false;
        foreach (CamelloXeringas k in CamelloXeringas.Todos)
            if (k != null && k.gameObject.activeSelf && (k.EstadoActual == CamelloXeringas.Estado.Aviso)) aviso = true;
        if (c == null) aviso = false;
        if (aviso && !esquivando)
        {
            esquivando = true;
            tEsquiva = 0f;
            // punto onde o láser quedou fixado (campo privado do camello): hai que acabar a >0.9 m del
            float obx = brazo.X;
            foreach (CamelloXeringas k in CamelloXeringas.Todos)
                if (k != null && k.gameObject.activeSelf && k.EstadoActual == CamelloXeringas.Estado.Aviso && fObx != null) obx = ((Vector3)fObx.GetValue(k)).x;
            float lado = brazo.X >= obx ? 1f : -1f;
            float cand = obx + lado * 1.25f;
            if (Mathf.Abs(cand) > brazo.limiteX - 0.4f || (brazo.pasillo != null && brazo.pasillo.Bloquea(cand, brazo.Z))) { lado = -lado; cand = obx + lado * 1.25f; }
            alvoEsquiva = Mathf.Clamp(cand, -brazo.limiteX + 0.4f, brazo.limiteX - 0.4f);
            L("OBX " + obx.ToString("0.00"));
            L("ESQUIVA x=" + brazo.X.ToString("0.00") + " -> " + alvoEsquiva.ToString("0.00"));
        }
        if (esquivando)
        {
            tEsquiva += dt;
            eixoDirecto = Mathf.Clamp((alvoEsquiva - brazo.X) * 8f, -1f, 1f);
            movido = true;
            if (tEsquiva > 0.95f && !aviso) { esquivando = false; alvoSuave = alvo = brazo.X; vAlvo = 0f; }
        }

        if (desvioT > 0f && !esquivando)
        {
            desvioT -= dt;
            eixoDirecto = Mathf.Clamp((desvioX - brazo.X) * 8f, -1f, 1f);
            if (desvioT <= 0f) { alvoSuave = alvo = brazo.X; vAlvo = 0f; }
        }

        tLog -= dt;
        if (tLog <= 0f && c != null) { tLog = 0.5f; L("idx=" + xogo.IndiceCamello + " " + c.EstadoActual + " X=" + brazo.X.ToString("0.00") + " cx=" + c.PosicionDestino.x.ToString("0.00") + " chutas=" + brazo.Chutas + " ent=" + c.Entrando + " paso=" + brazo.EnPaso + " esq=" + esquivando + " carga=" + tCarga.ToString("0.0") + " z=" + brazo.Z.ToString("0.0")); }

        // --- modo: xuntar chutas ou lanzar
        int idx = Mathf.Clamp(xogo.IndiceCamello, 0, chutasParaLanzar.Length - 1);
        int precisas = chutasParaLanzar.Length > 0 ? chutasParaLanzar[idx] : 1;
        bool camelloListo = c != null && c.gameObject.activeSelf && c.Esperto && !c.Entrando && !brazo.EnPaso;
        if (camelloListo && tEncontro > 25f) precisas = 1;
        bool lanzando = camelloListo && brazo.Chutas >= Mathf.Min(precisas, brazo.maxChutas) && tPostLanzar <= 0f;
        tPostLanzar -= dt;
        if (lanzando) desvioT = 0f; // mentres apunta non esquiva xeringas (so o disparo)

        if (lanzando && !esquivando)
        {
            float erro = c.PosicionDestino.x - brazo.puno.position.x;
            alvo = brazo.X + erro;
            alvo = Mathf.Clamp(alvo, -brazo.limiteX + 0.3f, brazo.limiteX - 0.3f);
            bool aliñado = Mathf.Abs(erro) < 0.3f; // segue aliñando mentres carga
            if (tCarga < 0f && aliñado && !brazo.Roubando) { tCarga = 0f; brazo.lanzarSimulado = true; }
            if (tCarga >= 0f)
            {
                tCarga += dt;
                bool da = false;
                brazo.PuntoMira(out Vector3 pm, out da);
                if ((da && brazo.Carga01 > 0.02f && tCarga > 0.18f) || tCarga > 1.3f)
                {
                    brazo.lanzarSimulado = false;
                    tCarga = -1f;
                    tPostLanzar = 0.9f;
                }
            }
        }
        else if (tCarga >= 0f && !lanzando)
        {
            brazo.lanzarSimulado = false; tCarga = -1f;
        }

        // --- coller (sempre, oportunista) e posicionarse baixo a seguinte xeringa
        bool ciclo = brazo.Chutas < Mathf.Min(brazo.maxChutas, precisas + 1);
        Xeringa obxectivo = null;
        float dyMin = float.MaxValue;
        foreach (Xeringa s in caendo)
        {
            if (s == null || s.EstadoActual != Xeringa.Estado.Caendo) continue;
            float dy = s.transform.position.y - brazo.puno.position.y;
            float dx = s.transform.position.x - brazo.puno.position.x;
            if (dy < -0.3f || dy > 3.2f || Mathf.Abs(dx) > 1.6f) continue;
            if (dy < dyMin) { dyMin = dy; obxectivo = s; }
        }
        if (obxectivo != null)
        {
            float dy = obxectivo.transform.position.y - brazo.puno.position.y;
            float dx = obxectivo.transform.position.x - brazo.puno.position.x;
            bool deixar = obxectivo == ignorada && tIgnorada > 0f;
            if (!deixar && chutesNormais > 0 && brazo.Chutas >= 1 && ciclo && Mathf.Abs(dx) < 0.25f && dy < 1.2f && !lanzando && tEncontro > 0.5f)
            {
                chutesNormais--; ignorada = obxectivo; tIgnorada = 3f; deixar = true;
            }
            if (!lanzando && !esquivando && !deixar && ciclo)
            {
                alvo = brazo.X + dx; // ponse debaixo
                alvo = Mathf.Clamp(alvo, -brazo.limiteX + 0.3f, brazo.limiteX - 0.3f);
            }
            else if (!esquivando && !deixar && !ciclo && !lanzando && tCarga < 0f && desvioT <= 0f && Mathf.Abs(dx) < 0.55f && dy < 2.4f && dy > 0f)
            {
                float lado = (dx > 0f ? -1f : 1f);
                float cand = brazo.X + lado * 0.95f;
                if (Mathf.Abs(cand) > brazo.limiteX - 0.4f || (brazo.pasillo != null && brazo.pasillo.Bloquea(cand, brazo.Z))) { lado = -lado; cand = brazo.X + lado * 0.95f; }
                desvioX = Mathf.Clamp(cand, -brazo.limiteX + 0.4f, brazo.limiteX - 0.4f);
                desvioT = 0.6f;
            }
            if (!deixar && ciclo && !brazo.Roubando && proxPulsar <= 0f && dy > -0.12f && dy < 0.24f && Mathf.Abs(dx) < 0.22f)
            {
                framesPulsar = 3; proxPulsar = 0.35f;
            }
        }
        proxPulsar -= dt;
        brazo.accionSimulada = framesPulsar > 0;
        if (framesPulsar > 0) framesPulsar--;

        // --- tras o último camello: ir á esquerda, onde está a luz (e fóra da liña das columnas)
        if (c == null && !esquivando) alvo = Mathf.Max(-brazo.limiteX + 0.4f, -2.3f);

        // --- control lateral suave
        if (float.IsNaN(eixoDirecto))
        {
            alvoSuave = Mathf.SmoothDamp(alvoSuave, alvo, ref vAlvo, suavizadoLateral, 3.4f, dt);
            float e = (alvoSuave - brazo.X) * 5f;
            if (Mathf.Abs(alvoSuave - brazo.X) < 0.015f) e = 0f;
            brazo.eixoSimuladoX = Mathf.Clamp(e, -1f, 1f);
        }
        else
        {
            brazo.eixoSimuladoX = eixoDirecto;
            alvoSuave = brazo.X; vAlvo = 0f;
        }
    }

    private void Buscar()
    {
        caendo.Clear();
        foreach (Xeringa s in Object.FindObjectsByType<Xeringa>(FindObjectsSortMode.None))
            if (s.EstadoActual == Xeringa.Estado.Caendo) caendo.Add(s);
    }
}




