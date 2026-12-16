using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Publicacion
{
    /// Build Windows x64 del arcade "Non me xiringues" (Steam). Constructor y Publicacion, 15 dic 2026.
    /// Solo ArcadeXeringas + Xeringas. Cambia productName/backend temporalmente y lo restaura en finally.
    /// No toca la lista de escenas de Build Settings (las escenas se pasan en BuildPlayerOptions).
    public static class BuildArcadeXiringas
    {
        public const string Producto = "Non me xiringues"; // productName temporal (titulo visible y carpeta de guardado)
        public const string Exe = "NonMeXiringues";
        const string OutDir = "builds/NonMeXiringues_Win64";
        const string NoDist = "NonMeXiringues_NoDistribuir";
        const string ResultFile = "builds/NonMeXiringues_build_result.txt";
        static readonly string[] Escenas = { "Assets/Scenes/ArcadeXeringas.unity", "Assets/Scenes/Xeringas.unity" };

        [MenuItem("Publicacion/Build Non me xiringues Win64 (IL2CPP)")]
        static void MenuIl2cpp() { Programar(ScriptingImplementation.IL2CPP); }

        [MenuItem("Publicacion/Build Non me xiringues Win64 (Mono)")]
        static void MenuMono() { Programar(ScriptingImplementation.Mono2x); }

        // Se lanza en delayCall para que la llamada del CLI vuelva enseguida.
        static void Programar(ScriptingImplementation b)
        {
            Directory.CreateDirectory("builds");
            File.WriteAllText(ResultFile, "EN CURSO " + b + " " + DateTime.Now.ToString("s") + "\n");
            EditorApplication.delayCall += () => Build(b);
        }

        public static void Build(ScriptingImplementation backend)
        {
            var log = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { File.WriteAllText(ResultFile, "FIN Cancelado: Editor en Play\n"); return; }
            foreach (var e in Escenas) if (!File.Exists(e)) { File.WriteAllText(ResultFile, "FIN Falta escena " + e + "\n"); return; }

            var nbt = NamedBuildTarget.Standalone;
            string prodOrig = PlayerSettings.productName;
            var backendOrig = PlayerSettings.GetScriptingBackend(nbt);
            var stripOrig = PlayerSettings.GetManagedStrippingLevel(nbt);
            var cfgOrig = PlayerSettings.GetIl2CppCompilerConfiguration(nbt);
            var t0 = DateTime.Now;
            BuildReport rep = null;
            string excepcion = null;
            try
            {
                PlayerSettings.productName = Producto;
                PlayerSettings.SetScriptingBackend(nbt, backend);
                if (backend == ScriptingImplementation.IL2CPP)
                {
                    PlayerSettings.SetManagedStrippingLevel(nbt, ManagedStrippingLevel.Low);
                    PlayerSettings.SetIl2CppCompilerConfiguration(nbt, Il2CppCompilerConfiguration.Release);
                }
                var opt = new BuildPlayerOptions
                {
                    scenes = Escenas,
                    locationPathName = OutDir + "/" + Exe + ".exe",
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None
                };
                rep = BuildPipeline.BuildPlayer(opt);
            }
            catch (Exception ex) { excepcion = ex.ToString(); }
            finally
            {
                PlayerSettings.productName = prodOrig;
                PlayerSettings.SetScriptingBackend(nbt, backendOrig);
                PlayerSettings.SetManagedStrippingLevel(nbt, stripOrig);
                PlayerSettings.SetIl2CppCompilerConfiguration(nbt, cfgOrig);
                AssetDatabase.SaveAssets();
            }

            // Mover lo que no se distribuye (simbolos de Burst e intermedios de IL2CPP) fuera de la carpeta que se sube.
            try
            {
                foreach (var d in Directory.GetDirectories(OutDir, "*_DoNotShip").Concat(Directory.GetDirectories(OutDir, "*_ButDontShipItWithYourGame")))
                {
                    string dst = Path.Combine("builds", NoDist, Path.GetFileName(d));
                    if (Directory.Exists(dst)) Directory.Delete(dst, true);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    Directory.Move(d, dst);
                }
            }
            catch (Exception ex) { log.AppendLine("aviso DoNotShip: " + ex.Message); }

            var dur = DateTime.Now - t0;
            log.Insert(0, "");
            log.AppendLine("backend: " + backend + " (restaurado a " + backendOrig + ", productName restaurado a " + PlayerSettings.productName + ")");
            log.AppendLine("duracion: " + dur.ToString(@"hh\:mm\:ss"));
            if (excepcion != null) log.AppendLine("EXCEPCION: " + excepcion);
            if (rep != null)
            {
                var s = rep.summary;
                long carpeta = Directory.Exists(OutDir) ? new DirectoryInfo(OutDir).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0;
                log.AppendLine("resultado: " + s.result);
                log.AppendLine("errores: " + s.totalErrors + "  avisos: " + s.totalWarnings);
                log.AppendLine("tamano carpeta: " + (carpeta / 1048576.0).ToString("0.0") + " MB");
                log.AppendLine("ruta: " + Path.GetFullPath(OutDir));
                var msgs = rep.steps.SelectMany(st => st.messages).ToList();
                foreach (var m in msgs.Where(m => m.type == LogType.Error || m.type == LogType.Exception).Take(30)) log.AppendLine("E: " + m.content.Split('\n')[0]);
                foreach (var g in msgs.Where(m => m.type == LogType.Warning).GroupBy(m => m.content.Split('\n')[0]).Take(40)) log.AppendLine("W(" + g.Count() + "): " + g.Key);
            }
            File.WriteAllText(ResultFile, "FIN\n" + log);
            Debug.Log("[BuildArcade Non me xiringues]\n" + log);
        }
    }
}
