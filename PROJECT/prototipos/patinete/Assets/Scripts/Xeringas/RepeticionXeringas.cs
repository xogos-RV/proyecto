using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Entrada do xogo das xeringas nun frame (mostrada dos dispositivos ou lida dunha repetición).
// O brazo e XogoXeringas len de aquí cando Activa = true.
public static class EntradaXeringas
{
    public static bool Activa;
    public static sbyte Eixo;
    public static bool Coller, LanzarPulsado, LanzarMantido, Inicio;
    public static float EixoF => Eixo / 127f;
    // Aspecto da cámara para o xerador (0 = o da cámara). Na repetición, o gravado.
    public static float Aspecto;
}

// RNG propio (xorshift32) para que a partida se poida repetir: semente gardada na repetición
public static class RNGXeringas
{
    public static uint estado = 2463534242u;
    public static void Sementar(uint s) { estado = s == 0u ? 1u : s; }
    private static uint Seguinte() { uint x = estado; x ^= x << 13; x ^= x >> 17; x ^= x << 5; estado = x; return x; }
    public static float Value => (Seguinte() & 0xFFFFFFu) / 16777216f;
    public static float Range(float a, float b) => a + (b - a) * Value;
}

// Buffer binario sen asignacións (little endian)
public sealed class BufXer
{
    public byte[] b;
    public int p;
    public BufXer(int cap) { b = new byte[cap]; }
    public BufXer(byte[] datos) { b = datos; }
    public bool Cabe(int n) => p + n <= b.Length;
    public void WB(byte v) { b[p++] = v; }
    public void WBool(bool v) { b[p++] = v ? (byte)1 : (byte)0; }
    public void WS(int v) { b[p++] = (byte)v; b[p++] = (byte)(v >> 8); }
    public void WI(int v) { b[p++] = (byte)v; b[p++] = (byte)(v >> 8); b[p++] = (byte)(v >> 16); b[p++] = (byte)(v >> 24); }
    public void WL(long v) { WI((int)v); WI((int)(v >> 32)); }
    public void WF(float v) { WI(BitConverter.SingleToInt32Bits(v)); }
    public void WV(Vector3 v) { WF(v.x); WF(v.y); WF(v.z); }
    public void WQ(Quaternion q) { WF(q.x); WF(q.y); WF(q.z); WF(q.w); }
    public byte RB() => b[p++];
    public bool RBool() => b[p++] != 0;
    public int RS() { int v = b[p] | (b[p + 1] << 8); p += 2; return v; }
    public int RI() { int v = b[p] | (b[p + 1] << 8) | (b[p + 2] << 16) | (b[p + 3] << 24); p += 4; return v; }
    public long RL() { long lo = (uint)RI(); long hi = RI(); return lo | (hi << 32); }
    public float RF() => BitConverter.Int32BitsToSingle(RI());
    public Vector3 RV() { float x = RF(), y = RF(), z = RF(); return new Vector3(x, y, z); }
    public Quaternion RQ() { float x = RF(), y = RF(), z = RF(), w = RF(); return new Quaternion(x, y, z, w); }
}

// Repeticións de Xeringas (híbrido): grava a ENTRADA de cada frame (1 byte de botóns + eixo só se cambia +
// dt) e cada "intervaloFoto" segundos unha FOTO do estado. Ao reproducir re-simúlase coa entrada e o dt
// gravados (Time.captureDeltaTime) e en cada foto corríxese a deriva (snap).
// Ficheiros: Application.persistentDataPath/repeticions/*.xrep; gárdanse as "maxRepeticions" mellores
// (vitoria > máis diñeiro ao final > menos tempo).
[DefaultExecutionOrder(-1000)]
public class RepeticionXeringas : MonoBehaviour
{
    public const ushort Version = 1;
    public const int TamCabeceira = 48;
    private const byte F_COLLER = 1, F_LANZAR_P = 2, F_LANZAR_M = 4, F_EIXO = 16, F_FOTO = 64, F_DT_REP = 128;

    public static RepeticionXeringas Instance { get; private set; }
    // Ficheiro a reproducir na seguinte carga de Xeringas (o pon o attract mode ou Reproducir)
    public static string Pendente;
    public static bool PendenteAtraccion;
    public static bool EnRepeticion => Instance != null && Instance.reproducindo;
    // Mentres se reproduce non se garda o progreso (o diñeiro da repetición non é o do xogador)
    public static bool BloquearGardado { get => bloqueoRep || ArcadeXeringas.PartidaArcade; private set => bloqueoRep = value; }
    private static bool bloqueoRep;
    public static string UltimoInforme = "";
    public static string UltimoGardado = "";

