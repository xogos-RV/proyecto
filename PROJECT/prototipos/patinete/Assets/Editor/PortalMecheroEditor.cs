using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Prepara o minixogo do mechero do portal de San Antonio:
// - Importa como Sprite os PNG de Resources/Images (mechero, mechero_rueda, vela, chama).
// - Engade PortalMechero (e MinixogoMechero) ao PortalReparto da escena Playa e garda a escena.
// Se a escena non o ten, PortalMechero engádese só en execución cos valores por defecto.
public static class PortalMecheroEditor
{
    static readonly string[] Sprites =
    {
        "Assets/Resources/Images/mechero.png",
        "Assets/Resources/Images/mechero_rueda.png",
        "Assets/Resources/Images/vela.png",
        "Assets/Resources/Images/chama.png",
    };

    [MenuItem("Patinete/Portal: importar sprites do mechero")]
    public static void MenuSprites() { Debug.Log(PrepararSprites()); }

    public static string PrepararSprites()
    {
        string r = "";
        foreach (string path in Sprites)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { r += "falta " + path + "\n"; continue; }
            bool cambio = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; cambio = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; cambio = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; cambio = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; cambio = true; }
            if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; cambio = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; cambio = true; }
            if (cambio) { imp.SaveAndReimport(); r += "importado " + path + "\n"; }
            else r += "xa ok " + path + "\n";
        }
        return r;
    }

    [MenuItem("Patinete/Portal: engadir PortalMechero ao PortalReparto (Playa)")]
    public static void EngadirMechero()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Sae de Play antes de engadir o PortalMechero");
            return;
        }
        Debug.Log(PrepararSprites());

        Scene playa = SceneManager.GetSceneByPath("Assets/Scenes/Playa.unity");
        bool abertaPorMin = false;
        if (!playa.IsValid() || !playa.isLoaded)
        {
            playa = EditorSceneManager.OpenScene("Assets/Scenes/Playa.unity", OpenSceneMode.Additive);
            abertaPorMin = true;
        }

        PortalReparto portal = null;
        foreach (GameObject raiz in playa.GetRootGameObjects())
        {
            portal = raiz.GetComponentInChildren<PortalReparto>(true);
            if (portal != null) break;
        }

        if (portal == null)
        {
            Debug.LogWarning("Non se atopou PortalReparto en Playa");
        }
        else
        {
            if (portal.GetComponent<PortalMechero>() == null)
            {
                Undo.AddComponent<PortalMechero>(portal.gameObject);
                EditorSceneManager.MarkSceneDirty(playa);
                EditorSceneManager.SaveScene(playa);
                Debug.Log("PortalMechero engadido a " + portal.name + " e escena Playa gardada");
            }
            else
            {
                Debug.Log(portal.name + " xa ten PortalMechero");
            }
            Selection.activeGameObject = portal.gameObject;
        }

        if (abertaPorMin && SceneManager.sceneCount > 1)
        {
            EditorSceneManager.CloseScene(playa, true);
        }
    }
}
