using System.Text.RegularExpressions;
using UnityEditor;

// =============================================================================
// ImportadorModelosBlender.cs - IMPORTACION FIXA dos FBX xerados dende Blender
// Documentacion completa: DOCS/FLUJO_BLENDER_UNITY.md (raiz do repo)
// Aplica os mesmos axustes a todo FBX de Assets/<Escena>/Modelos/ en cada reimportacion,
// sen tocar o Inspector. Orixinal: o .blend de ASSETS/3D_MODELS/BLENDER/; o FBX non se edita a man.
// Materiais, colliders e sombras ponos o construtor da escena por nome, non este importador.
// =============================================================================
// Importación FIXA dos FBX xerados dende Blender (Assets/<Escena>/Modelos/*.fbx; ver ModelosBlender.cs).
// Así cada reimportación queda igual sen tocar o Inspector. Colliders, sombras e materiais do proxecto
// pónense no construtor da escena (p.ex. XeringasConstrutor.ConstruirDesdeModeloBlender), non aquí.
public class ImportadorModelosBlender : AssetPostprocessor
{
    static readonly Regex Ruta = new Regex(@"^Assets/[^/]+/Modelos/[^/]+\.fbx$", RegexOptions.IgnoreCase);
    public static bool EModeloBlender(string ruta) => Ruta.IsMatch(ruta.Replace('\\', '/'));

    public override uint GetVersion() => 1; // súbese se cambian estes axustes, para reimportar

    void OnPreprocessModel()
    {
        if (!EModeloBlender(assetPath)) return;
        var mi = (ModelImporter)assetImporter;
        // escala 1:1 en metros; os eixos xa veñen convertidos do exportador (Forward -Z, Up Y, Apply Transform)
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.bakeAxisConversion = false;
        // só xeometría estática
        mi.importCameras = false;
        mi.importLights = false;
        mi.importVisibility = false;
        mi.importBlendShapes = false;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.addCollider = false;
        mi.preserveHierarchy = true;
        mi.sortHierarchyByName = true;
        // mallas: normais do ficheiro (caras planas), tanxentes MikkTSpace para o URP Lit, sen lectura en CPU
        mi.isReadable = false;
        mi.meshCompression = ModelImporterMeshCompression.Off;
        mi.importNormals = ModelImporterNormals.Import;
        mi.importTangents = ModelImporterTangents.CalculateMikk;
        mi.generateSecondaryUV = false;
        // materiais embebidos só para conservar os NOMES por submalla; o construtor substitúeos polos de <Escena>/Materiais
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }
}
