// Panel de depuración reutilizable en calquera escena.
// Actívase con F3 ou co botón R3 (pulsar o stick dereito) do mando.
// Mostra: gráfica do tempo de frame (ms) coa liña de 16,7 ms, FPS (actual, mínimo, medio)
// e a latencia entrada -> primeiro movemento do obxectivo (lóxica herdada de LatProbe, pero
// medindo a entrada real do xogador en vez de inxectar teclas).
//
// Só se compila no Editor e nas Development Build (ou en calquera build con PANEL_DEPURACION
// nos Scripting Define Symbols). Nunha build release normal non existe: custo 0.
//
// Autoinstálase con RuntimeInitializeOnLoadMethod (DontDestroyOnLoad), apagado ao arrancar.
// API para scripts: PanelDepuracion.Obxectivo = transform;  /  PanelDepuracion.Mostrar(true);
#if UNITY_EDITOR || DEVELOPMENT_BUILD || PANEL_DEPURACION
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

public class PanelDepuracion : MonoBehaviour
{
    public static PanelDepuracion Inst { get; private set; }

    /// <summary>Transform cuxo movemento se vixía para a latencia. Se é null, búscase un por nome
    /// (Xogador/Brazo, Xogador, Player) ou polo tag Player; se non hai, a latencia non se mostra.</summary>
    public static Transform Obxectivo;

    public static bool Activo => Inst != null && Inst.activo;

    const int N = 150;                 // frames na gráfica (~2,5 s a 60 fps)
    const int GW = N * 2, GH = 60;     // tamaño da textura da gráfica
    const float EscalaMs = 50f;        // a gráfica vai de 0 a 50 ms
    const float Ms60 = 1000f / 60f;
    static readonly string[] NomesObxectivo = { "Xogador/Brazo", "Xogador", "Player" };

    bool activo;
    readonly float[] dt = new float[N];
    int cabeza, mostras;

    // estatísticas (refrescanse 4 veces por segundo para non xerar lixo cada frame)
    float fpsActual, fpsMin, fpsMedio, msMedio;
    float tTexto;
    readonly StringBuilder sb = new StringBuilder(256);
    string texto = "";
    GUIStyle estilo;
    Texture2D fondo, grafica;
    Color32[] pixeis;
    bool graficaSucia = true;

    // latencia
    Transform obx, extra;           // obx = raíz; extra = fillo que tamén pode moverse (p.ex. o antebrazo)
    string nomeEscenaBusca;
    float tRebusca;
    Vector3 posPrev; Quaternion rotPrev, rotExtraPrev;
    bool establePrev;
    bool pendente;
    double tEntrada;
    int frameEntrada;
    string fonteEntrada = "";
    float latUltima = -1f, latSuma, latMax;
    int latN, latFramesUltima;
    bool senResposta;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Autoinstalar()
    {
        if (Inst != null) return;
        var go = new GameObject("[PanelDepuracion]");
        DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.DontSave;
        Inst = go.AddComponent<PanelDepuracion>();
    }

    public static void Mostrar(bool valor)
    {
        if (Inst == null) Autoinstalar();
        Inst.PorActivo(valor);
    }

    public static void Alternar() => Mostrar(!Activo);

    void Awake()
    {
        if (Inst != null && Inst != this) { Destroy(gameObject); return; }
        Inst = this;
        useGUILayout = false;
    }

    void OnDestroy()
    {
        if (activo) InputSystem.onEvent -= AoEvento;
        if (Inst == this) Inst = null;
    }

    void PorActivo(bool valor)
    {
        if (activo == valor) return;
        activo = valor;
        if (activo)
        {
            cabeza = mostras = 0; tTexto = 0f;
            pendente = false; senResposta = false;
            latUltima = -1f; latSuma = latMax = 0f; latN = 0;
            nomeEscenaBusca = null;
            InputSystem.onEvent += AoEvento;
        }
        else InputSystem.onEvent -= AoEvento;
    }

    void Update()
    {
        // Apagado: só se miran as dúas teclas de activación.
        if (PulsouAlternar()) PorActivo(!activo);
        if (!activo) return;

        float d = Time.unscaledDeltaTime;
        dt[cabeza] = d;
        cabeza = (cabeza + 1) % N;
        if (mostras < N) mostras++;
        graficaSucia = true;

        tTexto -= d;
        if (tTexto <= 0f) { tTexto = 0.25f; CalcularTexto(); }

        SeguirLatencia();
    }

    static bool PulsouAlternar()
    {
        var k = Keyboard.current;
        if (k != null && k.f3Key.wasPressedThisFrame) return true;
        var pads = Gamepad.all;
        for (int i = 0; i < pads.Count; i++)
            if (pads[i].rightStickButton.wasPressedThisFrame) return true;
        return false;
    }

