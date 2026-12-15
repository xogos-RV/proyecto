using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

// Grava un MP4 (H.264) da Game view dunha partida completa de Xeringas xogada polo piloto automático
// (PilotoXeringas). Tools/Xeringas/Grabar partida  (ou GrabarPartidaXeringas.Lanzar(ruta) por Pipeline).
// Frame rate constante a 30 fps (Time.captureFramerate): o vídeo vai fluído aínda que a GPU vaia lenta.
// Estado en %TEMP%\xer\grabar_estado.txt. Non toca Quality / Player Settings.
public static class GrabarPartidaXeringas
{
    public const string RutaEscena = "Assets/Scenes/Xeringas.unity";
    const string KPend = "XerGrabar_pend", KRuta = "XerGrabar_ruta", KAncho = "XerGrabar_ancho", KAlto = "XerGrabar_alto", KFps = "XerGrabar_fps", KEstado = "XerGrabar_estado";
    static UnityEditor.Recorder.RecorderController ctrl;
    static double t0Real;
    static double tParado;

    static string FicheiroEstado => Path.Combine(Path.GetTempPath(), "xer", "grabar_estado.txt");
    static void Estado(string s)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(FicheiroEstado)); File.AppendAllText(FicheiroEstado, System.DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); } catch { }
        Debug.Log("[GrabarPartida] " + s);
    }

    [MenuItem("Tools/Xeringas/Grabar partida")]
    static void Menu()
    {
        string ruta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings", "partida_xeringas");
        Debug.Log(Lanzar(ruta, 1280, 720, 30));
    }

    // ruta SEN extensión (o Recorder engade .mp4)
    public static string Lanzar(string rutaSenExt, int ancho = 1280, int alto = 720, int fps = 30, string modo = "game")
    {
        SessionState.SetString("XerGrabar_modo", modo);
        if (EditorApplication.isPlaying) return "Sae de Play antes de gravar.";
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (escena.path != RutaEscena) return "Abre " + RutaEscena + " (escena activa: " + escena.path + ").";
        Directory.CreateDirectory(Path.GetDirectoryName(rutaSenExt));
        try { File.Delete(FicheiroEstado); } catch { }
        SessionState.SetString(KRuta, rutaSenExt);
        SessionState.SetInt(KAncho, ancho); SessionState.SetInt(KAlto, alto); SessionState.SetInt(KFps, fps);
        SessionState.SetInt(KEstado, 1);
        Estado("Entrando en Play (" + ancho + "x" + alto + " @" + fps + ")");
        EditorApplication.EnterPlaymode();
        return "Gravación lanzada; estado en " + FicheiroEstado;
    }

    [InitializeOnLoadMethod]
    static void Init()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        int est = SessionState.GetInt(KEstado, 0);
        if (est == 0) return;
        if (est == 1)
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
            if (XogoXeringas.Instance == null || Time.frameCount < 10) return;
            Comezar();
            return;
        }
        if (est == 2)
        {
            if (!EditorApplication.isPlaying) { Estado("INTERRUMPIDO: saíuse de Play antes de rematar"); SessionState.SetInt(KEstado, 0); ctrl = null; return; }
            bool fin = PilotoXeringas.Terminado;
            if (fin || EditorApplication.timeSinceStartup - t0Real > 1500)
            {
                Estado("Parando gravación. Piloto: " + PilotoXeringas.Resultado + (fin ? "" : " (TIMEOUT)"));
                ctrl.StopRecording();
                tParado = EditorApplication.timeSinceStartup;
                SessionState.SetInt(KEstado, 3);
            }
            return;
        }
        if (est == 3)
        {
            if (ctrl != null && ctrl.IsRecording() && EditorApplication.timeSinceStartup - tParado < 30) return;
            if (EditorApplication.timeSinceStartup - tParado < 2.0) return;
            Estado("Gravación rematada. Saíndo de Play. Ficheiro: " + SessionState.GetString(KRuta, "") + ".mp4");
            SessionState.SetInt(KEstado, 0);
            ctrl = null;
            EditorApplication.ExitPlaymode();
        }
    }

    static void Comezar()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (xogo.GetComponent<PilotoXeringas>() == null) xogo.gameObject.AddComponent<PilotoXeringas>();

        var cs = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        string modo = SessionState.GetString("XerGrabar_modo", "game");
        if (modo == "frames")
        {
            // Secuencia de JPG (rápida en GPUs lentas); despois ffmpeg monta o MP4 H.264
            var ir = ScriptableObject.CreateInstance<ImageRecorderSettings>();
            ir.name = "Partida Xeringas (frames)";
            ir.Enabled = true;
            ir.OutputFormat = ImageRecorderSettings.ImageRecorderOutputFormat.JPEG;
            ir.JpegQuality = 92;
            ir.CaptureAlpha = false;
            ir.imageInputSettings = new GameViewInputSettings { OutputWidth = SessionState.GetInt(KAncho, 1280), OutputHeight = SessionState.GetInt(KAlto, 720) };
            ir.OutputFile = SessionState.GetString(KRuta, "") + "_f" + DefaultWildcard.Frame;
            cs.AddRecorderSettings(ir);
            cs.SetRecordModeToManual();
            cs.FrameRate = SessionState.GetInt(KFps, 30);
            cs.CapFrameRate = true;
            cs.FrameRatePlayback = FrameRatePlayback.Constant;
            ctrl = new UnityEditor.Recorder.RecorderController(cs);
            ctrl.PrepareRecording();
            bool ok2 = ctrl.StartRecording();
            t0Real = EditorApplication.timeSinceStartup;
            SessionState.SetInt(KEstado, 2);
            Estado("Gravando frames (StartRecording=" + ok2 + ") -> " + SessionState.GetString(KRuta, "") + "_f*.jpg; piloto engadido");
            return;
        }
        var mr = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        mr.name = "Partida Xeringas";
        mr.Enabled = true;
        mr.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
        };
        mr.CaptureAlpha = false;
        if (SessionState.GetString("XerGrabar_modo", "game") == "camara")
            mr.ImageInputSettings = new CameraInputSettings { Source = ImageSource.MainCamera, OutputWidth = SessionState.GetInt(KAncho, 1280), OutputHeight = SessionState.GetInt(KAlto, 720) };
        else
            mr.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = SessionState.GetInt(KAncho, 1280),
                OutputHeight = SessionState.GetInt(KAlto, 720)
            };
        mr.AudioInputSettings.PreserveAudio = false;
        mr.OutputFile = SessionState.GetString(KRuta, "");
        cs.AddRecorderSettings(mr);
        cs.SetRecordModeToManual();
        cs.FrameRate = SessionState.GetInt(KFps, 30);
        cs.CapFrameRate = true;
        cs.FrameRatePlayback = FrameRatePlayback.Constant;
        ctrl = new UnityEditor.Recorder.RecorderController(cs);
        ctrl.PrepareRecording();
        bool ok = ctrl.StartRecording();
        t0Real = EditorApplication.timeSinceStartup;
        SessionState.SetInt(KEstado, 2);
        Estado("Gravando (StartRecording=" + ok + ") -> " + mr.OutputFile + ".mp4; piloto engadido");
    }
}
