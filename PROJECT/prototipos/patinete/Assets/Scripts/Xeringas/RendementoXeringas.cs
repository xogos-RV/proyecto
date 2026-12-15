using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Rendemento: nesta GPU (GT 710) Xeringas ía a ~19-24 fps e o retardo de entrada notábase.
// Baixa a escala de render só mentres esta escena está activa e restáuraa ao saír (non garda o asset).
public class RendementoXeringas : MonoBehaviour
{
    [Tooltip("Escala de render mentres se xoga a Xeringas (1 = resolución completa)")]
    [Range(0.3f, 1f)] public float escalaRender = 0.6f;

    static float escalaPrevia = -1f;
    static UniversalRenderPipelineAsset rpAplicado;

    void OnEnable()
    {
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (rp == null) return;
        if (rpAplicado == null) escalaPrevia = rp.renderScale;
        rpAplicado = rp;
        rp.renderScale = escalaRender;
    }

    void OnDisable() => Restaurar();
    void OnDestroy() => Restaurar();

    static void Restaurar()
    {
        if (rpAplicado != null && escalaPrevia > 0f) rpAplicado.renderScale = escalaPrevia;
        rpAplicado = null;
        escalaPrevia = -1f;
    }
}