    void CalcularTexto()
    {
        if (mostras == 0) return;
        float suma = 0f, peor = 0f;
        for (int i = 0; i < mostras; i++) { suma += dt[i]; if (dt[i] > peor) peor = dt[i]; }
        int ultimo = (cabeza - 1 + N) % N;
        fpsActual = dt[ultimo] > 0f ? 1f / dt[ultimo] : 0f;
        fpsMin = peor > 0f ? 1f / peor : 0f;
        msMedio = suma / mostras * 1000f;
        fpsMedio = suma > 0f ? mostras / suma : 0f;

        sb.Length = 0;
        sb.Append("FPS ").Append(fpsActual.ToString("0")).Append("   min ").Append(fpsMin.ToString("0"))
          .Append("   med ").Append(fpsMedio.ToString("0.0"))
          .Append("    frame ").Append((dt[ultimo] * 1000f).ToString("0.0")).Append(" ms (med ")
          .Append(msMedio.ToString("0.0")).Append(")\n");
        if (obx == null) sb.Append("Latencia: sen obxectivo (PanelDepuracion.Obxectivo)");
        else
        {
            sb.Append("Latencia entrada->movemento [").Append(obx.name).Append("]: ");
            if (latUltima < 0f) sb.Append(senResposta ? "sen resposta" : "--");
            else sb.Append(latUltima.ToString("0.0")).Append(" ms (").Append(latFramesUltima).Append(" f)");
            if (latN > 0) sb.Append("   med ").Append((latSuma / latN).ToString("0.0"))
                            .Append("  max ").Append(latMax.ToString("0.0")).Append("  n=").Append(latN);
            if (fonteEntrada.Length > 0) sb.Append("\núltima entrada: ").Append(fonteEntrada);
        }
        sb.Append("\nF3 / R3: ocultar");
        texto = sb.ToString();
    }

    // ---------------- Latencia ----------------

