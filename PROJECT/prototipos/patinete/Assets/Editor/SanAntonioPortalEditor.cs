using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Substitúe o portal de disco de Playa pola hornacina de San Antonio con velas,
// como a da praia de verdade, no sitio onde estaba o personaxe o 9/12/2026.
// Menú: Patinete > Colocar San Antonio (portal ao reparto). Executar fóra de Play.
public static class SanAntonioPortalEditor
{
    private const string ScenePath = "Assets/Scenes/Playa.unity";
    private const string PortalName = "PortalReparto";
    private const string MaterialFolder = "Assets/Resources/Materials/SanAntonio";
    private const string TransparentSource = "Assets/Resources/Materials/CursorHolograma.mat";

    // Posición do xogador lida en Play (PlayerControllerPlaya) e altura do terreo alí
    public static readonly Vector3 PosicionGardada = new Vector3(344.112f, 6.619f, 185.412f);
    // A fachada mira a +Z, cara á cámara que segue ao xogador desde +Z
    public const float YawGardado = 0f;

    [MenuItem("Patinete/Colocar San Antonio (portal ao reparto)")]
    public static void ColocarDesdeMenu()
    {
        string result = Colocar(PosicionGardada, YawGardado);
        Debug.Log(result);
        EditorUtility.DisplayDialog("San Antonio", result, "OK");
    }

