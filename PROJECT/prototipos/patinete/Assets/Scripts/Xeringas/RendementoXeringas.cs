using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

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

// Movil Android: as camaras de Xeringas usan Xeringas_Renderer (Forward+, Native Render Pass),
// que deixa o 3D en negro en GPUs moveis. En movil pasan ao renderer indice 2 de PC_RPAsset
// (Xeringas_Renderer_Mobile: Forward clasico, sen Native Render Pass). En PC non se toca nada.
public static class RendererMobilXeringas
{
    public const int IndiceRendererMobil = 2;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        if (!Application.isMobilePlatform) return;
        SceneManager.sceneLoaded -= AoCargarEscena;
        SceneManager.sceneLoaded += AoCargarEscena;
        for (int i = 0; i < SceneManager.sceneCount; i++) Aplicar(SceneManager.GetSceneAt(i));
    }

    static void AoCargarEscena(Scene escena, LoadSceneMode modo) => Aplicar(escena);

    static void Aplicar(Scene escena)
    {
        if (!escena.IsValid() || !escena.isLoaded) return;
        if (escena.name != "Xeringas" && escena.name != "ArcadeXeringas") return;
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (rp == null || ContarRenderers(rp) <= IndiceRendererMobil) return;
        foreach (var raiz in escena.GetRootGameObjects())
        {
            foreach (var cam in raiz.GetComponentsInChildren<Camera>(true))
            {
                var datos = cam.GetUniversalAdditionalCameraData();
                if (datos != null) datos.SetRenderer(IndiceRendererMobil);
            }
        }
    }

    // Numero de renderers do asset (m_RendererDataList e privado): evita SetRenderer cun indice inexistente
    static int ContarRenderers(UniversalRenderPipelineAsset rp)
    {
        var campo = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var lista = campo != null ? campo.GetValue(rp) as UnityEngine.Rendering.Universal.ScriptableRendererData[] : null;
        return lista != null ? lista.Length : 0;
    }
}