    void BuscarObxectivo()
    {
        obx = null; extra = null;
        if (Obxectivo != null) obx = Obxectivo;
        else
        {
            foreach (var n in NomesObxectivo)
            {
                var g = GameObject.Find(n);
                if (g != null) { obx = g.transform; break; }
            }
            if (obx == null)
            {
                try { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) obx = p.transform; }
                catch (UnityException) { }
            }
        }
        if (obx != null)
        {
            // fillos que xiran sen mover a raíz (p.ex. o vaivén do antebrazo en Xeringas)
            extra = BuscarFillo(obx, "Antebrazo", 4);
            GardarPose();
            establePrev = true;
        }
        pendente = false;
    }

    static Transform BuscarFillo(Transform t, string nome, int prof)
    {
        if (prof < 0) return null;
        for (int i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            if (c.name == nome) return c;
            var r = BuscarFillo(c, nome, prof - 1);
            if (r != null) return r;
        }
        return null;
    }

    void GardarPose()
    {
        posPrev = obx.position; rotPrev = obx.rotation;
        if (extra != null) rotExtraPrev = extra.localRotation;
    }

    bool Moveuse()
    {
        if ((obx.position - posPrev).sqrMagnitude > 1e-8f) return true;
        if (Quaternion.Angle(obx.rotation, rotPrev) > 0.01f) return true;
        if (extra != null && Quaternion.Angle(extra.localRotation, rotExtraPrev) > 0.01f) return true;
        return false;
    }

    void SeguirLatencia()
    {
        string escena = SceneManager.GetActiveScene().name;
        if (Obxectivo != obx && Obxectivo != null) BuscarObxectivo();
        // obx pode quedar destruído ao recargar a mesma escena: reintentar cada 0,5 s mentres non haxa obxectivo
        if (obx == null && (nomeEscenaBusca != escena || Time.unscaledTime >= tRebusca)) { nomeEscenaBusca = escena; tRebusca = Time.unscaledTime + 0.5f; BuscarObxectivo(); }
        if (obx == null) return;


        if (pendente)
        {
            if (Moveuse())
            {
                latUltima = (float)((Time.realtimeSinceStartupAsDouble - tEntrada) * 1000.0);
                latFramesUltima = Time.frameCount - frameEntrada;
                latSuma += latUltima; latN++;
                if (latUltima > latMax) latMax = latUltima;
                pendente = false; senResposta = false;
                tTexto = 0f;
            }
            else if (Time.realtimeSinceStartupAsDouble - tEntrada > 1.0)
            {
                pendente = false; senResposta = true; tTexto = 0f;
            }
        }
        // estable = non se moveu neste frame; só se mide unha entrada que chega co obxectivo quieto
        establePrev = !Moveuse();
        GardarPose();
    }

    // Chámase por cada evento de entrada (só co panel aceso). Marca o intre da primeira pulsación.
    void AoEvento(InputEventPtr ev, InputDevice dev)
    {
        if (pendente || obx == null || !establePrev) return;
        if (!ev.IsA<StateEvent>() && !ev.IsA<DeltaStateEvent>()) return;
        if (!(dev is Keyboard) && !(dev is Gamepad) && !(dev is Mouse)) return;

        foreach (var c in dev.allControls)
        {
            bool pulsado;
            if (c is ButtonControl b)
            {
                if (b.synthetic || c is StickControl) continue;           // as direccións do stick míranse aparte
                if (b == Keyboard.current?.f3Key) continue;
                if (dev is Gamepad gp && b == gp.rightStickButton) continue;
                if (!b.ReadValueFromEvent(ev, out float v)) continue;
                pulsado = v >= 0.5f && !b.isPressed;
            }
            else if (c is AxisControl a && c.parent is StickControl)
            {
                if (!a.ReadValueFromEvent(ev, out float v)) continue;
                pulsado = Mathf.Abs(v) > 0.3f && Mathf.Abs(a.ReadValue()) <= 0.3f;
            }
            else continue;

            if (pulsado)
            {
                pendente = true;
                tEntrada = ev.time;   // tempo real do evento (mesmo reloxo que realtimeSinceStartup)
                frameEntrada = Time.frameCount;
                fonteEntrada = c.path;
                return;
            }
        }
    }

    // ---------------- Debuxo ----------------

    void OnGUI()
    {
        if (!activo || Event.current.type != EventType.Repaint) return;
        PrepararRecursos();

        // escala segundo a altura da pantalla (referencia 720p)
        float s = Mathf.Max(1f, Screen.height / 720f);
        Matrix4x4 prev = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

        const float x = 8f, y = 8f, w = GW + 12f, h = GH + 86f;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, w, h), fondo);
        if (graficaSucia) RedebuxarGrafica();
        GUI.DrawTexture(new Rect(x + 6f, y + 6f, GW, GH), grafica);
        GUI.Label(new Rect(x + 6f, y + GH + 8f, w - 12f, 76f), texto, estilo);
        GUI.matrix = prev;
    }

    void PrepararRecursos()
    {
        if (fondo == null)
        {
            fondo = Tex(new Color(0f, 0f, 0f, 0.72f));
        }
        if (grafica == null)
        {
            grafica = new Texture2D(GW, GH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            pixeis = new Color32[GW * GH];
        }
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = false, wordWrap = false };
            estilo.normal.textColor = Color.white;
        }
    }

    static Texture2D Tex(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        t.SetPixel(0, 0, c); t.Apply();
        return t;
    }

    void RedebuxarGrafica()
    {
        graficaSucia = false;
        var fondoC = new Color32(20, 20, 24, 255);
        for (int i = 0; i < pixeis.Length; i++) pixeis[i] = fondoC;

        // liñas de referencia: 16,7 ms (60 fps, verde) e 33,3 ms (30 fps, gris)
        int y60 = Mathf.RoundToInt(Ms60 / EscalaMs * (GH - 1));
        int y30 = Mathf.RoundToInt(2f * Ms60 / EscalaMs * (GH - 1));
        for (int x = 0; x < GW; x += 2) { pixeis[y60 * GW + x] = new Color32(80, 220, 120, 255); if (x % 4 == 0) pixeis[y30 * GW + x] = new Color32(110, 110, 110, 255); }

        // barras: a máis antiga á esquerda
        int inicio = (cabeza - mostras + N) % N;
        for (int i = 0; i < mostras; i++)
        {
            float ms = dt[(inicio + i) % N] * 1000f;
            int alto = Mathf.Clamp(Mathf.RoundToInt(ms / EscalaMs * (GH - 1)), 1, GH);
            Color32 c = ms <= Ms60 * 1.1f ? new Color32(90, 200, 255, 255) : ms <= 2f * Ms60 ? new Color32(255, 200, 60, 255) : new Color32(255, 80, 70, 255);
            int px = GW - (mostras - i) * 2;
            for (int yy = 0; yy < alto; yy++)
            {
                int idx = yy * GW + px;
                // non tapar a liña de 16,7 se a barra é máis baixa; se é máis alta, píntase a barra
                pixeis[idx] = c; pixeis[idx + 1] = c;
            }
            // repintar a liña de referencia por riba da barra
            if (alto <= y60) { pixeis[y60 * GW + px] = new Color32(80, 220, 120, 255); pixeis[y60 * GW + px + 1] = new Color32(80, 220, 120, 255); }
        }
        grafica.SetPixels32(pixeis);
        grafica.Apply(false);
    }

    // Resumo para ler desde Pipeline / eval
    public string Resumo()
    {
        CalcularTexto();
        return "activo=" + activo + "\n" + texto;
    }
}
#endif
