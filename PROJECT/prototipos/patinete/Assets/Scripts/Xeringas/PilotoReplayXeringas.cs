using UnityEngine;

// PROBAS: piloto automático de Xeringas (usa a entrada simulada do brazo, que se grava na repetición).
// Non está na escena: engádese desde Pipeline / probas (AddComponent). Non afecta ao xogo normal.
[DefaultExecutionOrder(-2000)]
public class PilotoReplayXeringas : MonoBehaviour
{
    public float alturaEsquivar = 2.2f;
    private XogoXeringas xogo;
    private float tCarga;
    private bool cargando;
    public int Pulsacions, Lanzamentos;

    private void Update()
    {
        xogo = XogoXeringas.Instance;
        if (xogo == null || xogo.brazo == null || RepeticionXeringas.EnRepeticion) return;
        BrazoXeringas b = xogo.brazo;
        b.accionSimulada = false;
        if (!xogo.Empezado) { b.accionSimulada = Time.frameCount % 2 == 0; return; }
        if (!xogo.Xogando) { b.eixoSimuladoX = 0f; b.lanzarSimulado = false; return; }

        CamelloXeringas c = xogo.CamelloActual;
        bool camelloListo = c != null && c.Esperto && !c.Entrando && c.gameObject.activeInHierarchy;
        float eixo = 0f;
        // esquivar o láser fixado
        if (camelloListo && (c.EstadoActual == CamelloXeringas.Estado.Aviso || c.EstadoActual == CamelloXeringas.Estado.Apuntando))
            eixo = b.X > 0f ? -1f : 1f;
        // lanzar
        if (camelloListo && b.Chutas > 0)
        {
            if (!cargando) { cargando = true; tCarga = 0f; }
            tCarga += Time.deltaTime;
            b.PuntoMira(out _, out bool da);
            // centra en X co camello
            float dx = c.transform.position.x - b.X;
            if (Mathf.Abs(dx) > 0.2f && eixo == 0f) eixo = Mathf.Clamp(dx * 2f, -1f, 1f);
            bool soltar = (da && tCarga > 0.05f) || tCarga > 1.3f;
            b.lanzarSimulado = !soltar;
            if (soltar) { cargando = false; Lanzamentos++; }
        }
        else { b.lanzarSimulado = false; cargando = false; }

        // coller: unha xeringa á altura da man por riba
        if (b.Chutas < b.maxChutas && b.puno != null && xogo.xerador != null)
        {
            Xeringa x = xogo.xerador.BuscarParaColler(b.puno.position, b.radioColler * 0.8f, b.bandaColler);
            if (x != null && !b.Roubando) { b.accionSimulada = true; Pulsacions++; }
        }
        b.eixoSimuladoX = eixo;
    }
}
