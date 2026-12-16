using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Constrúe UNHA VEZ a escena Assets/Scenes/Xeringas.unity coa galería low-poly e o minixogo.
// Toda a xeometría queda gardada na escena como GameObjects normais (Galeria/Fachada, Galeria/Interior,
// Galeria/Suelo...) para retocala na Scene view e no Inspector: ningún script a rexenera en execución.
// - "Tools/Xeringas/Construir escena": se a escena xa existe pide confirmación (sobrescribe os retoques).
// - Mallas, materiais, prefab da xeringa e perfil de postprocesado van en Assets/Xeringas/.
// - Non toca as escenas abertas: crea a nova en aditivo, gárdaa e péchaa.
public static class XeringasConstrutor
{
    public const string Raiz = "Assets/Xeringas";
    const string DirTex = Raiz + "/Texturas";
    const string DirMat = Raiz + "/Materiais";
    const string DirMalla = Raiz + "/Mallas";
    const string DirPrefab = Raiz + "/Prefabs";
    const string DirSprite = Raiz + "/Sprites";
    public const string RutaEscena = "Assets/Scenes/Xeringas.unity";
    const string RutaPerfil = Raiz + "/XeringasDrogado_Perfil.asset";
    const string RutaFonte = "Assets/Resources/Fonts/Cowboy Movie SDF.asset";

    // --- Medidas da galería (m) ---
    const float AltoOco = 2.9f;      // altura dos ocos (ata a viga)
    const float AnchoOco = 4.6f;     // os dous ocos iguais (o dereito de A10)
    const float MedioColumna = 0.45f;
    const float FondoColumna = 0.9f;
    const float GrosorFachada = 0.5f;
    const float AltoTeito = 3.05f;
    const float DistColumna = 4f;    // D: separación da fila central de columnas (fachada 0, redonda D, cadradas 2D e 3D)
    const float Mitade = 3.6f * DistColumna;  // (só referencia: a metade da galería, o chan segue a nivel)
    const float ZEscalon = 29f;               // aquí empeza o murete central e, só á dereita, baixan os tres chanzos cara ao habitáculo
    const float Fondo = 7.4f * DistColumna;   // a galería é ~dúas veces a primeira metade; ao fondo, fóra
    const float K = DistColumna / 6f; // escala das distancias que antes se mediron con D = 6
    const float Baixada = 0.57f;     // desnivel total da segunda metade (tres chanzos iguais)
    const int NChanzos = 3;
    const float TramoChanzo = 0.4f;  // fondo de cada chanzo
    const float LargoHabitaculo = 6.4f; // o habitáculo vai de ZEscalon ata a parede do fondo
    static float ZParedeFondo => Fondo + 5.4f; // parede do fondo do habitáculo
    const float AltoViga = 5.4f;     // ata onde chega a fachada por riba
    const float AnchoFachada = 16f;  // medio ancho da fachada e do chanzo (pérdese polos lados)
    static float BordoOco => MedioColumna + AnchoOco; // x da parede lateral interior
    const float NivelChan = -0.3f;   // chan interior = rúa; só o chanzo de diante está elevado
    const float AltoChanzo = 0.3f;   // o chanzo sobe isto sobre o chan (a súa cara de arriba queda en y=0)
    // ventá con reixa da parede dereita (preto da boca)
    const float VentaZ0 = 1.9f, VentaZ1 = 3.7f, VentaY0 = 0.45f, VentaY1 = 2.55f;

    // --- Escenario modelado en Blender. O ORIXINAL é ASSETS/3D_MODELS/BLENDER/xeringas/escenario/xeringas_escenario.blend;
    // este FBX é un artefacto xerado (Tools/Blender/Exportar modelos ou ASSETS/SCRIPTS/general/blender/exportar_fbx.ps1): non editalo a man.
    public const string RutaModeloEscenario = Raiz + "/Modelos/xeringas_escenario.fbx";
    // true: a galería (fachada, interior e chan) sae do FBX; false: primitivas por código (ConstruirFachada/Interior/Suelo)
    public static bool usarModeloBlender = true;

    [MenuItem("Tools/Xeringas/Construir escena")]
    static void MenuConstruir()
    {
        if (File.Exists(RutaEscena) && !EditorUtility.DisplayDialog("Xeringas",
                "Xeringas.unity xa existe. Reconstruíla SOBRESCRIBE os retoques feitos na escena.\n¿Seguir?", "Reconstruír", "Cancelar"))
        {
            return;
        }
        Debug.Log(Construir(true));
    }

    [MenuItem("Tools/Xeringas/Abrir escena")]
    static void MenuAbrir()
    {
        if (!File.Exists(RutaEscena)) { Debug.LogWarning("Xeringas.unity aínda non existe: Tools/Xeringas/Construir escena"); return; }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(RutaEscena);
    }

    [MenuItem("Tools/Xeringas/Reimportar texturas")]
    static void MenuTexturas() => ConfigurarTexturas();