    [Header("Gravación")]
    [Tooltip("Gravar as partidas e gardar as mellores")]
    public bool gravar = true;
    [Tooltip("Segundos (de xogo) entre fotos do estado")]
    [Min(0.1f)] public float intervaloFoto = 1f;
    [Tooltip("Cantas repeticións se gardan (as mellores)")]
    [Min(1)] public int maxRepeticions = 3;
    [Tooltip("Buffer preasignado (KB). Se se enche, esa partida non se garda")]
    [Min(64)] public int bufferKB = 1024;
    [Tooltip("Subcarpeta de Application.persistentDataPath")]
    public string carpeta = "repeticions";

    [Header("Reprodución")]
    [Tooltip("Corrixir a deriva en cada foto (snap ao estado gravado)")]
    public bool corrixirDeriva = true;
    [Tooltip("Segundos (reais) antes de empezar a reproducir (pantalla de carga)")]
    [Min(0f)] public float esperaInicio = 2.5f;
    [Tooltip("Segundos tras acabar os datos (sen fin de partida) antes de volver ao menú")]
    [Min(0f)] public float esperaFin = 2f;
    [Tooltip("Texto do indicador")]
    public string textoIndicador = "REPETICIÓN";

    // estatísticas (probas)
    public int FramesGravados => frames;
    public int BytesGravados => buf != null ? buf.p : 0;
    public float DerivaMaxBrazo { get; private set; }
    public float DerivaMaxXeringa { get; private set; }
    public int DineiroDistinto { get; private set; }
    public int XeringasDistintas { get; private set; }
    public int DtDistintos { get; private set; }
    public int FotosLidas { get; private set; }
    public int FrameRepeticion => frameRep;
    public bool Reproducindo => reproducindo;
    public bool Gravando => gravando;

    private XogoXeringas xogo;
    private BufXer buf;
    private bool gravando, rematadoGravacion, desbordado;
    private float acumFoto;
    private int frames;
    private uint semente;
    private int dineiroInicio;
    private float aspecto;
    private sbyte eixoPrev;
    private float dtPrev = -1f;

    private bool reproducindo, arrancou, primeiro, rematouDatos, informado, saindo;
    private BufXer rep;
    private int lonxDatos, framesTotal, dineiroFinRep, dineiroOrixinal, frameRep;
    private bool ganouRep; private byte motivoRep; private float tempoRep;
    private byte flagsSeg; private float dtSeg; private bool haiSeg; private bool fotoNesteFrame;
    private float tEspera, tFin, tArranque;
    private GameObject indicador;

