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
    /// Build Windows x64 y Android APK del arcade "Non me xiringues". Constructor y Publicacion.
    /// Solo ArcadeXeringas + Xeringas. Cambia productName/backend/ajustes temporalmente y los restaura en finally.
    /// No toca la lista de escenas de Build Settings (las escenas se pasan en BuildPlayerOptions).
    public static class BuildArcadeXiringas
    {
        public const string Producto = "Non me xiringues"; // productName temporal (titulo visible y carpeta de guardado)
        public const string Exe = "NonMeXiringues";
        const string OutDir = "builds/NonMeXiringues_Win64";
        const string OutDirAndroid = "builds/NonMeXiringues_Android";
        const string ApkName = "NonMeXiringues.apk";
        const string NoDist = "NonMeXiringues_NoDistribuir";
        const string ResultFile = "builds/NonMeXiringues_build_result.txt";
        const string ResultFileAndroid = "builds/NonMeXiringues_Android_build_result.txt";
        static readonly string[] Escenas = { "Assets/Scenes/ArcadeXeringas.unity", "Assets/Scenes/Xeringas.unity" };

        [MenuItem("Publicacion/Build Non me xiringues Win64 (IL2CPP)")]
        static void MenuIl2cpp() { Programar(ScriptingImplementation.IL2CPP); }

        [MenuItem("Publicacion/Build Non me xiringues Win64 (Mono)")]
        static void MenuMono() { Programar(ScriptingImplementation.Mono2x); }

        [MenuItem("Publicacion/Build Non me xiringues Android (APK)")]
        public static void ProgramarAndroid()
        {
            Directory.CreateDirectory("builds");
            File.WriteAllText(ResultFileAndroid, "EN CURSO Android IL2CPP ARM64 " + DateTime.Now.ToString("s") + "\n");
            EditorApplication.delayCall += () => BuildAndroidApk();
        }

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
            string verOrigWin = PlayerSettings.bundleVersion;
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
                PlayerSettings.bundleVersion = "1.2.5";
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
                PlayerSettings.bundleVersion = verOrigWin;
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

        public static void BuildAndroidApk()
        {
            var log = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { File.WriteAllText(ResultFileAndroid, "FIN Cancelado: Editor en Play\n"); return; }
            foreach (var e in Escenas) if (!File.Exists(e)) { File.WriteAllText(ResultFileAndroid, "FIN Falta escena " + e + "\n"); return; }

            var nbt = NamedBuildTarget.Android;
            var origTarget = EditorUserBuildSettings.activeBuildTarget;
            var origGroup = BuildPipeline.GetBuildTargetGroup(origTarget);
            bool origAppBundle = EditorUserBuildSettings.buildAppBundle;
            string origProd = PlayerSettings.productName;
            string origComp = PlayerSettings.companyName;
            string origAppId = PlayerSettings.GetApplicationIdentifier(nbt);
            string origBundleVer = PlayerSettings.bundleVersion;
            int origVerCode = PlayerSettings.Android.bundleVersionCode;
            var origOrient = PlayerSettings.defaultInterfaceOrientation;
            bool origPortrait = PlayerSettings.allowedAutorotateToPortrait;
            bool origPortraitDown = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            bool origLandLeft = PlayerSettings.allowedAutorotateToLandscapeLeft;
            bool origLandRight = PlayerSettings.allowedAutorotateToLandscapeRight;
            var origMinSdk = PlayerSettings.Android.minSdkVersion;
            var origTargetSdk = PlayerSettings.Android.targetSdkVersion;
            var origBackend = PlayerSettings.GetScriptingBackend(nbt);
            var origArch = PlayerSettings.Android.targetArchitectures;
            var origStrip = PlayerSettings.GetManagedStrippingLevel(nbt);
            var origCfg = PlayerSettings.GetIl2CppCompilerConfiguration(nbt);

            var t0 = DateTime.Now;
            BuildReport rep = null;
            string excepcion = null;
            string apkPath = OutDirAndroid + "/" + ApkName;
            string apkCopyPath = "builds/" + ApkName;

            try
            {
                Directory.CreateDirectory(OutDirAndroid);
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.productName = Producto;
                PlayerSettings.companyName = "Vayapedal";
                PlayerSettings.SetApplicationIdentifier(nbt, "com.vayapedal.nonmexiringues");
                PlayerSettings.bundleVersion = "1.2.5";
                PlayerSettings.Android.bundleVersionCode = 10205;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
                PlayerSettings.SetScriptingBackend(nbt, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetManagedStrippingLevel(nbt, ManagedStrippingLevel.Low);
                PlayerSettings.SetIl2CppCompilerConfiguration(nbt, Il2CppCompilerConfiguration.Release);

                var opt = new BuildPlayerOptions
                {
                    scenes = Escenas,
                    locationPathName = apkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                };
                rep = BuildPipeline.BuildPlayer(opt);

                if (rep != null && rep.summary.result == BuildResult.Succeeded && File.Exists(apkPath))
                {
                    File.Copy(apkPath, apkCopyPath, true);
                }
            }
            catch (Exception ex) { excepcion = ex.ToString(); }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = origAppBundle;
                PlayerSettings.productName = origProd;
                PlayerSettings.companyName = origComp;
                PlayerSettings.SetApplicationIdentifier(nbt, origAppId);
                PlayerSettings.bundleVersion = origBundleVer;
                PlayerSettings.Android.bundleVersionCode = origVerCode;
                PlayerSettings.defaultInterfaceOrientation = origOrient;
                PlayerSettings.allowedAutorotateToPortrait = origPortrait;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = origPortraitDown;
                PlayerSettings.allowedAutorotateToLandscapeLeft = origLandLeft;
                PlayerSettings.allowedAutorotateToLandscapeRight = origLandRight;
                PlayerSettings.Android.minSdkVersion = origMinSdk;
                PlayerSettings.Android.targetSdkVersion = origTargetSdk;
                PlayerSettings.SetScriptingBackend(nbt, origBackend);
                PlayerSettings.Android.targetArchitectures = origArch;
                PlayerSettings.SetManagedStrippingLevel(nbt, origStrip);
                PlayerSettings.SetIl2CppCompilerConfiguration(nbt, origCfg);
                if (EditorUserBuildSettings.activeBuildTarget != origTarget)
                {
                    EditorUserBuildSettings.SwitchActiveBuildTarget(origGroup, origTarget);
                }
                AssetDatabase.SaveAssets();
            }

            var dur = DateTime.Now - t0;
            log.AppendLine("target: Android (IL2CPP, ARM64, minSdk 23, targetSdk 34)");
            log.AppendLine("restaurado: target=" + EditorUserBuildSettings.activeBuildTarget + ", productName=" + PlayerSettings.productName + ", companyName=" + PlayerSettings.companyName + ", orient=" + PlayerSettings.defaultInterfaceOrientation);
            log.AppendLine("duracion: " + dur.ToString(@"hh\:mm\:ss"));
            if (excepcion != null) log.AppendLine("EXCEPCION: " + excepcion);
            if (rep != null)
            {
                var s = rep.summary;
                long apkBytes = File.Exists(apkPath) ? new FileInfo(apkPath).Length : 0;
                log.AppendLine("resultado: " + s.result);
                log.AppendLine("errores: " + s.totalErrors + "  avisos: " + s.totalWarnings);
                log.AppendLine("apk bytes: " + apkBytes + " (" + (apkBytes / 1048576.0).ToString("0.00") + " MB)");
                log.AppendLine("ruta: " + Path.GetFullPath(apkPath));
                log.AppendLine("copia: " + Path.GetFullPath(apkCopyPath));
                var msgs = rep.steps.SelectMany(st => st.messages).ToList();
                foreach (var m in msgs.Where(m => m.type == LogType.Error || m.type == LogType.Exception).Take(30)) log.AppendLine("E: " + m.content.Split('\n')[0]);
                foreach (var g in msgs.Where(m => m.type == LogType.Warning).GroupBy(m => m.content.Split('\n')[0]).Take(40)) log.AppendLine("W(" + g.Count() + "): " + g.Key);
            }
            File.WriteAllText(ResultFileAndroid, "FIN\n" + log);
            Debug.Log("[BuildArcade Android Non me xiringues]\n" + log);
        }
    }
}
