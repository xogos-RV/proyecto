using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Crea a escena lixeira do MODO ARCADE de Xeringas (cámara negra + ArcadeXeringas, a UI faise en
// execución) e engádea ao principio das Build Settings se non está. Non toca a escena aberta.
public static class ArcadeXeringasConstrutor
{
    public const string Ruta = "Assets/Scenes/ArcadeXeringas.unity";

    [MenuItem("Tools/Xeringas/Construir escena arcade")]
    public static void ConstruirMenu() { Debug.Log("[Arcade] " + Construir()); }

    public static string Construir()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "non en Play";
        Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        Camera c = cam.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.cullingMask = 0;
        cam.AddComponent<AudioListener>();
        SceneManager.MoveGameObjectToScene(cam, s);
        GameObject go = new GameObject("Arcade");
        go.AddComponent<ArcadeXeringas>();
        SceneManager.MoveGameObjectToScene(go, s);
        bool ok = EditorSceneManager.SaveScene(s, Ruta);
        EditorSceneManager.CloseScene(s, true);
        if (!ok) return "erro ao gardar " + Ruta;
        return Ruta + " gardada; build settings: " + EngadirABuild(false);
    }

    // primeira = true pona como escena 0 (build arcade); false = engádea ao final sen mover nada
    public static string EngadirABuild(bool primeira)
    {
        List<EditorBuildSettingsScene> l = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int i = l.FindIndex(x => x.path == Ruta);
        if (i >= 0 && !primeira) return "xa estaba";
        if (i >= 0) l.RemoveAt(i);
        EditorBuildSettingsScene e = new EditorBuildSettingsScene(Ruta, true);
        if (primeira) l.Insert(0, e); else l.Add(e);
        EditorBuildSettings.scenes = l.ToArray();
        return primeira ? "engadida como escena 0" : "engadida ao final";
    }
}
