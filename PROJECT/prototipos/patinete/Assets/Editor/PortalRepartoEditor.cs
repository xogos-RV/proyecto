using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Crea o portal ao reparto na escena Playa (menú Patinete > Crear portal ao reparto).
// Déixao a uns metros do xogador; despois móvese a man a onde se queira.
public static class PortalRepartoEditor
{
    private const string ScenePath = "Assets/Scenes/Playa.unity";
    private const string PortalName = "PortalReparto";
    private const string SourceMaterial = "Assets/Resources/Materials/CursorHolograma.mat";
    private const string PortalMaterial = "Assets/Resources/Materials/PortalReparto.mat";

    [MenuItem("Patinete/Crear portal ao reparto en Playa")]
    public static void CrearDesdeMenu()
    {
        Debug.Log(Crear());
    }

    public static string Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return "Sae de Play antes de crear o portal.";
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = false;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == PortalName)
            {
                Selection.activeGameObject = root;
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
                return "O portal xa existe en Playa; non creo outro.";
            }
        }

        Material material = GetOrCreateMaterial();

        // Posición: 8 m diante do xogador, sobre o terreo
        Vector3 position = new Vector3(150f, 0f, 175f);
        Quaternion rotation = Quaternion.identity;
        Transform player = FindPlayer(scene);
        if (player != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            position = player.position + forward * 8f;
            rotation = Quaternion.LookRotation(-forward, Vector3.up);
        }
        Terrain terrain = FindTerrain(scene);
        if (terrain != null)
        {
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        }

        GameObject portal = new GameObject(PortalName);
        SceneManager.MoveGameObjectToScene(portal, scene);
        portal.transform.SetPositionAndRotation(position, rotation);

        BoxCollider trigger = portal.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.6f, 0f);
        trigger.size = new Vector3(2.8f, 3.2f, 1.2f);

        List<Renderer> renderers = new List<Renderer>();

        // Superficie translúcida (disco vertical)
        GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        surface.name = "Superficie";
        Object.DestroyImmediate(surface.GetComponent<Collider>());
        surface.transform.SetParent(portal.transform, false);
        surface.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        surface.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        surface.transform.localScale = new Vector3(2.4f, 0.02f, 2.4f);
        SetupRenderer(surface, material, renderers);

        // Aro de esferas que xira (alternando tamaños para que se note o xiro)
        GameObject ring = new GameObject("Aro");
        ring.transform.SetParent(portal.transform, false);
        ring.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        const int count = 16;
        const float radius = 1.3f;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            GameObject bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bead.name = "Conta" + i;
            Object.DestroyImmediate(bead.GetComponent<Collider>());
            bead.transform.SetParent(ring.transform, false);
            bead.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            float size = i % 2 == 0 ? 0.32f : 0.18f;
            bead.transform.localScale = Vector3.one * size;
            SetupRenderer(bead, material, renderers);
        }

        // Aviso cando faltan ameixas
        GameObject warning = new GameObject("Aviso", typeof(RectTransform));
        warning.transform.SetParent(portal.transform, false);
        warning.transform.localPosition = new Vector3(0f, 3.7f, 0f);
        TextMeshPro text = warning.AddComponent<TextMeshPro>();
        text.text = "FALTAN 1 KG\nDE AMEIXAS";
        text.fontSize = 4f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.85f, 0.3f, 1f);
        text.rectTransform.sizeDelta = new Vector2(8f, 2f);
        warning.SetActive(false);

        PortalReparto component = portal.AddComponent<PortalReparto>();
        component.aro = ring.transform;
        component.renderersCor = renderers.ToArray();
        component.aviso = text;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = portal;

        string result = $"Portal creado en Playa en {position} (xogador: {(player != null ? player.position.ToString() : "non atopado")}).";
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        return result;
    }

    private static void SetupRenderer(GameObject go, Material material, List<Renderer> renderers)
    {
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        renderers.Add(r);
    }

    private static Material GetOrCreateMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(PortalMaterial);
        if (material != null)
        {
            return material;
        }

        AssetDatabase.CopyAsset(SourceMaterial, PortalMaterial);
        material = AssetDatabase.LoadAssetAtPath<Material>(PortalMaterial);
        material.SetColor("_BaseColor", new Color(0f, 1f, 1f, 0.6f));
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", new Color(0f, 0.6f, 0.6f, 1f));
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static Transform FindPlayer(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.CompareTag("Player")) return t;
            }
        }
        return null;
    }

    private static Terrain FindTerrain(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Terrain terrain = root.GetComponentInChildren<Terrain>(true);
            if (terrain != null) return terrain;
        }
        return null;
    }
}