    public static string Colocar(Vector3 posicion, float yaw)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return "Sae de Play antes de colocar o San Antonio.";
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = false;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        // Fóra o portal anterior (disco), pero sen tocar ficheiros do proxecto
        int quitados = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == PortalName || root.GetComponentInChildren<PortalReparto>(true) != null)
            {
                Object.DestroyImmediate(root);
                quitados++;
            }
        }

        Terrain terrain = FindTerrain(scene);
        if (terrain != null)
        {
            posicion.y = terrain.SampleHeight(posicion) + terrain.transform.position.y;
        }

        Materiais m = new Materiais();

        GameObject portal = new GameObject(PortalName);
        SceneManager.MoveGameObjectToScene(portal, scene);
        portal.transform.SetPositionAndRotation(posicion, Quaternion.Euler(0f, yaw, 0f));
        Transform p = portal.transform;

        // Trigger diante da hornacina, centrado no punto lido
        BoxCollider trigger = portal.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(2.6f, 2f, 1.4f);

        const float W = -0.8f; // fachada do muro

        // Muro de pedra (sólido), afundido no chan por se hai pendente
        GameObject muro = Bloque("Muro", p, new Vector3(0f, 1f, -1.2f), new Vector3(3.2f, 3.2f, 0.8f), m.Pedra, true);
        Bloque("Musgo_Arriba", p, new Vector3(0f, 2.64f, -1.2f), new Vector3(3.3f, 0.1f, 0.9f), m.Musgo);
        Bloque("Musgo_1", p, new Vector3(-1.1f, 0.35f, W + 0.01f), new Vector3(0.7f, 0.45f, 0.02f), m.Musgo);
        Bloque("Musgo_2", p, new Vector3(1.2f, 2.0f, W + 0.01f), new Vector3(0.5f, 0.6f, 0.02f), m.Musgo);
        Bloque("Musgo_3", p, new Vector3(-1.3f, 2.3f, W + 0.01f), new Vector3(0.45f, 0.3f, 0.02f), m.Musgo);
        Vector3[] pedras =
        {
            new Vector3(-1.2f, 1.2f, 0f), new Vector3(-0.85f, 0.4f, 0f), new Vector3(1.0f, 0.5f, 0f),
            new Vector3(1.25f, 1.3f, 0f), new Vector3(-1.05f, 1.9f, 0f), new Vector3(0.95f, 2.35f, 0f),
            new Vector3(0f, 2.45f, 0f), new Vector3(-0.3f, 0.2f, 0f), new Vector3(0.4f, 0.25f, 0f)
        };
        for (int i = 0; i < pedras.Length; i++)
        {
            Vector3 escala = new Vector3(0.45f + 0.1f * (i % 3), 0.28f + 0.06f * (i % 2), 0.05f);
            Bloque("Pedra_" + i, p, new Vector3(pedras[i].x, pedras[i].y, W + 0.02f), escala, i % 2 == 0 ? m.PedraEscura : m.PedraClara);
        }

        // Hornacina: fondo de pedra gris, marco branco e porta pequena aberta
        Bloque("Hornacina_Fondo", p, new Vector3(0f, 1.5f, W + 0.01f), new Vector3(0.9f, 1.3f, 0.02f), m.Fondo);
        Bloque("Marco_Esquerda", p, new Vector3(-0.5f, 1.5f, W + 0.05f), new Vector3(0.1f, 1.4f, 0.1f), m.Branco);
        Bloque("Marco_Dereita", p, new Vector3(0.5f, 1.5f, W + 0.05f), new Vector3(0.1f, 1.4f, 0.1f), m.Branco);
        Bloque("Marco_Arriba", p, new Vector3(0f, 2.2f, W + 0.05f), new Vector3(1.1f, 0.1f, 0.1f), m.Branco);
        Bloque("Repisa", p, new Vector3(0f, 0.8f, W + 0.2f), new Vector3(1.4f, 0.08f, 0.4f), m.Branco);
        GameObject porta = Bloque("Porta_Aberta", p, new Vector3(0.62f, 1.5f, W + 0.3f), new Vector3(0.5f, 1.3f, 0.03f), m.Branco);
        porta.transform.localRotation = Quaternion.Euler(0f, -80f, 0f);

        // San Antonio: frade de hábito marrón, brazos ao peito
        Transform santo = new GameObject("SanAntonio").transform;
        santo.SetParent(p, false);
        Bloque("Peana", santo, new Vector3(0f, 0.87f, W + 0.14f), new Vector3(0.32f, 0.06f, 0.22f), m.Habito);
        Forma(PrimitiveType.Capsule, "Habito", santo, new Vector3(0f, 1.3f, W + 0.15f), new Vector3(0.3f, 0.4f, 0.24f), m.Habito);
        Forma(PrimitiveType.Sphere, "Capucha", santo, new Vector3(0f, 1.66f, W + 0.13f), new Vector3(0.3f, 0.16f, 0.24f), m.Habito);
        Forma(PrimitiveType.Sphere, "Cabeza", santo, new Vector3(0f, 1.8f, W + 0.16f), new Vector3(0.16f, 0.18f, 0.16f), m.Cara);
        GameObject brazo1 = Bloque("Brazo_1", santo, new Vector3(0f, 1.44f, W + 0.28f), new Vector3(0.28f, 0.07f, 0.08f), m.Habito);
        brazo1.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
        GameObject brazo2 = Bloque("Brazo_2", santo, new Vector3(0f, 1.44f, W + 0.29f), new Vector3(0.28f, 0.07f, 0.08f), m.Habito);
        brazo2.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        Forma(PrimitiveType.Cylinder, "Cordon", santo, new Vector3(0f, 1.25f, W + 0.15f), new Vector3(0.31f, 0.015f, 0.25f), m.Cordon);

        // Velas en vasos: na repisa e no chan, como as que deixa a xente
        List<Renderer> chamas = new List<Renderer>();
        Transform velas = new GameObject("Velas").transform;
        velas.SetParent(p, false);
        float repisa = 0.84f;
        float zRepisa = W + 0.32f;
        Vela(velas, new Vector3(-0.55f, repisa, zRepisa), false, true, false, m, chamas);
        Vela(velas, new Vector3(-0.38f, repisa, zRepisa), false, true, false, m, chamas);
        Vela(velas, new Vector3(-0.22f, repisa, zRepisa), false, false, true, m, chamas);
        Vela(velas, new Vector3(0.22f, repisa, zRepisa), false, true, false, m, chamas);
        Vela(velas, new Vector3(0.38f, repisa, zRepisa), true, true, false, m, chamas);
        Vela(velas, new Vector3(0.55f, repisa, zRepisa), false, false, true, m, chamas);
        Vela(velas, new Vector3(-0.6f, 0f, -0.45f), false, true, false, m, chamas);
        Vela(velas, new Vector3(-0.25f, 0f, -0.5f), false, false, true, m, chamas);
        Vela(velas, new Vector3(0.7f, 0f, -0.4f), false, true, false, m, chamas);
        Vela(velas, new Vector3(0.45f, 0f, -0.55f), true, true, false, m, chamas);

        GameObject luzGo = new GameObject("Luz_Velas");
        luzGo.transform.SetParent(p, false);
        luzGo.transform.localPosition = new Vector3(0f, 1.0f, W + 0.6f);
        Light luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.62f, 0.3f);
        luz.range = 5f;
        luz.intensity = 0.3f;
        luz.shadows = LightShadows.None;

        // Aviso cando faltan ameixas
        GameObject warning = new GameObject("Aviso", typeof(RectTransform));
        warning.transform.SetParent(p, false);
        warning.transform.localPosition = new Vector3(0f, 3.1f, -0.6f);
        TextMeshPro text = warning.AddComponent<TextMeshPro>();
        text.text = "FALTAN 1 KG\nDE AMEIXAS";
        text.fontSize = 4f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.85f, 0.3f, 1f);
        text.rectTransform.sizeDelta = new Vector2(8f, 2f);
        warning.SetActive(false);

        PortalReparto component = portal.AddComponent<PortalReparto>();
        component.chamas = chamas.ToArray();
        component.luces = new[] { luz };
        component.aviso = text;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = portal;

        string result = $"San Antonio colocado en Playa en {posicion.ToString("F3")} (yaw {yaw}), {chamas.Count} velas acesas, portais anteriores quitados: {quitados}.";
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        return result;
    }

    private static void Vela(Transform parent, Vector3 base_, bool vermella, bool acesa, bool tapa, Materiais m, List<Renderer> chamas)
    {
        Transform vela = new GameObject(acesa ? "Vela" : "Vaso").transform;
        vela.SetParent(parent, false);
        vela.localPosition = base_;
        Forma(PrimitiveType.Cylinder, "Vaso", vela, new Vector3(0f, 0.065f, 0f), new Vector3(0.08f, 0.065f, 0.08f), vermella ? m.VidroVermello : m.Vidro);
        if (acesa)
        {
            Forma(PrimitiveType.Cylinder, "Cera", vela, new Vector3(0f, 0.045f, 0f), new Vector3(0.065f, 0.045f, 0.065f), vermella ? m.CeraVermella : m.Cera);
            GameObject chama = Forma(PrimitiveType.Sphere, "Chama", vela, new Vector3(0f, 0.115f, 0f), new Vector3(0.025f, 0.045f, 0.025f), m.Chama);
            chamas.Add(chama.GetComponent<Renderer>());
        }
        if (tapa)
        {
            Forma(PrimitiveType.Cylinder, "Tapa", vela, new Vector3(0f, 0.134f, 0f), new Vector3(0.085f, 0.008f, 0.085f), m.Ouro);
        }
    }

    private static GameObject Bloque(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
    {
        return Forma(PrimitiveType.Cube, name, parent, pos, scale, mat, keepCollider);
    }

    private static GameObject Forma(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (!keepCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        if (mat.name.StartsWith("Chama") || mat.name.StartsWith("Vidro"))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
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

    private class Materiais
    {
        public readonly Material Pedra = Opaco("Pedra", new Color(0.42f, 0.42f, 0.38f));
        public readonly Material PedraEscura = Opaco("PedraEscura", new Color(0.33f, 0.33f, 0.3f));
        public readonly Material PedraClara = Opaco("PedraClara", new Color(0.52f, 0.51f, 0.47f));
        public readonly Material Musgo = Opaco("Musgo", new Color(0.24f, 0.34f, 0.14f));
        public readonly Material Fondo = Opaco("Fondo", new Color(0.36f, 0.36f, 0.35f));
        public readonly Material Branco = Opaco("BrancoDesconchado", new Color(0.88f, 0.86f, 0.8f));
        public readonly Material Habito = Opaco("Habito", new Color(0.27f, 0.16f, 0.09f));
        public readonly Material Cara = Opaco("Cara", new Color(0.36f, 0.24f, 0.15f));
        public readonly Material Cordon = Opaco("Cordon", new Color(0.75f, 0.68f, 0.5f));
        public readonly Material Cera = Opaco("Cera", new Color(0.95f, 0.93f, 0.88f));
        public readonly Material CeraVermella = Opaco("CeraVermella", new Color(0.7f, 0.05f, 0.05f));
        public readonly Material Ouro = Opaco("Ouro", new Color(0.85f, 0.65f, 0.2f), 0.7f, 0.8f);
        public readonly Material Chama = Emisivo("Chama", new Color(1f, 0.55f, 0.15f));
        public readonly Material Vidro = Transparente("Vidro", new Color(0.9f, 0.95f, 1f, 0.3f));
        public readonly Material VidroVermello = Transparente("VidroVermello", new Color(0.8f, 0.05f, 0.05f, 0.55f));

        private static string PathOf(string name) => MaterialFolder + "/" + name + ".mat";

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/Resources/Materials", "SanAntonio");
            }
        }

        private static Material Opaco(string name, Color color, float metallic = 0f, float smoothness = 0.15f)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PathOf(name));
            if (mat != null) return mat;
            EnsureFolder();
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, PathOf(name));
            return mat;
        }

        private static Material Emisivo(string name, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PathOf(name));
            if (mat != null) return mat;
            EnsureFolder();
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(mat, PathOf(name));
            return mat;
        }

        private static Material Transparente(string name, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PathOf(name));
            if (mat != null) return mat;
            EnsureFolder();
            AssetDatabase.CopyAsset(TransparentSource, PathOf(name));
            mat = AssetDatabase.LoadAssetAtPath<Material>(PathOf(name));
            mat.SetColor("_BaseColor", color);
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
