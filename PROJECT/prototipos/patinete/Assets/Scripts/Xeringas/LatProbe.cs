using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Sonda de latencia: inxecta teclas e rexistra frames, dt e movemento
public class LatProbe : MonoBehaviour
{
    public static LatProbe Inst;
    public BrazoXeringas brazo;
    public readonly List<string> log = new List<string>();
    int fase;
    int framesEspera;
    int n;
    double t0;
    Quaternion base0;
    float x0, cam0;
    Key tecla = Key.Backspace;
    public bool feito;
    public int framesAntes = 3;
    public int modo; // 0 vaivén, 1 horizontal

    public static string Crear()
    {
        if (Inst != null) Destroy(Inst.gameObject);
        var go = new GameObject("LatProbe");
        Inst = go.AddComponent<LatProbe>();
        Inst.brazo = FindFirstObjectByType<BrazoXeringas>();
        return "probe " + (Inst.brazo != null);
    }

    public void Lanzar(int m)
    {
        modo = m; tecla = m == 0 ? Key.Backspace : Key.D;
        log.Clear(); feito = false; fase = 1; framesEspera = framesAntes; n = 0;
    }

    Camera Cam() { var c = GameObject.Find("Xogador/CamaraXogo"); return c ? c.GetComponent<Camera>() : Camera.main; }

    void Update()
    {
        if (fase == 0 || brazo == null) return;
        var ante = brazo.antebrazo != null ? brazo.antebrazo : brazo.malla;
        if (fase == 1)
        {
            if (--framesEspera > 0) return;
            base0 = ante.localRotation;
            x0 = brazo.transform.position.x;
            var c = Cam(); cam0 = c ? c.transform.position.x : 0f;
            t0 = Time.realtimeSinceStartupAsDouble;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(tecla));
            fase = 2;
            log.Add($"PRESS {tecla} frame={Time.frameCount} t=0 dt={Time.deltaTime * 1000f:0.0}ms x={x0:0.000} cam={cam0:0.000}");
            return;
        }
        if (fase >= 2)
        {
            n++;
            double ms = (Time.realtimeSinceStartupAsDouble - t0) * 1000.0;
            var c = Cam();
            float a = Quaternion.Angle(ante.localRotation, base0);
            log.Add($"f+{n} t={ms:0.0}ms dt={Time.deltaTime * 1000f:0.0} ang={a:0.00} dx={(brazo.transform.position.x - x0):0.000} dcam={(c ? c.transform.position.x - cam0 : 0f):0.000} vel={brazo.Velocidade:0.00}");
            if (fase == 2 && ((modo == 0 && n >= 1) || (modo == 1 && ms > 700)))
            {
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                fase = 3;
            }
            if (n >= (modo == 0 ? 30 : 45)) { fase = 0; feito = true; }
        }
    }
}
