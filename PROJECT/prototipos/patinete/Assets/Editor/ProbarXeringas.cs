using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Play usa sempre a escena aberta no Editor (agás que se escolla outra en Tools/Xeringas).
// Motivo: EditorSceneManager.playModeStartScene quedara fixado en Xeringas por unhas probas e
// gárdase nas preferencias do Editor, así que Play arrancaba Xeringas en modo historia aínda
// coa escena ArcadeXeringas aberta (e ao morrer ía a Main/Playa).
[InitializeOnLoad]
public static class ProbarXeringas
{
    private const string PrefEscolla = "ProbarXeringas.Escolla";
    private const string Arcade = "Assets/Scenes/ArcadeXeringas.unity";
    private const string Historia = "Assets/Scenes/Xeringas.unity";

    static ProbarXeringas()
    {
        EditorApplication.playModeStateChanged -= AoCambiarPlay;
        EditorApplication.playModeStateChanged += AoCambiarPlay;
        EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) AplicarEscolla(); };
    }

    private static void AoCambiarPlay(PlayModeStateChange c)
    {
        if (c == PlayModeStateChange.ExitingEditMode) AplicarEscolla();
        // a escolla dos menús vale só para esa sesión de Play
        if (c == PlayModeStateChange.EnteredEditMode) { SessionState.EraseString(PrefEscolla); AplicarEscolla(); }
    }

    private static void AplicarEscolla()
    {
        string ruta = SessionState.GetString(PrefEscolla, "");
        SceneAsset destino = string.IsNullOrEmpty(ruta) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta);
        if (EditorSceneManager.playModeStartScene != destino)
        {
            if (destino == null && EditorSceneManager.playModeStartScene != null)
                Debug.Log("[Xeringas] Play arrincaba en '" + EditorSceneManager.playModeStartScene.name + "'; agora usa a escena aberta.");
            EditorSceneManager.playModeStartScene = destino;
        }
    }

    [MenuItem("Tools/Xeringas/Probar Arcade (Play desde ArcadeXeringas)")]
    private static void ProbarArcade() => Probar(Arcade);

    [MenuItem("Tools/Xeringas/Probar Historia (Play desde Xeringas)")]
    private static void ProbarHistoria() => Probar(Historia);

    [MenuItem("Tools/Xeringas/Probar Arcade (Play desde ArcadeXeringas)", true)]
    [MenuItem("Tools/Xeringas/Probar Historia (Play desde Xeringas)", true)]
    private static bool PodeProbar() => !EditorApplication.isPlayingOrWillChangePlaymode;

    private static void Probar(string ruta)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        SessionState.SetString(PrefEscolla, ruta);
        AplicarEscolla();
        EditorApplication.isPlaying = true;
    }
}
