using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

// =============================================================================
// ModelosBlender.cs - FLUXO BLENDER -> UNITY (lado Unity): exportacion e SINCRONIA
// Documentacion completa: DOCS/FLUJO_BLENDER_UNITY.md (raiz do repo)
//
// - O .blend de ASSETS/3D_MODELS/BLENDER/<escena>/<obxecto>/ e o UNICO orixinal.
// - O FBX de Assets/<Escena>/Modelos/ e un artefacto XERADO por exportar_fbx.py: nunca se edita a man.
// - Mapa .blend -> .fbx: ASSETS/SCRIPTS/general/blender/modelos_blender.json
// - Sincronia: rexistro_exportacions.json garda o SHA1 do .blend e do FBX de cada exportacion.
//   Comprobar() avisa ([Blender] ...) se o FBX falta ou non corresponde ao seu .blend: ao abrir o
//   Editor, tras cada recompilacion e co menu Tools/Blender/Comprobar desfase.
// - Tools/Blender/Exportar modelos: lanza blender -b por cada modelo e despois AssetDatabase.Refresh().
// - Importacion fixa dos FBX: ImportadorModelosBlender.cs (mesma carpeta).
// =============================================================================
// Fluxo Blender -> Unity.
// O .blend de ASSETS/3D_MODELS/BLENDER/<escena>/<obxecto>/ é o ÚNICO orixinal. Os FBX de Assets/<Escena>/Modelos/ son artefactos
// xerados por ASSETS/SCRIPTS/general/blender/exportar_fbx.py (mapa .blend -> .fbx en modelos_blender.json): non se editan a man.
// - Tools/Blender/Exportar modelos: exporta todos (blender -b, axustes fixos) e reimporta.
// - Tools/Blender/Comprobar desfase: compara o SHA1 do .blend e do FBX co rexistro da última exportación
//   (rexistro_exportacions.json, versionado). Tamén se comproba só ao abrir o Editor e tras cada recompilación.
// - Tools/Blender/Ruta de Blender...: cambia o blender.exe (EditorPrefs; por defecto o de modelos_blender.json).
[InitializeOnLoad]
public static class ModelosBlender
{
    public const string DirScripts = "ASSETS/SCRIPTS/general/blender";
    public const string BlenderPorDefecto = @"C:\Program Files\Blender Foundation\Blender 4.0\blender.exe";
    const string PrefRuta = "ModelosBlender.RutaBlender";

    [Serializable] class Modelo { public string blend; public string fbx; }
    [Serializable] class Config { public string blender; public string proxectoUnity; public Modelo[] modelos; }

    static ModelosBlender()
    {
        EditorApplication.delayCall += () => { try { Comprobar(false); } catch (Exception e) { Debug.LogWarning("[Blender] Non se puido comprobar o desfase: " + e.Message); } };
    }

    // ---------------------------------------------------------------- rutas
    static string ProxectoUnity => Path.GetDirectoryName(Application.dataPath);

    public static string RaizRepo()
    {
        string d = ProxectoUnity;
        while (!string.IsNullOrEmpty(d) && !Directory.Exists(Path.Combine(d, ".git")) && !File.Exists(Path.Combine(d, ".git")))
            d = Path.GetDirectoryName(d);
        return d;
    }

    static string DirConf => Path.Combine(RaizRepo() ?? "", DirScripts);
    static string RutaRexistro => Path.Combine(DirConf, "rexistro_exportacions.json");

    static Config LerConfig()
    {
        string f = Path.Combine(DirConf, "modelos_blender.json");
        if (!File.Exists(f)) { Debug.LogWarning("[Blender] Non existe " + f); return null; }
        return JsonUtility.FromJson<Config>(File.ReadAllText(f, Encoding.UTF8));
    }

    public static string RutaBlender()
    {
        string p = EditorPrefs.GetString(PrefRuta, "");
        if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
        Config c = LerConfig();
        if (c != null && !string.IsNullOrEmpty(c.blender) && File.Exists(c.blender)) return c.blender;
        return BlenderPorDefecto;
    }