    private void Awake()
    {
        Instance = this;
        xogo = GetComponent<XogoXeringas>();
        if (xogo == null) xogo = XogoXeringas.Instance;
        EntradaXeringas.Activa = true;
        EntradaXeringas.Aspecto = 0f;
        if (GetComponent<RepeticionXeringasFin>() == null) gameObject.AddComponent<RepeticionXeringasFin>();

        string p = Pendente;
        Pendente = null;
        PendenteAtraccion = false;
        if (!string.IsNullOrEmpty(p) && CargarRepeticion(p))
        {
            reproducindo = true;
            BloquearGardado = true;
            SceneController.PausaBloqueada = true;
            dineiroOrixinal = ProgressService.MoneyCents;
            if (dineiroInicio != dineiroOrixinal) ProgressService.AddMoneyCents(dineiroInicio - dineiroOrixinal);
            RNGXeringas.Sementar(semente);
            EntradaXeringas.Aspecto = aspecto;
            if (xogo != null && xogo.camaraLibre != null) xogo.camaraLibre.enabled = false;
            CrearIndicador();
        }
        else
        {
            semente = (uint)(DateTime.Now.Ticks ^ (DateTime.Now.Ticks >> 32)) | 1u;
            RNGXeringas.Sementar(semente);
            if (gravar) buf = new BufXer(bufferKB * 1024);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (reproducindo) RestaurarTrasRepeticion();
        EntradaXeringas.Activa = false;
        EntradaXeringas.Aspecto = 0f;
    }

    private void RestaurarTrasRepeticion()
    {
        Time.captureDeltaTime = 0f;
        if (bloqueoRep)
        {
            int d = dineiroOrixinal - ProgressService.MoneyCents;
            if (d != 0) ProgressService.AddMoneyCents(d);
            BloquearGardado = false;
        }
        SceneController.PausaBloqueada = false;
    }

    // ---------------- Update (antes ca o resto): entrada do frame
    private void Update()
    {
        if (xogo == null) return;
        if (!reproducindo)
        {
            BrazoXeringas b = xogo.brazo;
            float ex = b != null ? b.LerEixo() : 0f;
            EntradaXeringas.Eixo = (sbyte)Mathf.RoundToInt(Mathf.Clamp(ex, -1f, 1f) * 127f);
            EntradaXeringas.Coller = b != null && b.PulsouColler();
            EntradaXeringas.LanzarPulsado = b != null && b.PulsouLanzar();
            EntradaXeringas.LanzarMantido = b != null && b.MantenLanzar();
            EntradaXeringas.Inicio = XogoXeringas.PulsouAccion() || (ArcadeXeringas.PartidaArcade && Time.timeSinceLevelLoad > ArcadeXeringas.EsperaInicioXogo);
            if (!xogo.Empezado)
            {
                dineiroInicio = ProgressService.MoneyCents;
                aspecto = xogo.xerador != null && xogo.xerador.camara != null ? xogo.xerador.camara.aspect : 0f;
            }
            return;
        }

        // reprodución
        EntradaXeringas.Inicio = false;
        if (arrancou && haiSeg && !rematouDatos)
        {
            if (primeiro) { primeiro = false; xogo.Empezar(); }
            EntradaXeringas.Coller = (flagsSeg & F_COLLER) != 0;
            EntradaXeringas.LanzarPulsado = (flagsSeg & F_LANZAR_P) != 0;
            EntradaXeringas.LanzarMantido = (flagsSeg & F_LANZAR_M) != 0;
            if (Mathf.Abs(Time.deltaTime - dtSeg) > 1e-5f) DtDistintos++;
            fotoNesteFrame = (flagsSeg & F_FOTO) != 0;
            haiSeg = false;
            frameRep++;
        }
        else
        {
            EntradaXeringas.Coller = EntradaXeringas.LanzarPulsado = EntradaXeringas.LanzarMantido = false;
            EntradaXeringas.Eixo = 0;
        }
        if (arrancou && Time.unscaledTime - tArranque > 0.5f && CalquerBotón()) Sair(true);
    }

    private static bool CalquerBotón()
    {
        if (ControisTactilesXeringas.Activo && ControisTactilesXeringas.TocouPantalla()) return true;
        Keyboard k = Keyboard.current;
        if (k != null && k.anyKey.wasPressedThisFrame) return true;
        Mouse m = Mouse.current;
        if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)
            && !BotonMuteXeringas.PuntoSobreBoton(m.position.ReadValue())) return true;
        foreach (Gamepad g in Gamepad.all)
        {
            if (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame
                || g.startButton.wasPressedThisFrame || g.selectButton.wasPressedThisFrame || g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame
                || g.leftTrigger.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame) return true;
        }
        return false;
    }

    // ---------------- LateUpdate (despois do resto): gravar o frame / aplicar a foto
    internal void FinFrame()
    {
        if (xogo == null) return;
        if (reproducindo) { FinFrameRepeticion(); return; }
        if (buf == null || rematadoGravacion) return;

        if (!gravando)
        {
            if (!xogo.Empezado) return;
            gravando = true;
            buf.p = TamCabeceira;
            frames = 0; acumFoto = 0f; eixoPrev = 0; dtPrev = -1f;
        }

        float dt = Time.deltaTime;
        if ((dt > 0f && !xogo.PausaPercorrido) || xogo.Rematado)
        {
            if (!buf.Cabe(8192)) { desbordado = true; gravando = false; rematadoGravacion = true; Debug.LogWarning("[Repeticion] buffer cheo: esta partida non se garda"); return; }
            byte f = 0;
            if (EntradaXeringas.Coller) f |= F_COLLER;
            if (EntradaXeringas.LanzarPulsado) f |= F_LANZAR_P;
            if (EntradaXeringas.LanzarMantido) f |= F_LANZAR_M;
            bool eixoCambia = EntradaXeringas.Eixo != eixoPrev;
            if (eixoCambia) f |= F_EIXO;
            bool dtRep = dt == dtPrev;
            if (dtRep) f |= F_DT_REP;
            acumFoto += dt;
            bool foto = acumFoto >= intervaloFoto;
            if (foto) { f |= F_FOTO; acumFoto -= intervaloFoto; }
            buf.WB(f);
            if (eixoCambia) { buf.WB((byte)EntradaXeringas.Eixo); eixoPrev = EntradaXeringas.Eixo; }
            if (!dtRep) { buf.WF(dt); dtPrev = dt; }
            if (foto) EscribirFoto(buf);
            frames++;
        }

        if (xogo.Rematado)
        {
            gravando = false;
            rematadoGravacion = true;
            if (!desbordado) Finalizar();
        }
    }

    private void EscribirFoto(BufXer w)
    {
        int posLen = w.p; w.WS(0);
        xogo.brazo.FotoEscribir(w);
        xogo.FotoEscribir(w);
        if (xogo.efecto != null) { w.WB(1); xogo.efecto.FotoEscribir(w); } else w.WB(0);
        int nc = xogo.camellos != null ? xogo.camellos.Length : 0;
        w.WB((byte)nc);
        for (int i = 0; i < nc; i++) xogo.camellos[i].FotoEscribir(w);
        xogo.xerador.FotoEscribir(w);
        int len = w.p - posLen - 2;
        w.b[posLen] = (byte)len; w.b[posLen + 1] = (byte)(len >> 8);
    }

    private void LerFoto(BufXer r)
    {
        int len = r.RS(); int ini = r.p;
        FotosLidas++;
        bool ap = corrixirDeriva;
        // deriva do brazo (antes de corrixir)
        Vector3 pb = r.RV(); r.p = ini;
        float d = Vector3.Distance(pb, xogo.brazo.transform.position);
        if (d > DerivaMaxBrazo) DerivaMaxBrazo = d;
        xogo.brazo.FotoLer(r, ap);
        int dm = xogo.FotoLer(r, ap);
        if (dm != 0) DineiroDistinto++;
        if (r.RB() != 0 && xogo.efecto != null) xogo.efecto.FotoLer(r, ap);
        int nc = r.RB();
        for (int i = 0; i < nc; i++)
        {
            if (xogo.camellos != null && i < xogo.camellos.Length) xogo.camellos[i].FotoLer(r, ap);
        }
        float dx = xogo.xerador.FotoLer(r, ap, out int dist);
        XeringasDistintas += dist;
        if (dx > DerivaMaxXeringa) DerivaMaxXeringa = dx;
        r.p = ini + len;
    }

    private void FinFrameRepeticion()
    {
        if (saindo) return;
        if (!arrancou)
        {
            tEspera += Time.unscaledDeltaTime;
            if (tEspera >= (ArcadeXeringas.DemoArcade ? 0.6f : esperaInicio) && Time.timeScale > 0f)
            {
                LerSeguinte();
                if (haiSeg) { Time.captureDeltaTime = dtSeg; arrancou = true; primeiro = true; tArranque = Time.unscaledTime; }
                else Sair();
            }
            return;
        }
        if (fotoNesteFrame) { fotoNesteFrame = false; LerFoto(rep); }
        if (xogo.Rematado && !informado)
        {
            informado = true;
            UltimoInforme = string.Format("REP fin: ganou {0}/{1} motivo {2}/{3} diñeiro {4}/{5} frames {6}/{7} tempo {8:F2}/{9:F2} derivaBrazo {10:F5} derivaXeringa {11:F5} dineiroDistinto {12} xeringasDistintas {13} dtDistintos {14} fotos {15}",
                xogo.Gañou, ganouRep, (int)xogo.MotivoFin, motivoRep, ProgressService.MoneyCents, dineiroFinRep, frameRep, framesTotal, xogo.TempoXogo, tempoRep,
                DerivaMaxBrazo, DerivaMaxXeringa, DineiroDistinto, XeringasDistintas, DtDistintos, FotosLidas);
            Debug.Log("[Repeticion] " + UltimoInforme);
        }
        if (!rematouDatos)
        {
            LerSeguinte();
            if (haiSeg) Time.captureDeltaTime = dtSeg;
            else { rematouDatos = true; Time.captureDeltaTime = 0f; }
        }
        if (rematouDatos && !xogo.Rematado)
        {
            tFin += Time.unscaledDeltaTime;
            if (tFin > esperaFin) Sair();
        }
    }

    // Le a cabeceira do seguinte frame (botóns, eixo, dt); a foto, se a hai, lese despois dese frame
    private void LerSeguinte()
    {
        haiSeg = false;
        if (rep.p >= TamCabeceira + lonxDatos || frameRep >= framesTotal) return;
        flagsSeg = rep.RB();
        if ((flagsSeg & F_EIXO) != 0) EntradaXeringas.Eixo = (sbyte)rep.RB();
        if ((flagsSeg & F_DT_REP) == 0) dtSeg = rep.RF();
        haiSeg = true;
    }

    // Saír da repetición: volve ao menú (restaura o diñeiro do xogador)
    public void Sair(bool polaPulsacion = false)
    {
        if (saindo) return;
        saindo = true;
        RestaurarTrasRepeticion();
        if (ArcadeXeringas.DemoArcade) { ArcadeXeringas.VolverDaDemo(!polaPulsacion); return; }
        if (ArcadeXeringas.SesionArcade) { ArcadeXeringas.VolverAoTitulo(); return; }
        SceneController sc = FindAnyObjectByType<SceneController>();
        if (sc != null) sc.ReturnToMenu();
        else SceneManager.LoadScene("Main");
    }

    private void CrearIndicador()
    {
        indicador = new GameObject("IndicadorRepeticion");
        indicador.transform.SetParent(transform, false);
        Canvas c = indicador.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 400;
        CanvasScaler cs = indicador.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        GameObject tg = new GameObject("Texto");
        tg.transform.SetParent(indicador.transform, false);
        TextMeshProUGUI t = tg.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset fonte = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (fonte != null) t.font = fonte;
        t.text = textoIndicador;
        t.fontSize = 30;
        t.fontStyle = FontStyles.Bold;
        t.characterSpacing = 8f;
        t.color = new Color(1f, 1f, 1f, 0.75f);
        t.alignment = TextAlignmentOptions.Bottom;
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 24f);
        rt.sizeDelta = new Vector2(600f, 50f);
    }

    // ---------------- ficheiros
    public struct Info
    {
        public string ruta; public bool ganou; public byte motivo; public int dineiroFin; public float tempo; public int frames; public long ticks; public int bytes;
    }

    // Historia e arcade gardan as súas mellores por separado (top 3 de cada modo)
    public const string CarpetaArcade = "repeticions_arcade";
    private string CarpetaModo => ArcadeXeringas.PartidaArcade ? CarpetaArcade : carpeta;

    public static string Carpeta(string sub = "repeticions") => Path.Combine(Application.persistentDataPath, string.IsNullOrEmpty(sub) ? "repeticions" : sub);

    // Mellor primeiro: vitoria, máis diñeiro, menos tempo
    public static int Comparar(Info a, Info b)
    {
        if (a.ganou != b.ganou) return a.ganou ? -1 : 1;
        if (a.dineiroFin != b.dineiroFin) return b.dineiroFin.CompareTo(a.dineiroFin);
        if (a.tempo != b.tempo) return a.tempo.CompareTo(b.tempo);
        return b.ticks.CompareTo(a.ticks);
    }

    private static bool LerCabeceira(byte[] h, int n, out uint sem, out int dIni, out Info info, out float intervalo, out float asp, out int lonx)
    {
        info = default; sem = 0; dIni = 0; intervalo = 1f; asp = 0f; lonx = 0;
        if (n < TamCabeceira || h[0] != 'X' || h[1] != 'R' || h[2] != 'E' || h[3] != 'P') return false;
        BufXer r = new BufXer(h); r.p = 4;
        if (r.RS() != Version) return false;
        sem = (uint)r.RI(); dIni = r.RI();
        info.ganou = r.RB() != 0; info.motivo = r.RB();
        info.dineiroFin = r.RI(); info.tempo = r.RF(); info.frames = r.RI();
        intervalo = r.RF(); asp = r.RF(); info.ticks = r.RL(); lonx = r.RI();
        info.bytes = TamCabeceira + lonx;
        return true;
    }

    public static List<Info> Listar(string sub = "repeticions")
    {
        List<Info> l = new List<Info>();
        string dir = Carpeta(sub);
        if (!Directory.Exists(dir)) return l;
        byte[] h = new byte[TamCabeceira];
        foreach (string f in Directory.GetFiles(dir, "*.xrep"))
        {
            try
            {
                int n;
                using (FileStream fs = File.OpenRead(f)) n = fs.Read(h, 0, TamCabeceira);
                if (LerCabeceira(h, n, out _, out _, out Info i, out _, out _, out _)) { i.ruta = f; l.Add(i); }
            }
            catch (Exception e) { Debug.LogWarning("[Repeticion] " + f + ": " + e.Message); }
        }
        l.Sort(Comparar);
        return l;
    }

    public static string MellorRepeticion(string sub = "repeticions")
    {
        List<Info> l = Listar(sub);
        return l.Count > 0 ? l[0].ruta : null;
    }

    // Reproduce un ficheiro (ou a mellor) cargando a escena Xeringas
    public static bool Reproducir(string ruta = null, string escena = "Xeringas")
    {
        if (string.IsNullOrEmpty(ruta)) ruta = MellorRepeticion();
        if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta)) return false;
        Pendente = ruta;
        SceneController sc = FindAnyObjectByType<SceneController>();
        if (sc != null) sc.LoadGameScene(escena);
        else SceneManager.LoadScene(escena);
        return true;
    }

    private bool CargarRepeticion(string ruta)
    {
        try
        {
            byte[] d = File.ReadAllBytes(ruta);
            if (!LerCabeceira(d, d.Length, out semente, out dineiroInicio, out Info i, out float iv, out aspecto, out lonxDatos)) return false;
            if (TamCabeceira + lonxDatos > d.Length) return false;
            ganouRep = i.ganou; motivoRep = i.motivo; dineiroFinRep = i.dineiroFin; tempoRep = i.tempo; framesTotal = i.frames;
            intervaloFoto = iv;
            rep = new BufXer(d); rep.p = TamCabeceira;
            return true;
        }
        catch (Exception e) { Debug.LogWarning("[Repeticion] non se puido cargar " + ruta + ": " + e.Message); return false; }
    }

    private void Finalizar()
    {
        int lonx = buf.p - TamCabeceira;
        BufXer h = buf; int fin = buf.p; h.p = 0;
        h.WB((byte)'X'); h.WB((byte)'R'); h.WB((byte)'E'); h.WB((byte)'P');
        h.WS(Version); h.WI((int)semente); h.WI(dineiroInicio);
        h.WBool(xogo.Gañou); h.WB((byte)xogo.MotivoFin);
        h.WI(ProgressService.MoneyCents); h.WF(xogo.TempoXogo); h.WI(frames);
        h.WF(intervaloFoto); h.WF(aspecto); long ticks = DateTime.Now.Ticks; h.WL(ticks); h.WI(lonx);
        buf.p = fin;
        try
        {
            Info nova = new Info { ganou = xogo.Gañou, motivo = (byte)xogo.MotivoFin, dineiroFin = ProgressService.MoneyCents, tempo = xogo.TempoXogo, frames = frames, ticks = ticks, bytes = fin };
            string sub = CarpetaModo;
            List<Info> l = Listar(sub);
            l.Add(nova);
            l.Sort(Comparar);
            int pos = l.IndexOf(nova);
            if (pos < 0 || pos >= maxRepeticions) { UltimoGardado = "non entra no top " + maxRepeticions; Debug.Log("[Repeticion] " + UltimoGardado); return; }
            string dir = Carpeta(sub);
            Directory.CreateDirectory(dir);
            string ruta = Path.Combine(dir, "rep_" + ticks + ".xrep");
            using (FileStream fs = new FileStream(ruta, FileMode.Create, FileAccess.Write)) fs.Write(buf.b, 0, fin);
            for (int i = maxRepeticions; i < l.Count; i++)
                if (!string.IsNullOrEmpty(l[i].ruta) && File.Exists(l[i].ruta)) File.Delete(l[i].ruta); // fóra do top
            UltimoGardado = string.Format("{0} ({1} bytes, {2} frames, {3:F1} s, posto {4})", ruta, fin, frames, xogo.TempoXogo, pos + 1);
            Debug.Log("[Repeticion] gardada " + UltimoGardado);
        }
        catch (Exception e) { Debug.LogWarning("[Repeticion] erro ao gardar: " + e.Message); }
    }

    [ContextMenu("Repeticións/Reproducir a mellor")]
    private void ReproducirMellor() { Reproducir(); }
}

// LateUpdate despois de todo (cámara, efecto): grava o frame ou aplica a foto
[DefaultExecutionOrder(1000)]
public class RepeticionXeringasFin : MonoBehaviour
{
    private RepeticionXeringas r;
    private void Awake() { r = GetComponent<RepeticionXeringas>(); }
    private void LateUpdate() { if (r != null) r.FinFrame(); }
}

