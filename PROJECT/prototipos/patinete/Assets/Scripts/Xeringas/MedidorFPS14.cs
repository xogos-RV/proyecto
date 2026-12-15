using UnityEngine;
public class MedidorFPS14 : MonoBehaviour {
  public static string Ultimo = "";
  int n; float suma, maxDt, minDt = 999f; float t0; bool activo; float dur;
  public static void Empezar(float segundos) { var go = GameObject.Find("MedidorFPS14"); if (go == null) go = new GameObject("MedidorFPS14"); var m = go.GetComponent<MedidorFPS14>(); if (m == null) m = go.AddComponent<MedidorFPS14>(); m.n = 0; m.suma = 0; m.maxDt = 0; m.minDt = 999f; m.dur = segundos; m.activo = true; m.t0 = Time.realtimeSinceStartup; Ultimo = ""; }
  void Update() { if (!activo) return; if (Time.realtimeSinceStartup - t0 < 1f) return; float dt = Time.unscaledDeltaTime; n++; suma += dt; if (dt > maxDt) maxDt = dt; if (dt < minDt) minDt = dt;
    if (Time.realtimeSinceStartup - t0 > dur + 1f) { activo = false; Ultimo = string.Format("frames={0} fps={1:F1} msMedio={2:F2} msMin={3:F2} msMax={4:F2}", n, n / suma, suma / n * 1000f, minDt * 1000f, maxDt * 1000f); } }
}