    static string Sha1(string ruta)
    {
        using (var s = File.OpenRead(ruta)) using (var h = SHA1.Create())
        {
            var sb = new StringBuilder();
            foreach (byte b in h.ComputeHash(s)) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }

    // le "clave": { ... "campo": "valor" ... } do rexistro (JSON simple escrito por exportar_fbx.py)
    static string LerRexistro(string texto, string clave, string campo)
    {
        if (texto == null) return null;
        int i = texto.IndexOf("\"" + clave + "\"", StringComparison.Ordinal);
        if (i < 0) return null;
        int fin = texto.IndexOf('}', i);
        string bloque = fin > i ? texto.Substring(i, fin - i) : texto.Substring(i);
        Match m = Regex.Match(bloque, "\"" + campo + "\"\\s*:\\s*\"([^\"]*)\"");
        return m.Success ? m.Groups[1].Value : null;
    }

    // ---------------------------------------------------------------- comprobar desfase
    [MenuItem("Tools/Blender/Comprobar desfase")]
    static void MenuComprobar() => Debug.Log("[Blender] " + Comprobar(true));

    // Devolve un resumo; avisa con LogWarning de cada FBX que falte ou estea desfasado
    public static string Comprobar(bool informarOk)
    {
        Config c = LerConfig();
        if (c == null || c.modelos == null) return "sen modelos_blender.json";
        string raiz = RaizRepo();
        string rex = File.Exists(RutaRexistro) ? File.ReadAllText(RutaRexistro, Encoding.UTF8) : null;
        int ok = 0, mal = 0;
        foreach (Modelo m in c.modelos)
        {
            string blend = Path.Combine(raiz, m.blend), fbx = Path.Combine(ProxectoUnity, m.fbx);
            string motivo = null;
            if (!File.Exists(blend)) motivo = "falta o orixinal " + m.blend;
            else if (!File.Exists(fbx)) motivo = "falta o FBX " + m.fbx;
            else
            {
                string rb = LerRexistro(rex, m.blend, "blend_sha1"), rf = LerRexistro(rex, m.blend, "fbx_sha1");
                if (rb == null)
                {
                    if (File.GetLastWriteTimeUtc(blend) > File.GetLastWriteTimeUtc(fbx)) motivo = "sen rexistro de exportación e o .blend é máis novo ca o FBX";
                }
                else if (rb != Sha1(blend)) motivo = "o .blend cambiou dende a última exportación (FBX DESACTUALIZADO)";
                else if (rf != null && rf != Sha1(fbx)) motivo = "o FBX non é o que se exportou (editouse a man ou é doutra exportación)";
            }
            if (motivo == null) ok++;
            else { mal++; Debug.LogWarning("[Blender] " + m.fbx + ": " + motivo + ". Exporta con Tools/Blender/Exportar modelos (ou " + DirScripts + "/exportar_fbx.ps1)."); }
        }
        string r = "modelos ao día: " + ok + ", desfasados ou sen FBX: " + mal;
        if (informarOk && mal == 0) Debug.Log("[Blender] Todos os FBX están ao día cos .blend (" + ok + ").");
        return r;
    }

    // ---------------------------------------------------------------- exportar
    [MenuItem("Tools/Blender/Exportar modelos")]
    static void MenuExportar() => Debug.Log("[Blender] " + ExportarTodos());

    [MenuItem("Tools/Blender/Ruta de Blender...")]
    static void MenuRuta()
    {
        string actual = RutaBlender();
        string p = EditorUtility.OpenFilePanel("blender.exe", File.Exists(actual) ? Path.GetDirectoryName(actual) : "", "exe");
        if (!string.IsNullOrEmpty(p)) { EditorPrefs.SetString(PrefRuta, p); Debug.Log("[Blender] Ruta de Blender: " + p); }
    }

    // soModelo: nome do .blend sen extensión (ou ruta do .blend/.fbx do mapa); null = todos
    public static string ExportarTodos(string soModelo = null)
    {
        Config c = LerConfig();
        if (c == null || c.modelos == null) return "sen modelos_blender.json";
        string blender = RutaBlender();
        if (!File.Exists(blender)) return "non existe Blender en " + blender + " (Tools/Blender/Ruta de Blender...)";
        string raiz = RaizRepo(), py = Path.Combine(DirConf, "exportar_fbx.py");
        int feitos = 0, fallos = 0;
        var sb = new StringBuilder();
        try
        {
            for (int i = 0; i < c.modelos.Length; i++)
            {
                Modelo m = c.modelos[i];
                string nome = Path.GetFileNameWithoutExtension(m.blend);
                if (!string.IsNullOrEmpty(soModelo) && soModelo != nome && soModelo != m.blend && soModelo != m.fbx) continue;
                string blend = Path.Combine(raiz, m.blend), fbx = Path.Combine(ProxectoUnity, m.fbx);
                EditorUtility.DisplayProgressBar("Blender -> FBX", m.blend, (float)i / c.modelos.Length);
                if (!File.Exists(blend)) { fallos++; sb.Append(" falta " + m.blend + ";"); continue; }
                var psi = new ProcessStartInfo(blender,
                    "-b \"" + blend + "\" --factory-startup --python-exit-code 1 --python \"" + py + "\" -- \"" + fbx + "\" \"" + RutaRexistro + "\" \"" + m.blend + "\"")
                { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                using (Process p = Process.Start(psi))
                {
                    var err = new StringBuilder();
                    p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (err) err.AppendLine(e.Data); };
                    p.BeginErrorReadLine();
                    string saida = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(300000)) { p.Kill(); fallos++; sb.Append(" tempo esgotado en " + nome + ";"); continue; }
                    if (p.ExitCode != 0 || !saida.Contains("EXPORTADO_FBX"))
                    {
                        fallos++; sb.Append(" erro en " + nome + ";");
                        Debug.LogError("[Blender] Erro exportando " + m.blend + " (código " + p.ExitCode + "):\n" + saida + "\n" + err);
                    }
                    else feitos++;
                }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        AssetDatabase.Refresh();
        string r = "exportados " + feitos + ", fallos " + fallos + "." + sb + " " + Comprobar(false);
        return r;
    }
}