    // Punto de entrada tamén para Pipeline: XeringasConstrutor.Construir(true)
    public static string Construir(bool sobrescribir)
    {
        if (File.Exists(RutaEscena) && !sobrescribir) return "Xeringas.unity xa existe; non se tocou.";
        if (EditorApplication.isPlaying) return "Sae do modo Play antes de construír.";

        foreach (string d in new[] { Raiz, DirTex, DirMat, DirMalla, DirPrefab, DirSprite }) CrearCarpeta(d);
        ConfigurarTexturas();

        // Se a escena está aberta, péchase (vaise sobrescribir)
        Scene previa = SceneManager.GetActiveScene();
        bool soloIgual = false;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.path == RutaEscena && SceneManager.sceneCount > 1) { EditorSceneManager.CloseScene(s, true); break; }
            if (s.path == RutaEscena && SceneManager.sceneCount == 1)
            {
                // é a única escena aberta: se hai cambios sen gardar, non se toca; senón substitúese por unha escena baleira
                if (s.isDirty) return "Xeringas.unity está aberta con cambios sen gardar; garda ou descarta antes de construír.";
                soloIgual = true;
            }
        }

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            SceneManager.sceneCount == 1 && (soloIgual || string.IsNullOrEmpty(SceneManager.GetSceneAt(0).path)) ? NewSceneMode.Single : NewSceneMode.Additive);
        SceneManager.SetActiveScene(escena);

        Materiais m = new Materiais();
        ConfigurarIluminacion();
        GameObject galeria = new GameObject("Galeria");
        if (!usarModeloBlender || !ConstruirDesdeModeloBlender(galeria.transform, m))
        {
            ConstruirFachada(galeria.transform, m);
            ConstruirInterior(galeria.transform, m);
            ConstruirSuelo(galeria.transform, m);
        }
        ConstruirLuces(galeria.transform);

        Xeringa prefab = ConstruirPrefabXeringa(m);
        GameObject modeloCamello = ConstruirPrefabCamello(m);
        ConstruirXogo(prefab, m, modeloCamello);
        UsarRendererSenSSAO(escena);

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EngadirABuildSettings();

        if (previa.IsValid() && previa.isLoaded && previa != escena)
        {
            SceneManager.SetActiveScene(previa);
            EditorSceneManager.CloseScene(escena, true);
        }
        AssetDatabase.SaveAssets();
        return "Xeringas.unity construída e gardada en " + RutaEscena;
    }

    // ---------------------------------------------------------------- texturas e materiais
    static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string pai = Path.GetDirectoryName(ruta).Replace('\\', '/');
        CrearCarpeta(pai);
        AssetDatabase.CreateFolder(pai, Path.GetFileName(ruta));
    }

    static void ConfigurarTexturas()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DirTex }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.filterMode = FilterMode.Trilinear;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }
        string icona = DirSprite + "/icono_turuto10.png";
        TextureImporter si = AssetImporter.GetAtPath(icona) as TextureImporter;
        if (si != null)
        {
            si.textureType = TextureImporterType.Sprite;
            si.spriteImportMode = SpriteImportMode.Single;
            si.alphaIsTransparency = true;
            si.mipmapEnabled = false;
            si.wrapMode = TextureWrapMode.Clamp;
            si.SaveAndReimport();
        }
    }

    static Texture2D Tex(string nome) => AssetDatabase.LoadAssetAtPath<Texture2D>(DirTex + "/" + nome + ".png");

    class Materiais
    {
        public Material formigon, columnaFronte, columnaLateral, baixante, baixanteGris, tuboCrema, chanzoArriba, chanzoFronte, asfalto;
        public Material paredeGrafitis, paredeLisa, paredeAzulexos, azulexoLiso, baldosa, teito, columnaRedonda, fondo, paredeFondo;
        public Material paredeHab, ventaTex, vidro, marcoVidro, marcoBranco, vidroFondo, luzRua, persiana, azulexoGrafitis, emisivo, reixa, columnaCadrada, portaEscura, ventaBranca, vexetacion, chanFora;
        public Material pel, cabo, xCorpo, xLiquido, xEmbolo, xGoma, xCono, xAgulla, rastro;
        public Material cChandal, cRaia, cGorra, cOuro, cPistola, cLaser, cFogonazo, cPatinete;

        public Materiais()
        {
            // Lit: o exterior, que recibe a luz cálida da rúa
            formigon = Lit("Formigon", Tex("xer_fachada_branca"), Color.white, 0.15f); // fachada: mesmo branco ca a columna central
            columnaFronte = Lit("Columna_Fronte", Tex("xer_columna_fronte"), Color.white, 0.15f);
            columnaLateral = Lit("Columna_Lateral", Tex("xer_columna_lateral"), Color.white, 0.15f);
            baixante = Lit("Baixante", Tex("xer_baixante"), Color.white, 0.3f);
            baixanteGris = Lit("Baixante_Gris", null, new Color(0.45f, 0.46f, 0.48f), 0.3f);
            tuboCrema = Lit("Tubo_Crema", null, new Color(0.78f, 0.72f, 0.58f), 0.35f);
            chanzoArriba = Lit("Chanzo_Arriba", Tex("xer_chanzo_arriba"), Color.white, 0.1f);
            chanzoFronte = Lit("Chanzo_Fronte", Tex("xer_chanzo_fronte"), Color.white, 0.1f);
            asfalto = Lit("Asfalto", Tex("xer_asfalto"), Color.white, 0.05f);
            cabo = Lit("Cable", null, new Color(0.05f, 0.05f, 0.05f), 0.3f);
            // Interior Lit (smoothness baixo; o azulexo un chisco máis brillante): a penumbra fana as luces
            paredeGrafitis = Lit("Parede_Grafitis", Tex("xer_parede_grafitis"), Color.white, 0.08f);
            paredeLisa = Lit("Parede_Lisa", Tex("xer_parede_lisa"), Color.white, 0.08f);
            paredeAzulexos = Lit("Parede_Azulexos", Tex("xer_parede_azulexos"), Color.white, 0.35f);
            azulexoLiso = Lit("Azulexo_Liso", Tex("xer_azulexo_liso"), Color.white, 0.38f);
            baldosa = Lit("Baldosa", Tex("xer_baldosa"), Color.white, 0.18f);
            teito = Lit("Teito", Tex("xer_formigon"), new Color(0.8f, 0.78f, 0.75f), 0.05f);
            columnaRedonda = Lit("Columna_Redonda", Tex("xer_columna_redonda"), Color.white, 0.1f);
            columnaCadrada = Lit("Columna_Cadrada", Tex("xer_formigon"), new Color(0.3f, 0.29f, 0.27f), 0.06f);
            fondo = Unlit("Fondo_Corredor", Tex("xer_fondo"), Color.white);
            paredeFondo = Lit("Parede_Fondo", Tex("xer_parede_lisa"), Color.white, 0.08f);
            persiana = Lit("Persiana", Tex("xer_persiana"), Color.white, 0.3f);
            azulexoGrafitis = Lit("Azulexo_Grafitis", Tex("xer_azulexo_grafitis"), Color.white, 0.38f);
            reixa = Unlit("Reixa", null, new Color(0.11f, 0.11f, 0.12f));
            portaEscura = Lit("Porta_Escura", null, new Color(0.025f, 0.022f, 0.02f), 0.05f);
            // fóra (fondo e ocos da esquerda): Unlit HDR, máis claro ca o interior aínda coa néboa
            emisivo = Unlit("Luz_Exterior", Tex("xer_formigon"), new Color(1.9f, 1.88f, 1.8f));
            ventaBranca = Unlit("Venta_Branca", null, new Color(2.6f, 2.6f, 2.55f));
            paredeHab = Unlit("Parede_Habitaculo", Tex("xer_formigon"), new Color(0.62f, 0.61f, 0.57f));
            ventaTex = Unlit("Venta_Textura", Tex("xer_ventana"), new Color(1.35f, 1.35f, 1.3f));
            vidro = Unlit("Vidro_Escaparate", null, new Color(0.24f, 0.255f, 0.245f));
            marcoVidro = Unlit("Marco_Vidro", null, new Color(0.38f, 0.38f, 0.36f));
            marcoBranco = Unlit("Marco_Branco", null, new Color(1.5f, 1.5f, 1.45f));
            vidroFondo = Unlit("Vidro_Fondo", null, new Color(0.05f, 0.055f, 0.06f));
            luzRua = Unlit("Luz_Rua", null, new Color(4.5f, 4.4f, 4.1f));
            vexetacion = Unlit("Vexetacion", Tex("xer_vexetacion"), new Color(0.65f, 0.68f, 0.6f));
            chanFora = Unlit("Chan_Fora", Tex("xer_asfalto"), new Color(1.6f, 1.6f, 1.6f));
            // brazo e xeringa
            pel = Lit("Pel_Brazo", null, new Color(0.6f, 0.42f, 0.3f), 0.05f);
            xCorpo = Lit("Xeringa_Corpo", null, new Color(0.9f, 0.91f, 0.92f), 0.8f);
            xLiquido = Lit("Xeringa_Liquido", null, new Color(0.10f, 0.10f, 0.12f), 0.6f);
            xEmbolo = Lit("Xeringa_Embolo", null, new Color(0.93f, 0.93f, 0.93f), 0.5f);
            xGoma = Lit("Xeringa_Goma", null, new Color(0.08f, 0.08f, 0.08f), 0.3f);
            xCono = Lit("Xeringa_Cono", null, new Color(0.22f, 0.5f, 0.9f), 0.6f);
            xAgulla = Lit("Xeringa_Agulla", null, new Color(0.8f, 0.82f, 0.85f), 0.9f);
            xAgulla.SetFloat("_Metallic", 1f);
            rastro = Rastro();
            // camello provisional (primitivas): chándal chillón con raia branca, gorra, cadea de ouro e pistola
            cChandal = Lit("Camello_Chandal", null, new Color(0.05f, 0.28f, 0.95f), 0.35f);
            cRaia = Lit("Camello_Raia", null, new Color(0.95f, 0.95f, 0.95f), 0.3f);
            cGorra = Lit("Camello_Gorra", null, new Color(0.05f, 0.05f, 0.06f), 0.2f);
            cOuro = Lit("Camello_Ouro", null, new Color(1f, 0.78f, 0.2f), 0.85f);
            cOuro.SetFloat("_Metallic", 1f);
            cPistola = Lit("Camello_Pistola", null, new Color(0.06f, 0.06f, 0.065f), 0.5f);
            cPatinete = Lit("Camello_Patinete", null, new Color(0.93f, 0.93f, 0.95f), 0.45f); // branco: que se vexa no escuro
            cLaser = Unlit("Camello_Laser", null, new Color(3f, 0.08f, 0.05f));
            cFogonazo = Unlit("Camello_Fogonazo", null, new Color(4f, 3.2f, 1.8f));
        }
    }

    static Material GardarMaterial(string nome, Shader sh)
    {
        string ruta = DirMat + "/" + nome + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, ruta);
        }
        else
        {
            mat.shader = sh;
        }
        return mat;
    }

    static Material Lit(string nome, Texture2D tex, Color cor, float suavidade, bool transparente = false)
    {
        Material mat = GardarMaterial(nome, Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", cor);
        mat.SetFloat("_Smoothness", suavidade);
        mat.SetFloat("_Metallic", 0f);
        if (transparente)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material Unlit(string nome, Texture2D tex, Color cor)
    {
        Material mat = GardarMaterial(nome, Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", cor);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material Rastro()
    {
        Material mat = GardarMaterial("Xeringa_Rastro", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------------------------------------------------------------- mallas
    // Cara dunha caixa: material e como vai a UV (encaixada 0-1 ou repetida cada "tile" metros)
    class Cara
    {
        public Material mat;
        public bool encaixar;
        public float tu = 1f, tv = 1f;
        public Cara(Material m, float tile) { mat = m; tu = tv = tile; }
        public Cara(Material m, float u, float v) { mat = m; tu = u; tv = v; }
        public static Cara Encaixada(Material m) => new Cara(m, 1f) { encaixar = true };
    }

    // Orde das caras: +X, -X, +Y, -Y, +Z, -Z
    const float TamCela = 1f;
    static readonly Vector3[] Normais = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
    static readonly Vector3[] Dereitas = { Vector3.forward, Vector3.back, Vector3.right, Vector3.right, Vector3.left, Vector3.right };
    static readonly Vector3[] Arribas = { Vector3.up, Vector3.up, Vector3.forward, Vector3.back, Vector3.up, Vector3.up };

    // Caixa entre min e max (mundo, sen rotación). As UV repetidas usan coordenadas de mundo para que
    // as caixas veciñas casen. caras: 6 elementos (null = sen cara)
    static GameObject Caixa(string nome, Transform pai, Vector3 min, Vector3 max, Cara[] caras, bool sombras = true)
    {
        Vector3 centro = (min + max) * 0.5f;
        Vector3 tam = max - min;
        Vector3 medio = tam * 0.5f;

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var subs = new List<List<int>>();
        var mats = new List<Material>();

        for (int f = 0; f < 6; f++)
        {
            Cara c = caras[f];
            if (c == null) continue;
            Vector3 n = Normais[f], r = Dereitas[f], u = Arribas[f];
            float hw = Mathf.Abs(Vector3.Dot(medio, r)), hh = Mathf.Abs(Vector3.Dot(medio, u)), hd = Mathf.Abs(Vector3.Dot(medio, n));
            Vector3 cc = n * hd;
            // Cara subdividida en celas de ~1 m: os triángulos enormes perdían anacos co depth priming
            // de URP (ZTest Equal) e coa néboa por vértice
            int nu = Mathf.Max(1, Mathf.CeilToInt(2f * hw / TamCela)), nv = Mathf.Max(1, Mathf.CeilToInt(2f * hh / TamCela));
            int b = verts.Count;
            for (int j = 0; j <= nv; j++)
            {
                for (int i = 0; i <= nu; i++)
                {
                    Vector3 v = cc + r * (-hw + 2f * hw * i / nu) + u * (-hh + 2f * hh * j / nv);
                    verts.Add(v);
                    norms.Add(n);
                    if (c.encaixar)
                        uvs.Add(new Vector2(Vector3.Dot(v, r) / (2f * hw) + 0.5f, Vector3.Dot(v, u) / (2f * hh) + 0.5f));
                    else
                    {
                        Vector3 w = v + centro;
                        uvs.Add(new Vector2(Vector3.Dot(w, r) / c.tu, Vector3.Dot(w, u) / c.tv));
                    }
                }
            }
            int idx = mats.IndexOf(c.mat);
            if (idx < 0) { mats.Add(c.mat); subs.Add(new List<int>()); idx = mats.Count - 1; }
            for (int j = 0; j < nv; j++)
            {
                for (int i = 0; i < nu; i++)
                {
                    int a0 = b + j * (nu + 1) + i, a1 = a0 + 1, d0 = a0 + nu + 1, d1 = d0 + 1;
                    subs[idx].AddRange(new[] { a0, d0, d1, a0, d1, a1 });
                }
            }
        }

        Mesh mesh = new Mesh { name = nome, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = subs.Count;
        for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = centro;
        go.AddComponent<MeshFilter>().sharedMesh = GardarMalla(mesh, pai, nome);
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = mats.ToArray();
        mr.shadowCastingMode = sombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
        go.AddComponent<BoxCollider>(); // para a cámara libre e para seleccionar na Scene view
        return go;
    }

    static Mesh GardarMalla(Mesh mesh, Transform pai, string nome)
    {
        string prefixo = pai != null ? pai.name + "_" : "";
        string ruta = DirMalla + "/" + prefixo + nome + ".asset";
        Mesh vella = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        mesh.name = prefixo + nome;
        if (vella != null)
        {
            EditorUtility.CopySerialized(mesh, vella);
            EditorUtility.SetDirty(vella);
            return vella;
        }
        AssetDatabase.CreateAsset(mesh, ruta);
        return mesh;
    }

    static Cara[] Todas(Cara c) => new[] { c, c, c, c, c, c };

    static GameObject Cilindro(string nome, Transform pai, Vector3 centro, float radio, float alto, Material mat, float rotY = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nome;
        go.transform.SetParent(pai, false);
        go.transform.position = centro;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = new Vector3(radio * 2f, alto * 0.5f, radio * 2f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject Grupo(string nome, Transform pai)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        return go;
    }

    // ---------------------------------------------------------------- galería
    static void ConstruirFachada(Transform galeria, Materiais m)
    {
        Transform f = Grupo("Fachada", galeria).transform;
        float b = BordoOco;
        float y0 = NivelChan;
        Cara fz = new Cara(m.formigon, 2.5f, 5f);

        // Viga por riba dos dous ocos (e de toda a fachada)
        Caixa("Viga", f, new Vector3(-AnchoFachada, AltoOco, 0f), new Vector3(AnchoFachada, AltoViga, GrosorFachada), Todas(fz));
        // Muros a cada lado dos ocos
        Caixa("Muro_Esquerdo", f, new Vector3(-AnchoFachada, y0, 0f), new Vector3(-b - 0.3f, AltoOco, GrosorFachada), Todas(fz));
        // Á dereita non hai piar: a parede de azulexos do interior chega ata a cara da fachada
        Caixa("Muro_Dereito", f, new Vector3(b + 0.01f, y0, 0f), new Vector3(AnchoFachada, AltoOco, GrosorFachada), Todas(fz));
        // Piar (canto do oco esquerdo, un chisco saído)
        Caixa("Piar_Esquerdo", f, new Vector3(-b - 0.3f, y0, -0.04f), new Vector3(-b, AltoOco, GrosorFachada), Todas(fz));

        // Columna cadrada central, branca con grafitis negros
        Transform col = Grupo("Columna_Central", f).transform;
        Cara lat = Cara.Encaixada(m.columnaLateral);
        Caixa("Columna", col, new Vector3(-MedioColumna, y0, 0f), new Vector3(MedioColumna, AltoOco, FondoColumna),
            new[] { lat, lat, fz, fz, fz, Cara.Encaixada(m.columnaFronte) });

        // Baixante gris (con pintada) sobre o terzo esquerdo da columna, e tubo crema por riba
        float bx0 = -MedioColumna + 0.06f, bx1 = bx0 + 0.3f;
        Cara gris = new Cara(m.baixanteGris, 1f);
        Caixa("Baixante", col, new Vector3(bx0, AltoChanzo + 0.18f, -0.16f), new Vector3(bx1, 2.35f, -0.005f),
            new[] { gris, gris, gris, gris, gris, Cara.Encaixada(m.baixante) });
        Caixa("Baixante_Saida", col, new Vector3(bx0 - 0.01f, AltoChanzo, -0.2f), new Vector3(bx1 + 0.01f, AltoChanzo + 0.2f, -0.005f), Todas(gris));
        GameObject tubo = Cilindro("Tubo_Crema", col, new Vector3((bx0 + bx1) * 0.5f, (2.35f + AltoViga) * 0.5f, -0.085f), 0.085f, AltoViga - 2.35f, m.tuboCrema);
        Object.DestroyImmediate(tubo.GetComponent<Collider>());
        tubo.AddComponent<CapsuleCollider>();
        // Cable negro que baixa pola viga xunto ao tubo
        GameObject cable = Cilindro("Cable", col, new Vector3(bx1 + 0.04f, AltoOco + 1.1f, -0.03f), 0.012f, 2.2f, m.cabo);
        Object.DestroyImmediate(cable.GetComponent<Collider>());
    }

    // Parede lateral entre z0 e z1 con ocos (za, zb, ya, yb) que non se solapan en z.
    // cara: índice da cara visible (0 = +X, parede esquerda; 1 = -X, parede dereita)
    static void Parede(string nome, Transform pai, int cara, float xa, float xb, float z0, float z1, float yBase, float yTop,
        Cara c, params Vector4[] ocos)
    {
        Cara[] caras = new Cara[6];
        caras[cara] = c;
        var cortes = new List<float> { z0, z1 };
        foreach (Vector4 o in ocos) { cortes.Add(o.x); cortes.Add(o.y); }
        cortes.Sort();
        int n = 0;
        for (int i = 0; i < cortes.Count - 1; i++)
        {
            float za = cortes[i], zb = cortes[i + 1];
            if (zb - za < 0.001f) continue;
            float zm = (za + zb) * 0.5f;
            bool oco = false;
            foreach (Vector4 o in ocos)
            {
                if (zm > o.x && zm < o.y)
                {
                    oco = true;
                    if (o.z > yBase + 0.001f) Caixa(nome + "_" + n++, pai, new Vector3(xa, yBase, za), new Vector3(xb, o.z, zb), caras);
                    if (o.w < yTop - 0.001f) Caixa(nome + "_" + n++, pai, new Vector3(xa, o.w, za), new Vector3(xb, yTop, zb), caras);
                }
            }
            if (!oco) Caixa(nome + "_" + n++, pai, new Vector3(xa, yBase, za), new Vector3(xb, yTop, zb), caras);
        }
    }

    static float ChanEn(float z) => z < ZEscalon ? NivelChan : NivelChan - Baixada * Mathf.Clamp01(Mathf.Ceil((z - ZEscalon) / TramoChanzo) / NChanzos);

    static void ConstruirInterior(Transform galeria, Materiais m)
    {
        Transform it = Grupo("Interior", galeria).transform;
        float b = BordoOco;
        float y0 = NivelChan, y2 = NivelChan - Baixada;
        const float g = 0.3f; // grosor das paredes
        float D = DistColumna;

        // ---- Parede esquerda (escura, con grafitis); na segunda metade, ocos ao exterior con claridade e vexetación
        Transform pe = Grupo("Parede_Esquerda", it).transform;
        float z0 = GrosorFachada; // á esquerda o fondo do oco é do piar
        float zG = z0 + 3.1f;
        Caixa("Tramo_Grafitis", pe, new Vector3(-b - g, y2, z0), new Vector3(-b, AltoTeito, zG),
            new[] { Cara.Encaixada(m.paredeGrafitis), null, null, null, null, null });
        // a parede esquerda é continua ata o fondo (na realidade non hai ocos nin columnas ao exterior)
        Cara lisa = new Cara(m.paredeLisa, 3.0f, 1.5f);
        Parede("Tramo_Liso", pe, 0, -b - g, -b, zG, Fondo, y2, AltoTeito, lisa);
        // ---- Parede dereita: azulexo marrón dende a cara da fachada, ventá coa persiana verde (a "verxa") e alféizar,
        // tramo con grafitis e despois azulexo con varios ocos de porta escuros
        Transform pd = Grupo("Parede_Dereita", it).transform;
        Cara az = new Cara(m.azulexoLiso, 2.5f);
        float xw = b - 0.01f; // un cm por diante do muro da fachada (que queda tapado)
        // Orde dende a boca (como na foto de Maps e A10): azulexo con grafitis, ventá coa persiana, dúas portas xuntas e azulexo
        Caixa("Tramo_Grafitis", pd, new Vector3(xw, y2, -0.04f), new Vector3(b + g, AltoTeito, VentaZ0),
            new[] { null, Cara.Encaixada(m.azulexoGrafitis), null, null, null, null });
        Parede("Azulexo_Venta", pd, 1, xw, b + g, VentaZ0, VentaZ1, y2, AltoTeito, az, new Vector4(VentaZ0, VentaZ1, VentaY0, VentaY1));
        float zGr = VentaZ1;
        ConstruirVenta(pd, m, xw);
        // portas escuras (z de inicio, ancho): as dúas xuntas da foto pasada a ventá e outras máis ao fondo
        Vector2[] portas = { new Vector2(VentaZ1 + 1.0f, 0.95f), new Vector2(VentaZ1 + 2.3f, 0.95f) };
        var ocosD = new List<Vector4>();
        foreach (Vector2 pz in portas) ocosD.Add(new Vector4(pz.x, pz.x + pz.y, ChanEn(pz.x) - 0.01f, ChanEn(pz.x) + 2.25f));
        // Pared dereita: azulexo ata o habitáculo; alí, parede lisa clara con ventá alongada + porta (non hai escaparate longo)
        float zH0 = ZEscalon;
        Parede("Tramo_Azulexo", pd, 1, xw, b + g, zGr, zH0, y2, AltoTeito, az);
        // O tramo longo quedaba negro polas sombras (spots da boca / Fondo_Claro): non recibe sombras
        foreach (var mr in pd.GetComponentsInChildren<MeshRenderer>()) if (mr.name.StartsWith("Tramo_Azulexo")) mr.receiveShadows = false;
        Parede("Tramo_Habitaculo", pd, 1, xw, b + g, zH0, ZParedeFondo + 0.2f, y2, AltoTeito, new Cara(m.paredeHab, 3f));
        Transform po = Grupo("Portas", pd).transform;
        // portas pintadas: paneis escuros pegados á cara da parede (2 cm), sen oco nin colisión
        for (int i = 0; i < ocosD.Count; i++)
        {
            Vector4 o = ocosD[i];
            Caixa("Porta_" + i, po, new Vector3(xw - 0.02f, o.z + 0.01f, o.x), new Vector3(xw, o.w, o.y),
                new[] { null, new Cara(m.portaEscura, 1f), null, null, null, null }, false);
        }
        // ventá alongada da pared dereita do habitáculo (mesma textura 3x3 estirada) e, cara á esquina do fondo, a porta
        float vy0 = y2 + 1.2f, vy1 = AltoTeito - 0.5f;
        Caixa("Venta_Dereita_Habitaculo", po, new Vector3(xw - 0.06f, vy0, zH0 + 0.5f), new Vector3(xw, vy1, zH0 + 3.8f),
            new[] { null, Cara.Encaixada(m.ventaTex), null, null, null, null }, false);
        Caixa("Porta_Habitaculo", po, new Vector3(xw - 0.06f, y2 + 0.01f, ZParedeFondo - 1.9f), new Vector3(xw, y2 + 2.2f, ZParedeFondo - 0.9f),
            new[] { null, new Cara(m.portaEscura, 1f), null, null, null, null }, false);
        Caixa("Marco_Porta_Habitaculo", po, new Vector3(xw - 0.055f, y2 + 2.2f, ZParedeFondo - 1.98f), new Vector3(xw, y2 + 2.26f, ZParedeFondo - 0.82f),
            new[] { null, new Cara(m.marcoBranco, 1f), null, null, null, null }, false);

        // ---- Teito de formigón
        Caixa("Teito", it, new Vector3(-b, AltoTeito, 0f), new Vector3(b, AltoTeito + 0.25f, ZParedeFondo + 0.2f),
            new[] { null, null, null, new Cara(m.teito, 2.5f), null, null }, false);
        Caixa("Viga_Fondo", it, new Vector3(-b, AltoTeito - 0.45f, Fondo), new Vector3(b, AltoTeito, Fondo + 0.4f),
            new[] { null, null, null, lisa, null, lisa });

        // ---- Fila central de columnas (á mesma distancia das dúas paredes): fachada a 0, redonda a D, cadradas escuras a 2D e 3D
        Transform cr = Grupo("Columnas_Centrais", it).transform;
        float ac = AltoTeito - y0;
        Cilindro("Columna_Redonda", cr, new Vector3(0f, y0 + ac * 0.5f, D), 0.42f, ac, m.columnaRedonda, 90f);
        Cara cc = new Cara(m.columnaCadrada, 1.5f);
        for (int i = 2; i <= 3; i++)
            Caixa("Columna_Cadrada_" + i, cr, new Vector3(-0.32f, y0, i * D - 0.32f), new Vector3(0.32f, AltoTeito, i * D + 0.32f),
                new[] { cc, cc, null, null, cc, cc });

        // ---- Segunda metade: murete central baixo con columnas enriba
        Transform mu = Grupo("Murete_Central", it).transform;
        float zm0 = ZEscalon, zm1 = ZParedeFondo, alturaMurete = 0.85f;
        Caixa("Murete", mu, new Vector3(-0.18f, y2, zm0), new Vector3(0.18f, y2 + alturaMurete, zm1), Todas(lisa));
        for (int i = 4; i * D < zm1; i++)
        {
            if (i * D < zm0) // antes do murete: a fila central segue con columnas cadradas no chan a nivel
                Caixa("Columna_" + i, mu, new Vector3(-0.32f, y0, i * D - 0.32f), new Vector3(0.32f, AltoTeito, i * D + 0.32f), new[] { cc, cc, null, null, cc, cc });
            else
                Caixa("Columna_" + i, mu, new Vector3(-0.17f, y2 + alturaMurete, i * D - 0.17f), new Vector3(0.17f, AltoTeito, i * D + 0.17f), new[] { cc, cc, null, null, cc, cc });
        }

        // ---- Fondo: o habitáculo. A súa parede do fondo é unha parede máis coa textura da ventá 3x3; só o lado esquerdo
        // (onde seguen o murete e as columnas) queda aberto e deixa ver a luz da rúa.
        Transform fo = Grupo("Fondo_Habitaculo", it).transform;
        float zb = ZParedeFondo, xb0 = 0.5f;
        float ez = ZParedeFondo + 4.6f;
        Caixa("Parede_Fondo_Habitaculo", fo, new Vector3(xb0, y2 - 0.2f, zb), new Vector3(b + g, AltoTeito + 0.25f, zb + 0.2f),
            new[] { null, null, null, null, null, new Cara(m.paredeHab, 3f) }, false);
        Caixa("Venta_Fondo", fo, new Vector3(xb0 + 0.3f, y2 + 1.2f, zb - 0.02f), new Vector3(b - 0.15f, AltoTeito - 0.5f, zb),
            new[] { null, null, null, null, null, Cara.Encaixada(m.ventaTex) }, false);
        GameObject chf = Caixa("Chan_Fora", fo, new Vector3(-14f, y0 - 0.2f, Fondo), new Vector3(0f, y0, ez),
            new[] { null, null, new Cara(m.chanFora, 2.5f), null, null, null }, false);
        GameObject lr = Caixa("Luz_Rua", fo, new Vector3(-14f, y0 - 0.2f, ez), new Vector3(xb0 + 3f, y0 + 10f, ez + 0.2f),
            new[] { null, null, null, null, null, new Cara(m.luzRua, 1f) }, false);
        foreach (GameObject go in new[] { chf, lr }) Object.DestroyImmediate(go.GetComponent<BoxCollider>());
    }

    // Ventá da parede dereita: oco metido coa verxa/persiana metálica grafiteada (azul e verde) e alféizar
    static void ConstruirVenta(Transform pd, Materiais m, float xw)
    {
        Transform v = Grupo("Venta", pd).transform;
        float zv0 = VentaZ0, zv1 = VentaZ1, yv0 = VentaY0, yv1 = VentaY1;
        const float fondoOco = 0.14f;
        Cara az = new Cara(m.azulexoLiso, 2.5f);
        Caixa("Persiana", v, new Vector3(xw + fondoOco, yv0, zv0), new Vector3(xw + fondoOco + 0.05f, yv1, zv1),
            new[] { null, Cara.Encaixada(m.persiana), null, null, null, null });
        // mochetas do oco
        Caixa("Mocheta_Fronte", v, new Vector3(xw, yv0, zv0 - 0.05f), new Vector3(xw + fondoOco, yv1, zv0),
            new[] { null, null, null, null, az, null }, false);
        Caixa("Mocheta_Fondo", v, new Vector3(xw, yv0, zv1), new Vector3(xw + fondoOco, yv1, zv1 + 0.05f),
            new[] { null, null, null, null, null, az }, false);
        Caixa("Mocheta_Riba", v, new Vector3(xw, yv1, zv0), new Vector3(xw + fondoOco, yv1 + 0.05f, zv1),
            new[] { null, null, null, az, null, null }, false);
        // alféizar de formigón, saído da parede
        Cara alf = new Cara(m.paredeLisa, 1.2f);
        Caixa("Alfeizar", v, new Vector3(xw - 0.1f, yv0 - 0.06f, zv0 - 0.06f), new Vector3(xw + fondoOco, yv0, zv1 + 0.06f), Todas(alf));
        // sen reixa de barrotes: a "verxa" é a persiana metálica grafiteada
    }

    static void ConstruirSuelo(Transform galeria, Materiais m)
    {
        Transform s = Grupo("Suelo", galeria).transform;
        float b = BordoOco;
        Cara bal = new Cara(m.baldosa, 1.6f); // baldosas de 20 cm
        // Chan de baldosa do interior: á altura da rúa (só o chanzo de diante está elevado)
        Caixa("Chan_Baldosa", s, new Vector3(-b, NivelChan - 0.4f, 0f), new Vector3(b, NivelChan, ZEscalon),
            new[] { null, null, bal, null, new Cara(m.chanzoFronte, 1.8f, 0.3f), null }, false);
        // Esquerda: o chan segue a nivel ata o fondo da galería (sen chanzos)
        Caixa("Chan_Baldosa_Esq", s, new Vector3(-b, NivelChan - 0.4f, ZEscalon), new Vector3(0f, NivelChan, Fondo),
            new[] { null, null, bal, null, null, null }, false);
        // Dereita (tras o murete): TRES chanzos iguais ata o habitáculo (en total Baixada, máis de medio metro); o desnivel vese pola cara +Z
        float zFin = ZParedeFondo + 0.2f;
        for (int i = 0; i < NChanzos; i++)
        {
            float topo = NivelChan - Baixada * (i + 1) / NChanzos;
            float z0 = ZEscalon + i * TramoChanzo, z1 = i == NChanzos - 1 ? zFin : ZEscalon + (i + 1) * TramoChanzo;
            Caixa("Chan_Baldosa_Baixo_" + i, s, new Vector3(0f, NivelChan - Baixada - 0.2f, z0), new Vector3(b, topo, z1),
                new[] { null, null, bal, null, i == NChanzos - 1 ? null : new Cara(m.chanzoFronte, 1.8f, 0.3f), null }, false);
        }
        // Chanzo grande e continuo diante da fachada (pérdese polos lados); vese tamén a cara de dentro
        Cara cf = new Cara(m.chanzoFronte, 1.8f, 0.3f);
        Caixa("Chanzo", s, new Vector3(-AnchoFachada, NivelChan - 0.45f, -0.7f), new Vector3(AnchoFachada, NivelChan + AltoChanzo, 0f),
            new[] { new Cara(m.chanzoArriba, 1.8f), new Cara(m.chanzoArriba, 1.8f), new Cara(m.chanzoArriba, 1.8f, 0.7f), null, cf, cf });
        // Asfalto: sobe suavemente cara á dereita
        GameObject asf = Caixa("Asfalto", s, new Vector3(-AnchoFachada - 2f, NivelChan - 0.3f, -10f), new Vector3(AnchoFachada + 2f, NivelChan, -0.7f),
            new[] { null, null, new Cara(m.asfalto, 2.2f), null, null, null }, true);
        asf.transform.RotateAround(new Vector3(0f, NivelChan, -0.7f), Vector3.forward, 0.6f);
    }

    // ---------------------------------------------------------------- galería dende o FBX de Blender
    // Instancia o FBX e fai o mesmo ca Caixa/Cilindro: materiais do proxecto por nome, colliders e sombras.
    // Os fillos chámanse "Pai_Nome" (igual ca as mallas de Assets/Xeringas/Mallas). Devolve false se non hai FBX.
    static bool ConstruirDesdeModeloBlender(Transform galeria, Materiais m)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModeloEscenario);
        if (fbx == null)
        {
            Debug.LogWarning("[Xeringas] Non existe " + RutaModeloEscenario + " (exporta con Tools/Blender/Exportar modelos); constrúese con primitivas.");
            return false;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, galeria);
        go.name = "Escenario_Blender";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var porNome = new Dictionary<string, Material>();
        foreach (var f in typeof(Materiais).GetFields())
            if (f.GetValue(m) is Material mat && mat != null) porNome[mat.name] = mat;

        foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            string nome = mr.gameObject.name;
            Material[] ms = mr.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                string nm = ms[i] != null ? ms[i].name : "(ningún)";
                if (porNome.TryGetValue(nm, out Material propio)) ms[i] = propio;
                else Debug.LogWarning("[Xeringas] O material '" + nm + "' de " + nome + " non ten equivalente en " + DirMat);
            }
            mr.sharedMaterials = ms;
            mr.shadowCastingMode = SenSombrasBlender(nome) ? ShadowCastingMode.Off : ShadowCastingMode.On;
            mr.receiveShadows = !nome.StartsWith("Parede_Dereita_Tramo_Azulexo"); // como en ConstruirInterior

            // colliders: os mesmos ca as primitivas (BoxCollider en cada Caixa; cápsula nos cilindros; sen collider fóra)
            Mesh malla = mr.GetComponent<MeshFilter>().sharedMesh;
            Bounds bb = malla.bounds;
            if (nome == "Fondo_Habitaculo_Chan_Fora" || nome == "Fondo_Habitaculo_Luz_Rua" || nome == "Columna_Central_Cable") continue;
            if (nome == "Columna_Central_Tubo_Crema" || nome == "Columnas_Centrais_Columna_Redonda")
            {
                CapsuleCollider cc = mr.gameObject.AddComponent<CapsuleCollider>();
                cc.direction = 1;
                cc.center = bb.center;
                cc.radius = Mathf.Max(bb.extents.x, bb.extents.z);
                cc.height = bb.size.y;
            }
            else if (nome == "Suelo_Asfalto")
                mr.gameObject.AddComponent<MeshCollider>().sharedMesh = malla; // inclinado 0,6°: a caixa aliñada quedaría máis alta
            else
            {
                BoxCollider bc = mr.gameObject.AddComponent<BoxCollider>();
                bc.center = bb.center;
                bc.size = bb.size;
            }
        }
        return true;
    }

    // As Caixa(..., sombras: false) do construtor
    static bool SenSombrasBlender(string nome) =>
        nome.StartsWith("Suelo_Chan_Baldosa") || nome == "Interior_Teito" || nome.StartsWith("Portas_") ||
        nome.StartsWith("Venta_Mocheta_") || nome.StartsWith("Fondo_Habitaculo_");

    static Light Luz(Transform pai, string nome, LightType tipo, Vector3 pos, Vector3 rot, Color cor, float intensidade, float alcance,
        float angulo = 0f, LightShadows sombras = LightShadows.None)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(rot);
        Light l = go.AddComponent<Light>();
        l.type = tipo;
        l.color = cor;
        l.intensity = intensidade;
        l.range = alcance;
        if (tipo == LightType.Spot) { l.spotAngle = angulo; l.innerSpotAngle = angulo * 0.45f; }
        l.shadows = sombras;
        l.shadowStrength = 0.85f;
        return l;
    }

    // Penumbra como na foto: pouca luz ambiente, a luz entra pola boca e polo fondo e cae coa profundidade;
    // varias luces tenues e cálidas no canto dunha direccional forte
    const float LavadoDereita = 2.2f, LavadoEsquerda = 1.0f;

    static void ConstruirLuces(Transform galeria)
    {
        Transform l = Grupo("Iluminacion", galeria).transform;
        float b = BordoOco;
        // Sol suave de día: alumea a fachada e a rúa; dentro tápano o teito e a fachada (sombras suaves)
        Luz(l, "Luz_Dia", LightType.Directional, Vector3.zero, new Vector3(34f, 18f, 0f), new Color(1f, 0.97f, 0.92f), 1.25f, 0f, 0f, LightShadows.Soft);
        // Luz da boca: claridade da rúa que entra nos dous ocos e morre coa profundidade
        Luz(l, "Boca_Esquerda", LightType.Spot, new Vector3(-b * 0.5f, 1.7f, -3f), new Vector3(8f, 0f, 0f), new Color(0.95f, 0.93f, 0.9f), 4f, 18f, 100f, LightShadows.Soft);
        Luz(l, "Boca_Dereita", LightType.Spot, new Vector3(b * 0.5f, 1.7f, -3f), new Vector3(8f, 0f, 0f), new Color(0.95f, 0.93f, 0.9f), 4f, 18f, 100f, LightShadows.Soft);
        // Rebote de luz de día xunto á boca: aclara paredes e teito do primeiro tramo (como na maqueta)
        Luz(l, "Rebote_Esquerda", LightType.Point, new Vector3(-b + 1.2f, 1.5f, 2.2f), Vector3.zero, new Color(0.92f, 0.9f, 0.86f), 1.0f, 6f);
        Luz(l, "Rebote_Dereita", LightType.Point, new Vector3(b - 1.2f, 1.5f, 2.2f), Vector3.zero, new Color(0.92f, 0.9f, 0.86f), 1.0f, 6f);
        // Fondo claro: entra cara ao interior dende fóra
        // Lavado das paredes (na foto a parede dereita con azulexo/persiana é o máis claro; o chan, escuro)
        // Lavado de paredes: puntos pegados a cada pared (sen sombras) para que o azulexo e a persiana se lean como na foto
        int nw = 0;
        for (float z = 1.0f; z < Fondo - 1f; z += 2.4f)
        {
            Luz(l, "Lavado_D_" + nw, LightType.Point, new Vector3(b - 0.9f, 1.9f, z), Vector3.zero, new Color(1f, 0.9f, 0.76f), LavadoDereita, 4.2f);
            Luz(l, "Lavado_E_" + nw, LightType.Point, new Vector3(-b + 0.9f, 1.9f, z + 1.2f), Vector3.zero, new Color(1f, 0.92f, 0.82f), LavadoEsquerda, 4.2f);
            nw++;
        }
        Luz(l, "Teito_Boca", LightType.Point, new Vector3(0f, 1.2f, 2.5f), Vector3.zero, new Color(0.95f, 0.9f, 0.82f), 1.2f, 5f);
        Luz(l, "Fondo_Claro", LightType.Spot, new Vector3(0f, 2.4f, Fondo + 2f), new Vector3(10f, 180f, 0f), new Color(0.9f, 0.93f, 1f), 14f, 22f, 100f, LightShadows.Soft);
        Luz(l, "Luz_Habitaculo", LightType.Point, new Vector3(2.8f, 1.6f, ZEscalon + 3f), Vector3.zero, new Color(1f, 0.85f, 0.65f), 1.4f, 5.5f);
        // Lámpadas tenues e cálidas ao longo da galería (sen sombras, baratas)
        int n = 0;
        // Como na foto: as paredes reciben máis luz ca o chan (que queda escuro); lámpadas preto das paredes, alternas
        for (float z = 0.8f * DistColumna; z < Fondo - 2f; z += 0.9f * DistColumna)
        {
            float x = (n % 2 == 0 ? 1f : -1f) * (b - 1.1f);
            Luz(l, "Lampada_" + n++, LightType.Point, new Vector3(x, AltoTeito - 0.6f, z), Vector3.zero, new Color(1f, 0.78f, 0.55f), 2.4f, 6.5f);
        }
    }

    static void ConfigurarIluminacion()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.2f, 0.21f, 0.23f);
        RenderSettings.ambientEquatorColor = new Color(0.1f, 0.095f, 0.09f);
        RenderSettings.ambientGroundColor = new Color(0.04f, 0.035f, 0.03f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.03f, 0.028f, 0.025f);
        RenderSettings.fogStartDistance = 12f;
        RenderSettings.fogEndDistance = 120f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
    }

    // ---------------------------------------------------------------- brazo low-poly
    class MallaLowPoly
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly System.Random rnd = new System.Random(1234);
        float R(float a) => (float)(rnd.NextDouble() * 2.0 - 1.0) * a;

        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 interior)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, (a + b + c) / 3f - interior) < 0f) { Vector3 t = b; b = c; c = t; }
            v.Add(a); v.Add(b); v.Add(c);
        }

        // Tubo facetado: centros e radios dos aneis
        public void Tubo(Vector3[] c, float[] r, int lados, float xitter, bool tapaIni, bool tapaFin)
        {
            var aneis = new List<Vector3[]>();
            for (int i = 0; i < c.Length; i++)
            {
                Vector3 dir = (i < c.Length - 1 ? c[i + 1] - c[i] : c[i] - c[i - 1]).normalized;
                Vector3 a = Vector3.Cross(dir, Vector3.forward).sqrMagnitude > 0.01f ? Vector3.Cross(dir, Vector3.forward).normalized : Vector3.right;
                Vector3 bb = Vector3.Cross(dir, a).normalized;
                var an = new Vector3[lados];
                for (int j = 0; j < lados; j++)
                {
                    float ang = (j + (i % 2) * 0.5f) / lados * Mathf.PI * 2f;
                    float rr = r[i] * (1f + R(xitter));
                    an[j] = c[i] + (a * Mathf.Cos(ang) * 1.08f + bb * Mathf.Sin(ang) * 0.92f) * rr + dir * R(r[i] * 0.15f);
                }
                aneis.Add(an);
            }
            for (int i = 0; i < aneis.Count - 1; i++)
            {
                Vector3 mid = (c[i] + c[i + 1]) * 0.5f;
                for (int j = 0; j < lados; j++)
                {
                    int k = (j + 1) % lados;
                    Tri(aneis[i][j], aneis[i][k], aneis[i + 1][j], mid);
                    Tri(aneis[i][k], aneis[i + 1][k], aneis[i + 1][j], mid);
                }
            }
            if (tapaIni) Tapa(aneis[0], c[0], c[1]);
            if (tapaFin) Tapa(aneis[aneis.Count - 1], c[c.Length - 1], c[c.Length - 2]);
        }

        void Tapa(Vector3[] an, Vector3 centro, Vector3 interior)
        {
            for (int j = 0; j < an.Length; j++) Tri(an[j], an[(j + 1) % an.Length], centro, interior);
        }

        // Caixa deformada (nudillos, palma...)
        public void Bloque(Vector3 centro, Vector3 tam, Quaternion rot, float xitter)
        {
            Vector3 h = tam * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3 s = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                Vector3 q = Vector3.Scale(s, h) * 0.92f + new Vector3(R(xitter), R(xitter), R(xitter));
                p[i] = centro + rot * q;
            }
            int[][] caras = { new[] { 0, 1, 3, 2 }, new[] { 4, 6, 7, 5 }, new[] { 0, 4, 5, 1 }, new[] { 2, 3, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 5, 7, 3 } };
            foreach (int[] f in caras)
            {
                // cada cara partida en catro triángulos cun punto central saído: máis facetas
                Vector3 m = (p[f[0]] + p[f[1]] + p[f[2]] + p[f[3]]) * 0.25f;
                m += (m - centro).normalized * (tam.magnitude * 0.06f);
                for (int e = 0; e < 4; e++) Tri(p[f[e]], p[f[(e + 1) % 4]], m, centro);
            }
        }

        public Mesh Crear(string nome)
        {
            Mesh mesh = new Mesh { name = nome };
            var idx = new int[v.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            mesh.SetVertices(v);
            mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals(); // vértices separados por triángulo: sombreado plano
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // Brazo escuálido co puño pechado. Orixe no codo; o antebrazo sobe en +Y e o brazo baixa cara á cámara (-Z)
    // Dedos do puño como malla aparte (pivote na base dos dedos, enriba da palma) para abrir / pechar a man
    static readonly Vector3 PivoteDedos = new Vector3(0f, 0.35f + (0.745f - 0.6f) * 1.4f, 0f);
    static Mesh MallaDedos()
    {
        var lp = new MallaLowPoly();
        const float K = 1.4f;
        Vector3 P(float x, float y, float z) => new Vector3(x * K, 0.35f + (y - 0.6f) * K, z * K) - PivoteDedos;
        for (int i = 0; i < 4; i++)
        {
            float x = -0.042f + i * 0.028f;
            lp.Bloque(P(x, 0.755f - Mathf.Abs(i - 1.5f) * 0.006f, -0.03f), new Vector3(0.03f, 0.045f, 0.06f) * K, Quaternion.Euler(-12f, 0f, 0f), 0.004f * K);
            lp.Bloque(P(x, 0.715f, -0.06f), new Vector3(0.028f, 0.04f, 0.035f) * K, Quaternion.Euler(20f, 0f, 0f), 0.004f * K);
        }
        return lp.Crear("Dedos_LowPoly");
    }

    static Mesh MallaBrazo(bool soAntebrazo)
    {
        var lp = new MallaLowPoly();
        if (soAntebrazo)
        {
        // antebrazo (do codo ao pulso): recto, esmirriado pero con volume normal
        lp.Tubo(new[] { new Vector3(0f, -0.03f, 0f), new Vector3(0.004f, 0.07f, 0f), new Vector3(0.006f, 0.18f, 0.004f), new Vector3(0.004f, 0.29f, 0f), new Vector3(0f, 0.35f, 0f) },
            new[] { 0.07f, 0.066f, 0.064f, 0.06f, 0.056f }, 8, 0.06f, false, false);
        }
        else
        {
        // brazo (do codo cara abaixo e cara á cámara, sae pola parte de abaixo da pantalla)
        lp.Tubo(new[] { new Vector3(0f, 0.03f, 0.01f), new Vector3(-0.008f, -0.08f, -0.05f), new Vector3(-0.025f, -0.32f, -0.18f), new Vector3(-0.04f, -0.62f, -0.33f) },
            new[] { 0.068f, 0.07f, 0.073f, 0.075f }, 8, 0.07f, true, false);
        // codo óseo
        lp.Bloque(new Vector3(0.0f, -0.012f, 0.045f), new Vector3(0.075f, 0.08f, 0.05f), Quaternion.Euler(10f, 0f, 0f), 0.006f);
        }
        if (!soAntebrazo) return lp.Crear("Brazo_LowPoly");
        // puño: palma, catro nudillos de fronte (cara á cámara), polgar cruzado
        const float K = 1.4f;
        Vector3 P(float x, float y, float z) => new Vector3(x * K, 0.35f + (y - 0.6f) * K, z * K);
        lp.Bloque(P(0f, 0.7f, 0f), new Vector3(0.115f, 0.12f, 0.1f) * K, Quaternion.Euler(0f, 0f, 3f), 0.008f * K);
        // (os dedos van noutra malla: MallaDedos)
        lp.Bloque(P(-0.01f, 0.67f, -0.065f), new Vector3(0.075f, 0.03f, 0.035f) * K, Quaternion.Euler(0f, 0f, 18f), 0.004f * K);
        lp.Bloque(P(-0.062f, 0.67f, -0.02f), new Vector3(0.03f, 0.06f, 0.05f) * K, Quaternion.Euler(0f, 0f, -15f), 0.004f * K);
        return lp.Crear("Antebrazo_LowPoly");
    }

    // ---------------------------------------------------------------- xeringa (prefab)
    static GameObject Peza(string nome, PrimitiveType tipo, Transform pai, Vector3 pos, Vector3 escala, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nome;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(pai, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Xeringa ConstruirPrefabXeringa(Materiais m)
    {
        // Pivote na punta da agulla; o corpo cara a +Y. Lonxitude total ~0.78 m (como nas maquetas)
        GameObject raiz = new GameObject("Xeringa");
        Transform r = raiz.transform;
        Peza("Agulla", PrimitiveType.Cylinder, r, new Vector3(0f, 0.09f, 0f), new Vector3(0.008f, 0.09f, 0.008f), m.xAgulla);
        Peza("Cono", PrimitiveType.Cylinder, r, new Vector3(0f, 0.2f, 0f), new Vector3(0.032f, 0.02f, 0.032f), m.xCono);
        Peza("Cono_Base", PrimitiveType.Cylinder, r, new Vector3(0f, 0.225f, 0f), new Vector3(0.05f, 0.008f, 0.05f), m.xCono);
        GameObject liq = new GameObject("Liquido");
        liq.transform.SetParent(r, false);
        liq.transform.localPosition = new Vector3(0f, 0.235f, 0f);
        Peza("Liquido_Malla", PrimitiveType.Cylinder, liq.transform, new Vector3(0f, 0.09f, 0f), new Vector3(0.0745f, 0.09f, 0.0745f), m.xLiquido);
        GameObject emb = new GameObject("Embolo");
        emb.transform.SetParent(r, false);
        emb.transform.localPosition = new Vector3(0f, 0.415f, 0f);
        Peza("Goma", PrimitiveType.Cylinder, emb.transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.0748f, 0.012f, 0.0748f), m.xGoma);
        Peza("Vastago", PrimitiveType.Cube, emb.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.036f, 0.3f, 0.036f), m.xEmbolo);
        Peza("Vastago_Cruz", PrimitiveType.Cube, emb.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.012f, 0.3f, 0.056f), m.xEmbolo);
        Peza("Tope", PrimitiveType.Cylinder, emb.transform, new Vector3(0f, 0.325f, 0f), new Vector3(0.095f, 0.012f, 0.095f), m.xEmbolo);
        Peza("Corpo", PrimitiveType.Cylinder, r, new Vector3(0f, 0.395f, 0f), new Vector3(0.072f, 0.165f, 0.072f), m.xCorpo);
        Peza("Aletas", PrimitiveType.Cube, r, new Vector3(0f, 0.565f, 0f), new Vector3(0.16f, 0.012f, 0.05f), m.xEmbolo);

        GameObject ras = new GameObject("Rastro");
        ras.transform.SetParent(r, false);
        ras.transform.localPosition = new Vector3(0f, 0.74f, 0f);
        TrailRenderer tr = ras.AddComponent<TrailRenderer>();
        tr.time = 0.45f;
        tr.minVertexDistance = 0.05f;
        tr.widthMultiplier = 1f;
        tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.06f), new Keyframe(1f, 0.01f));
        Gradient gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.85f, 0.85f), 1f) },
            new[] { new GradientAlphaKey(0.35f, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = gr;
        tr.sharedMaterial = m.rastro;
        tr.shadowCastingMode = ShadowCastingMode.Off;
        tr.emitting = false;

        raiz.transform.localScale = Vector3.one * 0.8f; // escala da que cae (a cravada usa escalaCravada)
        Xeringa x = raiz.AddComponent<Xeringa>();
        x.liquido = liq.transform;
        x.embolo = emb.transform;
        x.rastro = tr;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, DirPrefab + "/Xeringa.prefab");
        Object.DestroyImmediate(raiz);
        return prefab.GetComponent<Xeringa>();
    }

    // ---------------------------------------------------------------- xogo, cámaras, postprocesado e HUD
    // ---------------------------------------------------------------- camello provisional (prefab do modelo)
    // Só aspecto: orixe nos pés, mirando a +Z. Nomes que usa CamelloXeringas: Cabeza, BrazoArma (pivote no
    // ombreiro, o brazo colga en -Y), Arma, Boca (punta do canón). Para o definitivo (low-poly + Mixamo)
    // abonda con outro prefab cos mesmos nomes (e un Animator con Idle / Apuntar / Disparar / Dormir).
    const string RutaModeloCamello = DirPrefab + "/Camello_Provisional.prefab";

    static GameObject ConstruirPrefabCamello(Materiais m)
    {
        GameObject raiz = new GameObject("Camello_Provisional");
        Transform r = raiz.transform;
        // pernas co chándal e a raia lateral
        for (int s = -1; s <= 1; s += 2)
        {
            Peza("Perna_" + (s < 0 ? "E" : "D"), PrimitiveType.Cube, r, new Vector3(0.12f * s, 0.42f, 0f), new Vector3(0.17f, 0.84f, 0.2f), m.cChandal);
            Peza("Raia_Perna_" + (s < 0 ? "E" : "D"), PrimitiveType.Cube, r, new Vector3(0.207f * s, 0.42f, 0f), new Vector3(0.012f, 0.84f, 0.05f), m.cRaia);
            Peza("Zapatilla_" + (s < 0 ? "E" : "D"), PrimitiveType.Cube, r, new Vector3(0.12f * s, 0.05f, 0.04f), new Vector3(0.18f, 0.1f, 0.3f), m.cRaia);
        }
        Peza("Corpo", PrimitiveType.Capsule, r, new Vector3(0f, 1.18f, 0f), new Vector3(0.5f, 0.42f, 0.32f), m.cChandal);
        Peza("Cremalleira", PrimitiveType.Cube, r, new Vector3(0f, 1.2f, 0.158f), new Vector3(0.025f, 0.6f, 0.01f), m.cRaia);
        Peza("Pescozo", PrimitiveType.Cylinder, r, new Vector3(0f, 1.6f, 0f), new Vector3(0.11f, 0.06f, 0.11f), m.pel);
        Peza("Cabeza", PrimitiveType.Sphere, r, new Vector3(0f, 1.74f, 0f), new Vector3(0.24f, 0.27f, 0.25f), m.pel);
        Peza("Gorra", PrimitiveType.Cylinder, r, new Vector3(0f, 1.84f, -0.01f), new Vector3(0.26f, 0.045f, 0.26f), m.cGorra);
        Peza("Viseira", PrimitiveType.Cube, r, new Vector3(0f, 1.825f, 0.16f), new Vector3(0.22f, 0.018f, 0.15f), m.cGorra);
        // cadea de ouro en U sobre o peito
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Lerp(-70f, 70f, i / 8f) * Mathf.Deg2Rad;
            Peza("Cadea_" + i, PrimitiveType.Sphere, r, new Vector3(Mathf.Sin(a) * 0.12f, 1.52f - Mathf.Cos(a) * 0.13f, 0.165f), Vector3.one * 0.035f, m.cOuro);
        }
        // brazo esquerdo colgando
        Peza("Brazo_E", PrimitiveType.Cube, r, new Vector3(-0.31f, 1.17f, 0f), new Vector3(0.12f, 0.56f, 0.13f), m.cChandal);
        Peza("Raia_Brazo_E", PrimitiveType.Cube, r, new Vector3(-0.371f, 1.17f, 0f), new Vector3(0.012f, 0.56f, 0.04f), m.cRaia);
        Peza("Man_E", PrimitiveType.Sphere, r, new Vector3(-0.31f, 0.85f, 0f), Vector3.one * 0.1f, m.pel);
        // brazo da pistola: pivote no ombreiro
        GameObject ba = new GameObject("BrazoArma");
        ba.transform.SetParent(r, false);
        ba.transform.localPosition = new Vector3(0.31f, 1.45f, 0f);
        Peza("Brazo_D", PrimitiveType.Cube, ba.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.12f, 0.56f, 0.13f), m.cChandal);
        Peza("Raia_Brazo_D", PrimitiveType.Cube, ba.transform, new Vector3(0.061f, -0.28f, 0f), new Vector3(0.012f, 0.56f, 0.04f), m.cRaia);
        Peza("Man_D", PrimitiveType.Sphere, ba.transform, new Vector3(0f, -0.6f, 0f), Vector3.one * 0.1f, m.pel);
        GameObject arma = new GameObject("Arma");
        arma.transform.SetParent(ba.transform, false);
        arma.transform.localPosition = new Vector3(0f, -0.62f, 0f);
        Peza("Canon", PrimitiveType.Cube, arma.transform, new Vector3(0f, -0.08f, 0.0f), new Vector3(0.045f, 0.2f, 0.06f), m.cPistola);
        Peza("Culata", PrimitiveType.Cube, arma.transform, new Vector3(0f, 0.0f, -0.05f), new Vector3(0.04f, 0.06f, 0.11f), m.cPistola);
        GameObject boca = new GameObject("Boca");
        boca.transform.SetParent(arma.transform, false);
        boca.transform.localPosition = new Vector3(0f, -0.19f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaModeloCamello);
        Object.DestroyImmediate(raiz);
        return prefab;
    }

    // Camellos ao longo do corredor (x, z): fóra da fila central de columnas e alternando os lados
    static readonly Vector2[] PosicionsCamellos = { new Vector2(-1.8f, 9f), new Vector2(2.2f, 17f), new Vector2(-2.4f, 25f) };

    static CamelloXeringas[] ConstruirCamellos(GameObject modelo, Materiais m)
    {
        GameObject grupo = new GameObject("Camellos");
        var lista = new List<CamelloXeringas>();
        for (int i = 0; i < PosicionsCamellos.Length; i++)
        {
            Vector2 p = PosicionsCamellos[i];
            GameObject go = new GameObject("Camello_" + (i + 1));
            go.transform.SetParent(grupo.transform, false);
            go.transform.SetPositionAndRotation(new Vector3(p.x, NivelChan, p.y), Quaternion.Euler(0f, 180f, 0f));
            GameObject hueco = new GameObject("Modelo");
            hueco.transform.SetParent(go.transform, false);
            // vista previa no editor (en Play substitúese polo prefabModelo que estea posto)
            GameObject vista = (GameObject)PrefabUtility.InstantiatePrefab(modelo, hueco.transform);
            vista.transform.localPosition = Vector3.zero;
            CamelloXeringas c = go.AddComponent<CamelloXeringas>();
            c.prefabModelo = modelo;
            c.hueco = hueco.transform;
            c.laser = Liña("Laser", go.transform, m.cLaser, 0.012f);
            c.trazador = Liña("Trazador", go.transform, m.cFogonazo, 0.03f);
            GameObject fog = Peza("Fogonazo", PrimitiveType.Sphere, go.transform, Vector3.up * 1.2f, Vector3.one * 0.1f, m.cFogonazo);
            fog.SetActive(false);
            c.fogonazo = fog;
            c.patinete = ConstruirPatinete(go.transform, m);
            lista.Add(c);
        }
        return lista.ToArray();
    }

    // Patinete eléctrico low-poly con primitivas (~150 tris; o patinete_*.fbx do proxecto ten 6376 tris e
    // escalas/pivotes doutra escena). Orixe no chan, a dianteira cara a +Z local. Queda aparcado ao lado.
    static Transform ConstruirPatinete(Transform pai, Materiais m)
    {
        GameObject raiz = new GameObject("Patinete");
        Transform r = raiz.transform;
        r.SetParent(pai, false);
        r.localPosition = new Vector3(-0.55f, 0f, 0.15f); // aparcado (a chegada colócao debaixo do camello)
        r.localRotation = Quaternion.Euler(0f, 0f, 9f);
        Peza("Plataforma", PrimitiveType.Cube, r, new Vector3(0f, 0.11f, 0f), new Vector3(0.17f, 0.045f, 0.78f), m.cPatinete);
        Peza("Goma", PrimitiveType.Cube, r, new Vector3(0f, 0.135f, -0.03f), new Vector3(0.14f, 0.01f, 0.6f), m.cGorra);
        GameObject rd = Peza("Roda_D", PrimitiveType.Cylinder, r, new Vector3(0f, 0.09f, 0.37f), new Vector3(0.18f, 0.025f, 0.18f), m.cGorra);
        rd.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        GameObject rt = Peza("Roda_T", PrimitiveType.Cylinder, r, new Vector3(0f, 0.09f, -0.37f), new Vector3(0.18f, 0.025f, 0.18f), m.cGorra);
        rt.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Peza("Garda", PrimitiveType.Cube, r, new Vector3(0f, 0.2f, -0.37f), new Vector3(0.06f, 0.02f, 0.2f), m.cPistola);
        GameObject barra = Peza("Barra", PrimitiveType.Cylinder, r, new Vector3(0f, 0.62f, 0.4f), new Vector3(0.045f, 0.5f, 0.045f), m.cPatinete);
        barra.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        Peza("Manillar", PrimitiveType.Cube, r, new Vector3(0f, 1.1f, 0.33f), new Vector3(0.5f, 0.035f, 0.035f), m.cPatinete);
        Peza("Puno_E", PrimitiveType.Cube, r, new Vector3(-0.22f, 1.1f, 0.33f), new Vector3(0.09f, 0.045f, 0.045f), m.cGorra);
        Peza("Puno_D", PrimitiveType.Cube, r, new Vector3(0.22f, 1.1f, 0.33f), new Vector3(0.09f, 0.045f, 0.045f), m.cGorra);
        Peza("Faro", PrimitiveType.Cube, r, new Vector3(0f, 1.02f, 0.37f), new Vector3(0.06f, 0.04f, 0.03f), m.cFogonazo);
        return r;
    }

    static LineRenderer Liña(string nome, Transform pai, Material mat, float ancho)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.widthMultiplier = ancho;
        lr.sharedMaterial = mat;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.enabled = false;
        return lr;
    }

    // Obstáculos do corredor para o xogador e a cámara (mesmas medidas ca a xeometría)
    static PasilloXeringas.Obstaculo[] ObstaculosPasillo()
    {
        float D = DistColumna;
        var l = new List<PasilloXeringas.Obstaculo>();
        l.Add(new PasilloXeringas.Obstaculo { z = FondoColumna * 0.5f, medioZ = FondoColumna * 0.5f, x = 0f, medioX = MedioColumna }); // piar da fachada
        l.Add(new PasilloXeringas.Obstaculo { z = D, medioZ = 0.42f, x = 0f, medioX = 0.42f }); // columna redonda
        for (int i = 2; i * D < ZEscalon; i++)
            l.Add(new PasilloXeringas.Obstaculo { z = i * D, medioZ = 0.32f, x = 0f, medioX = 0.32f });
        float zf = ZParedeFondo;
        l.Add(new PasilloXeringas.Obstaculo { z = (ZEscalon + zf) * 0.5f, medioZ = (zf - ZEscalon) * 0.5f, x = 0f, medioX = 0.18f }); // murete
        return l.ToArray();
    }

    const float XInicio = -2.4f;

    static void ConstruirXogo(Xeringa prefab, Materiais m, GameObject modeloCamello)
    {
        // Xogador: cámara do xogo e brazo
        GameObject xogador = new GameObject("Xogador");
        GameObject camGo = new GameObject("CamaraXogo");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(xogador.transform, false);
        camGo.transform.SetPositionAndRotation(new Vector3(XInicio * 0.6f, 1.9f, -6.0f), Quaternion.Euler(7f, 0f, 0f));
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.017f, 0.014f);
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData ud = cam.GetUniversalAdditionalCameraData();
        ud.renderPostProcessing = true;
        ud.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        GameObject fantasmaGo = new GameObject("CamaraFantasma");
        fantasmaGo.transform.SetParent(camGo.transform, false);
        Camera fant = fantasmaGo.AddComponent<Camera>();
        fant.CopyFrom(cam);
        fant.depth = cam.depth - 1;
        fant.enabled = false;
        UniversalAdditionalCameraData fud = fant.GetUniversalAdditionalCameraData();
        fud.renderPostProcessing = false; // fantasma barata: sen postprocesado, sombras nin MSAA
        fud.renderShadows = false;
        fant.allowMSAA = false;

        const float EscalaBrazo = 2.2f;
        GameObject brazoGo = new GameObject("Brazo");
        brazoGo.transform.SetParent(xogador.transform, false);
        brazoGo.transform.position = new Vector3(XInicio, 0.34f, -2.6f); // diante do oco esquerdo (non do piar central)
        GameObject malla = new GameObject("Malla");
        malla.transform.SetParent(brazoGo.transform, false);
        malla.transform.localRotation = Quaternion.Euler(45f, 0f, -16f); // un pouco ladeado cara á dereita
        malla.transform.localScale = Vector3.one * EscalaBrazo;
        malla.AddComponent<MeshFilter>().sharedMesh = GardarMalla(MallaBrazo(false), null, "Brazo_LowPoly");
        MeshRenderer bmr = malla.AddComponent<MeshRenderer>();
        bmr.sharedMaterial = m.pel;
        bmr.shadowCastingMode = ShadowCastingMode.Off;
        // segmento dianteiro (antebrazo + puño) como fillo con pivote no codo: o vaivén xira só el
        GameObject ante = new GameObject("Antebrazo");
        ante.transform.SetParent(malla.transform, false);
        ante.AddComponent<MeshFilter>().sharedMesh = GardarMalla(MallaBrazo(true), null, "Antebrazo_LowPoly");
        MeshRenderer amr = ante.AddComponent<MeshRenderer>();
        amr.sharedMaterial = m.pel;
        amr.shadowCastingMode = ShadowCastingMode.Off;
        GameObject dedosGo = new GameObject("Dedos");
        dedosGo.transform.SetParent(ante.transform, false);
        dedosGo.transform.localPosition = PivoteDedos;
        dedosGo.AddComponent<MeshFilter>().sharedMesh = GardarMalla(MallaDedos(), null, "Dedos_LowPoly");
        MeshRenderer dmr = dedosGo.AddComponent<MeshRenderer>();
        dmr.sharedMaterial = m.pel;
        dmr.shadowCastingMode = ShadowCastingMode.Off;
        Transform Punto(string n, Vector3 p, Transform pai = null) { GameObject g = new GameObject(n); g.transform.SetParent(pai != null ? pai : malla.transform, false); g.transform.localPosition = p; return g.transform; }
        BrazoXeringas brazo = brazoGo.AddComponent<BrazoXeringas>();
        brazo.malla = malla.transform;
        brazo.antebrazo = ante.transform;
        brazo.dedos = dedosGo.transform;
        brazo.codo = Punto("Codo", Vector3.zero);
        brazo.pulso = Punto("Pulso", new Vector3(0f, 0.35f, 0f), ante.transform);
        brazo.puno = Punto("Puno", new Vector3(0f, 0.47f, -0.03f), ante.transform);
        brazo.ombro = Punto("Ombro", new Vector3(-0.04f, -0.62f, -0.33f));
        brazo.puntoInxeccion = Punto("PuntoInxeccion", new Vector3(0.06f, 0.04f, -0.05f));
        brazo.radioAntebrazo = 0.07f * EscalaBrazo;
        brazo.radioPuno = 0.1f * EscalaBrazo;
        brazo.radioBrazo = 0.075f * EscalaBrazo;

        brazo.xogador = xogador.transform;

        CamaraXeringas cx = camGo.AddComponent<CamaraXeringas>();
        cx.brazo = brazo;

        // Cámara libre (modo percorrido)
        GameObject libreGo = new GameObject("CamaraLibre");
        Camera libre = libreGo.AddComponent<Camera>();
        libre.CopyFrom(cam);
        libre.fieldOfView = 60f;
        libre.GetUniversalAdditionalCameraData().renderPostProcessing = true; // tonemapping igual que no xogo (o efecto drogado apágase)
        libreGo.SetActive(false);

        // Postprocesado
        GameObject ppGo = new GameObject("PostProcesado");
        Volume vol = ppGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = PerfilDrogado();

        // HUD (estilo Praia) e capa da imaxe dobre
        TMP_FontAsset fonte = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFonte);
        Canvas canvasFantasma = CrearCanvas("Canvas_ImaxeDobre", -10);
        RawImage rawFant = new GameObject("ImaxeDobre", typeof(RectTransform)).AddComponent<RawImage>();
        rawFant.transform.SetParent(canvasFantasma.transform, false);
        Estirar(rawFant.rectTransform);
        rawFant.raycastTarget = false;
        rawFant.color = new Color(1f, 1f, 1f, 0f);
        rawFant.enabled = false;
        Image negro = new GameObject("FundidoNegro", typeof(RectTransform)).AddComponent<Image>();
        negro.transform.SetParent(canvasFantasma.transform, false);
        Estirar(negro.rectTransform);
        negro.raycastTarget = false;
        negro.color = new Color(0f, 0f, 0f, 0f);
        negro.enabled = false;
        Image destello = new GameObject("Destello", typeof(RectTransform)).AddComponent<Image>();
        destello.transform.SetParent(canvasFantasma.transform, false);
        Estirar(destello.rectTransform);
        destello.raycastTarget = false;
        destello.color = new Color(1f, 0.93f, 0.78f, 0f);
        destello.enabled = false;

        Canvas hudCanvas = CrearCanvas("HUD", 10);
        HUDXeringas hud = hudCanvas.gameObject.AddComponent<HUDXeringas>();
        hud.camara = cam;
        hud.fontePopup = fonte;
        Color branco = new Color(1f, 1f, 1f, 0.863f);
        // Mesmo sitio e tamaño que TMPTime / TMPBabosa / ImageBabosas da Praia
        hud.textoTempo = Texto(hudCanvas.transform, "TMPTempo", fonte, "01:30", 50f, branco, new Vector2(0.5f, 1f), new Vector2(1f, 0f), new Vector2(75f, -60f), new Vector2(150f, 60f), TextAlignmentOptions.Center);
        hud.textoDinheiro = Texto(hudCanvas.transform, "TMPDinheiro", fonte, "0,00 €", 50f, branco, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-105f, 18f), new Vector2(60f, 60f), TextAlignmentOptions.TopRight);
        GameObject ic = new GameObject("ImageTuruto", typeof(RectTransform));
        ic.transform.SetParent(hudCanvas.transform, false);
        RectTransform irt = (RectTransform)ic.transform;
        irt.anchorMin = irt.anchorMax = new Vector2(1f, 0f);
        irt.pivot = new Vector2(0.5f, 0.5f);
        irt.anchoredPosition = new Vector2(-50f, 50f);
        irt.sizeDelta = new Vector2(100f, 100f);
        irt.localRotation = Quaternion.Euler(0f, 0f, 22f);
        Image img = ic.AddComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DirSprite + "/icono_turuto10.png");
        img.preserveAspect = true;
        img.raycastTarget = false;
        hud.iconaTuruto = img;
        GameObject capa = new GameObject("Popups", typeof(RectTransform));
        capa.transform.SetParent(hudCanvas.transform, false);
        Estirar((RectTransform)capa.transform);
        hud.capaPopups = (RectTransform)capa.transform;
        hud.textoCentro = Texto(hudCanvas.transform, "TMPCentro", fonte, "", 60f, branco, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1400f, 200f), TextAlignmentOptions.Center);
        hud.textoAxuda = Texto(hudCanvas.transform, "TMPAxuda", fonte, "", 32f, branco, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1400f, 50f), TextAlignmentOptions.Center);
        hud.textoPercorrido = Texto(hudCanvas.transform, "TMPPercorrido", fonte, "MODO PERCORRIDO (PAUSA)   F1 / SELECT: VOLVER\nWASD + RATO   Q/E: BAIXAR/SUBIR   SHIFT: CORRER", 26f, branco, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(1200f, 80f), TextAlignmentOptions.TopLeft);
        hud.textoPercorrido.gameObject.SetActive(false);
        // barra de carga do lanzamento (só se ve coa xeringa na man)
        GameObject bc = new GameObject("BarraCarga", typeof(RectTransform));
        bc.transform.SetParent(hudCanvas.transform, false);
        RectTransform bcr = (RectTransform)bc.transform;
        bcr.anchorMin = bcr.anchorMax = new Vector2(0.5f, 0f);
        bcr.pivot = new Vector2(0.5f, 0f);
        bcr.anchoredPosition = new Vector2(0f, 40f);
        bcr.sizeDelta = new Vector2(420f, 22f);
        Image bci = bc.AddComponent<Image>();
        bci.raycastTarget = false;
        bci.color = new Color(0f, 0f, 0f, 0.6f);
        GameObject rc = new GameObject("Recheo", typeof(RectTransform));
        rc.transform.SetParent(bc.transform, false);
        RectTransform rcr = (RectTransform)rc.transform;
        rcr.anchorMin = Vector2.zero; rcr.anchorMax = new Vector2(0f, 1f);
        rcr.offsetMin = new Vector2(3f, 3f); rcr.offsetMax = new Vector2(-3f, -3f);
        Image rci = rc.AddComponent<Image>();
        rci.raycastTarget = false;
        rci.color = new Color(0.95f, 0.85f, 0.3f, 0.95f);
        hud.barraCarga = bcr;
        hud.recheoCarga = rcr;
        hud.textoXeringa = Texto(bc.transform, "TMPXeringa", fonte, "MANTER RT / F E SOLTAR", 26f, branco, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(900f, 34f), TextAlignmentOptions.Center);
        bc.SetActive(false);
        // punto de mira (onde vai a chuta coa carga actual): un punto con aro escuro, na capa dos popups
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        GameObject mg = new GameObject("PuntoMira", typeof(RectTransform));
        mg.transform.SetParent(capa.transform, false);
        RectTransform mrt = (RectTransform)mg.transform;
        mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
        mrt.sizeDelta = new Vector2(14f, 14f);
        Image aro = mg.AddComponent<Image>();
        aro.sprite = knob;
        aro.raycastTarget = false;
        aro.color = new Color(0f, 0f, 0f, 0.65f);
        GameObject md = new GameObject("Punto", typeof(RectTransform));
        md.transform.SetParent(mg.transform, false);
        RectTransform mdr = (RectTransform)md.transform;
        mdr.anchorMin = Vector2.zero; mdr.anchorMax = Vector2.one;
        mdr.offsetMin = new Vector2(3f, 3f); mdr.offsetMax = new Vector2(-3f, -3f);
        Image punto = md.AddComponent<Image>();
        punto.sprite = knob;
        punto.raycastTarget = false;
        punto.color = Color.white;
        hud.mira = mrt;
        hud.imaxeMira = punto;
        mg.SetActive(false);
        // vida: disparos que aguantas (arriba á esquerda)
        var vidas = new List<Image>();
        for (int i = 0; i < 3; i++)
        {
            GameObject v = new GameObject("Vida_" + i, typeof(RectTransform));
            v.transform.SetParent(hudCanvas.transform, false);
            RectTransform vr = (RectTransform)v.transform;
            vr.anchorMin = vr.anchorMax = new Vector2(0f, 1f);
            vr.pivot = new Vector2(0.5f, 0.5f);
            vr.anchoredPosition = new Vector2(40f + i * 42f, -40f);
            vr.sizeDelta = new Vector2(26f, 26f);
            vr.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image vi = v.AddComponent<Image>();
            vi.raycastTarget = false;
            vi.color = new Color(0.9f, 0.12f, 0.1f, 0.9f);
            vidas.Add(vi);
        }
        hud.iconasVida = vidas.ToArray();
        Image fd = new GameObject("FlashDano", typeof(RectTransform)).AddComponent<Image>();
        fd.transform.SetParent(hudCanvas.transform, false);
        fd.transform.SetAsFirstSibling();
        Estirar(fd.rectTransform);
        fd.raycastTarget = false;
        fd.color = new Color(0.85f, 0.05f, 0.03f, 0f);
        fd.enabled = false;
        hud.flashDano = fd;
        hud.fonteBocadillo = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"); // con minúsculas e acentos (a Cowboy só ten maiúsculas)

        // Efecto drogado
        GameObject xogoGo = new GameObject("Xogo");
        EfectoDrogado ef = xogoGo.AddComponent<EfectoDrogado>();
        ef.volume = vol;
        ef.camaraXogo = cam;
        ef.camaraFantasma = fant;
        ef.imaxeFantasma = rawFant;
        ef.fundidoNegro = negro;
        ef.destello = destello;
        ef.exposicionBase = 0.1f;
        cx.efecto = ef;

        CamaraLibreXeringas cl = xogoGo.AddComponent<CamaraLibreXeringas>();
        cl.camaraXogo = cam;
        cl.camaraLibre = libre;
        cl.efecto = ef;

        GameObject xerGo = new GameObject("Xeringas");
        xerGo.transform.SetParent(xogoGo.transform, false);
        XeradorXeringas xer = xogoGo.AddComponent<XeradorXeringas>();
        xer.prefab = prefab;
        xer.contedor = xerGo.transform;
        xer.camara = cam;
        xer.brazo = brazo;

        XogoXeringas xogo = xogoGo.AddComponent<XogoXeringas>();
        xogoGo.AddComponent<RendementoXeringas>(); // escala de render 0,6 só nesta escena
        xogo.brazo = brazo;
        xogo.xerador = xer;
        xogo.efecto = ef;
        xogo.hud = hud;
        xogo.camaraLibre = cl;
        xogo.impactosParaMorrer = 3;

        // Corredor: obstáculos, chanzos e meta (a luz da rúa ao fondo á esquerda)
        PasilloXeringas pas = xogoGo.AddComponent<PasilloXeringas>();
        pas.zInicio = brazoGo.transform.position.z;
        pas.zMaxDereita = ZParedeFondo - 1.6f;
        pas.obstaculos = ObstaculosPasillo();
        pas.distanciaCamara = brazoGo.transform.position.z - camGo.transform.position.z;
        pas.camara = cx;
        pas.zEscalon = ZEscalon;
        pas.baixada = Baixada;
        pas.nChanzos = NChanzos;
        pas.tramoChanzo = TramoChanzo;
        pas.metaZ = Fondo;
        pas.metaXMax = 0f;
        xogo.pasillo = pas;
        brazo.pasillo = pas;
        xer.zTeito = GrosorFachada;
        xer.alturaSaidaDentro = AltoTeito - 0.15f;

        xogo.camellos = ConstruirCamellos(modeloCamello, m);
    }

    static Canvas CrearCanvas(string nome, int orde)
    {
        GameObject go = new GameObject(nome);
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = orde;
        CanvasScaler cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // como o HUD da Praia
        return c;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI Texto(Transform pai, string nome, TMP_FontAsset fonte, string texto, float tam, Color cor,
        Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 caixa, TextAlignmentOptions alin)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = pos;
        rt.sizeDelta = caixa;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (fonte != null) t.font = fonte;
        t.fontSize = tam;
        t.color = cor;
        t.fontStyle = FontStyles.UpperCase;
        t.alignment = alin;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.text = texto;
        return t;
    }

    static VolumeProfile PerfilDrogado()
    {
        VolumeProfile perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RutaPerfil);
        if (perfil == null)
        {
            perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, RutaPerfil);
        }
        T Comp<T>() where T : VolumeComponent
        {
            if (perfil.TryGet(out T c)) return c;
            c = perfil.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, perfil);
            return c;
        }
        DepthOfField dof = Comp<DepthOfField>();
        dof.mode.Override(DepthOfFieldMode.Off);
        dof.gaussianStart.Override(12f);
        dof.gaussianEnd.Override(30f);
        dof.gaussianMaxRadius.Override(1f);
        dof.highQualitySampling.Override(true);
        ChromaticAberration ca = Comp<ChromaticAberration>();
        ca.intensity.Override(0f);
        Vignette vg = Comp<Vignette>();
        vg.intensity.Override(0.22f);
        vg.smoothness.Override(0.45f);
        vg.color.Override(Color.black);
        Bloom bl = Comp<Bloom>();
        bl.active = true; // base suave (luz do fondo); EfectoDrogado súbeo co resplandor
        bl.intensity.Override(0.4f);
        bl.threshold.Override(1.1f);
        bl.scatter.Override(0.75f);
        bl.tint.Override(new Color(1f, 0.9f, 0.75f));
        // Tonemapping ACES: contraste de foto, sen que a penumbra saia lavada
        Tonemapping tm = Comp<Tonemapping>();
        tm.mode.Override(TonemappingMode.ACES);
        ColorAdjustments cadj = Comp<ColorAdjustments>();
        cadj.saturation.Override(0f);
        cadj.contrast.Override(0f);
        cadj.postExposure.Override(0f);
        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssets();
        return perfil;
    }

    static void EngadirABuildSettings()
    {
        var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (lista.Exists(s => s.path == RutaEscena)) return;
        lista.Add(new EditorBuildSettingsScene(RutaEscena, true));
        EditorBuildSettings.scenes = lista.ToArray();
    }

    // Rendemento: o SSAO do PC_Renderer custa ~35 ms/frame nesta GPU (GT 710) e baixa Xeringas a ~19 fps.
    // Xeringas usa unha copia do renderer sen SSAO (a diferenza visual é mínima); as demais escenas seguen co PC_Renderer.
    const string RutaRenderer = Raiz + "/Xeringas_Renderer.asset";
    const string RutaRendererPC = "Assets/Settings/PC_Renderer.asset";
    const string RutaURP = "Assets/Settings/PC_RPAsset.asset";

    static void UsarRendererSenSSAO(Scene escena)
    {
        if (AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RutaRenderer) == null)
            AssetDatabase.CopyAsset(RutaRendererPC, RutaRenderer);
        var datos = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RutaRenderer);
        if (datos == null) { Debug.LogWarning("Xeringas: non se puido crear " + RutaRenderer); return; }
        foreach (var f in datos.rendererFeatures)
            if (f != null && f.GetType().Name.Contains("AmbientOcclusion")) f.SetActive(false);
        EditorUtility.SetDirty(datos);

        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RutaURP);
        if (rp == null) { Debug.LogWarning("Xeringas: non se atopou " + RutaURP); return; }
        var so = new SerializedObject(rp);
        var lista = so.FindProperty("m_RendererDataList");
        int idx = -1;
        for (int i = 0; i < lista.arraySize; i++)
            if (lista.GetArrayElementAtIndex(i).objectReferenceValue == datos) idx = i;
        if (idx < 0)
        {
            idx = lista.arraySize;
            lista.arraySize++;
            lista.GetArrayElementAtIndex(idx).objectReferenceValue = datos;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
        }
        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (Camera c in raiz.GetComponentsInChildren<Camera>(true))
                c.GetUniversalAdditionalCameraData().SetRenderer(idx);
        // Sombras en tempo real: 4 luces con sombras suaves custan ~10 ms/frame nesta GPU e na vista do xogo case non se notan
        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (Light l in raiz.GetComponentsInChildren<Light>(true))
                l.shadows = LightShadows.None;
    }
}
