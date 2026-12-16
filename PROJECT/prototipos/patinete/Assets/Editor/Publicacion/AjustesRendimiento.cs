using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Publicacion
{
    /// Ajustes de rendimiento para publicar (GT 710). Constructor y Publicacion, 13 dic 2026 (15 dic: enums por valor).
    public static class AjustesRendimiento
    {
        const string RpPath = "Assets/Settings/PC_RPAsset.asset";
        const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        const string QualityPath = "ProjectSettings/QualitySettings.asset";
        const string IconDst = "Assets/Tienda/icono_1024.png";

        [MenuItem("Publicacion/Aplicar ajustes de rendimiento")]
        public static void Aplicar()
        {
            var log = new StringBuilder("[AjustesRendimiento]\n");
            AplicarUrp(log);
            AplicarRenderer(log);
            AplicarCalidad(log);
            AplicarIcono(log);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        static void Set(SerializedObject so, string prop, object v, StringBuilder log, string ctx)
        {
            var p = so.FindProperty(prop);
            if (p == null) { log.AppendLine("  !! no existe " + ctx + "." + prop); return; }
            string antes = Val(p);
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer: p.intValue = (int)v; break;
                case SerializedPropertyType.Boolean: p.boolValue = (bool)v; break;
                case SerializedPropertyType.Float: p.floatValue = (float)v; break;
                case SerializedPropertyType.Enum: p.intValue = (int)v; break; // valor real del enum (p.ej. 1024), no indice
                default: log.AppendLine("  !! tipo no soportado " + prop); return;
            }
            log.AppendLine("  " + ctx + "." + prop + ": " + antes + " -> " + Val(p));
        }

        static string Val(SerializedProperty p)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer: return p.intValue.ToString();
                case SerializedPropertyType.Boolean: return p.boolValue.ToString();
                case SerializedPropertyType.Float: return p.floatValue.ToString("0.###");
                case SerializedPropertyType.Enum: return p.intValue.ToString();
                default: return "?";
            }
        }

        static void AplicarUrp(StringBuilder log)
        {
            log.AppendLine("A) PC_RPAsset");
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RpPath);
            if (rp == null) { log.AppendLine("  !! no se carga " + RpPath); return; }
            var so = new SerializedObject(rp);
            Set(so, "m_ShadowDistance", 50f, log, "rp");
            Set(so, "m_ShadowCascadeCount", 2, log, "rp");
            Set(so, "m_MainLightShadowmapResolution", 1024, log, "rp");
            Set(so, "m_SoftShadowsSupported", false, log, "rp");
            Set(so, "m_AdditionalLightShadowsSupported", false, log, "rp");
            Set(so, "m_AdditionalLightsShadowmapResolution", 512, log, "rp");
            Set(so, "m_RenderScale", 0.85f, log, "rp");
            // Busqueda previa: ningun shader/material/graph de Assets usa _CameraOpaqueTexture ni SceneColor.
            Set(so, "m_RequireOpaqueTexture", false, log, "rp");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
        }

        static void AplicarRenderer(StringBuilder log)
        {
            log.AppendLine("B) PC_Renderer");
            var rd = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            if (rd == null) { log.AppendLine("  !! no se carga " + RendererPath); return; }
            foreach (var f in rd.rendererFeatures)
            {
                if (f == null) continue;
                if (f is ScreenSpaceAmbientOcclusion)
                {
                    log.AppendLine("  SSAO active: " + f.isActive + " -> False");
                    f.SetActive(false);
                    EditorUtility.SetDirty(f);
                }
                else log.AppendLine("  (sin cambios) " + f.name + " active=" + f.isActive);
            }
            // DecalRendererFeature se mantiene: Assets/Prefabs/Enemies/Vigilante.prefab usa DecalProjector.
            EditorUtility.SetDirty(rd);
        }

        static void AplicarCalidad(StringBuilder log)
        {
            log.AppendLine("C) QualitySettings");
            var objs = AssetDatabase.LoadAllAssetsAtPath(QualityPath);
            if (objs == null || objs.Length == 0) { log.AppendLine("  !! no se carga " + QualityPath); return; }
            var so = new SerializedObject(objs[0]);
            var levels = so.FindProperty("m_QualitySettings");
            for (int i = 0; i < levels.arraySize; i++)
            {
                var lv = levels.GetArrayElementAtIndex(i);
                string name = lv.FindPropertyRelative("name").stringValue;
                if (name == "LO")
                {
                    SetRel(lv, "lodBias", 1f, log, name);
                    SetRel(lv, "globalTextureMipmapLimit", 1, log, name);
                    SetRel(lv, "vSyncCount", 1, log, name);
                    SetRel(lv, "shadowDistance", 50f, log, name);
                }
                else if (name == "PC")
                {
                    SetRel(lv, "globalTextureMipmapLimit", 0, log, name);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            log.AppendLine("  Standalone nivel por defecto: " + LevelStandalone(so));
        }

        static string LevelStandalone(SerializedObject so)
        {
            var plat = so.FindProperty("m_PerPlatformDefaultQuality");
            if (plat == null) return "?";
            for (int i = 0; i < plat.arraySize; i++)
            {
                var e = plat.GetArrayElementAtIndex(i);
                var k = e.FindPropertyRelative("first");
                if (k != null && k.stringValue == "Standalone") return e.FindPropertyRelative("second").intValue.ToString();
            }
            return "?";
        }

        static void SetRel(SerializedProperty lv, string prop, object v, StringBuilder log, string name)
        {
            var p = lv.FindPropertyRelative(prop);
            if (p == null) { log.AppendLine("  !! no existe " + name + "." + prop); return; }
            string antes = Val(p);
            if (p.propertyType == SerializedPropertyType.Float) p.floatValue = (float)v;
            else if (p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.Enum) p.intValue = (int)v;
            log.AppendLine("  " + name + "." + prop + ": " + antes + " -> " + Val(p));
        }

        static void AplicarIcono(StringBuilder log)
        {
            log.AppendLine("D) Icono");
            if (!File.Exists(IconDst))
            {
                string src = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../../ASSETS/tienda/icono_1024.png"));
                if (!File.Exists(src)) { log.AppendLine("  !! no existe " + src); return; }
                Directory.CreateDirectory("Assets/Tienda");
                File.Copy(src, IconDst);
                AssetDatabase.ImportAsset(IconDst, ImportAssetOptions.ForceUpdate);
            }
            var imp = AssetImporter.GetAtPath(IconDst) as TextureImporter;
            if (imp == null) { log.AppendLine("  !! sin TextureImporter"); return; }
            imp.textureType = TextureImporterType.Default;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.isReadable = false;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDst);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
            log.AppendLine("  icono por defecto -> " + IconDst);
        }
    }
}