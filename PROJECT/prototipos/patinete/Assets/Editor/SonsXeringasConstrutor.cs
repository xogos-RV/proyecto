using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Constrúe / actualiza a táboa de sons de Xiringas: Assets/Resources/Audio/SonsXeringas.asset
// a partir dos clips de Assets/Audio/SFX/Xeringas. Non toca escenas nin prefabs (SonsXeringas créase só).
// Se a táboa xa existe, só actualiza os clips (e engade eventos novos): conserva volumes e pitch axustados.
public static class SonsXeringasConstrutor
{
    private const string PastaClips = "Assets/Audio/SFX/Xeringas";
    private const string RutaConfig = "Assets/Resources/Audio/SonsXeringas.asset";

    private struct Def
    {
        public SomXer son; public string[] nomes; public float volume; public float pitch; public bool espacial;
        public Def(SomXer s, string[] n, float v, float p = 0.05f, bool e = false) { son = s; nomes = n; volume = v; pitch = p; espacial = e; }
    }

    private static readonly Def[] Defs =
    {
        new Def(SomXer.LanzarCarga, new[] { "sfx_lanzar_carga", "sfx_lanzar_carga_b" }, 0.8f, 0.03f),
        new Def(SomXer.LanzarSoltar, new[] { "sfx_lanzar_soltar", "sfx_lanzar_soltar_b" }, 0.8f),
        new Def(SomXer.Agarrar, new[] { "sfx_agarrar", "sfx_agarrar_b" }, 0.9f),
        new Def(SomXer.ImpactoCarne, new[] { "sfx_impacto_carne", "sfx_impacto_carne_b" }, 0.9f),
        new Def(SomXer.ImpactoParede, new[] { "sfx_impacto_parede", "sfx_impacto_parede_b" }, 0.9f),
        new Def(SomXer.ImpactoChan, new[] { "sfx_impacto_chan", "sfx_impacto_chan_b" }, 0.9f),
        new Def(SomXer.RouboCarteira, new[] { "sfx_roubo_carteira", "sfx_roubo_carteira_b" }, 0.7f),
        new Def(SomXer.PatineteChegada, new[] { "sfx_patinete_chegada", "sfx_patinete_chegada_b" }, 0.6f, 0.03f, true),
        new Def(SomXer.Pasos, new[] { "sfx_pasos", "sfx_pasos_b" }, 0.7f, 0.05f, true),
        new Def(SomXer.Ronquido, new[] { "sfx_ronquido_loop", "sfx_ronquido_b_loop" }, 1f, 0f),
        new Def(SomXer.Latido, new[] { "sfx_latido_loop", "sfx_latido_b_loop" }, 0.8f, 0f),
        new Def(SomXer.Zumbido, new[] { "sfx_zumbido_loop", "sfx_zumbido_b_loop" }, 0.22f, 0f),
        new Def(SomXer.WhooshAvance, new[] { "sfx_whoosh_avance", "sfx_whoosh_avance_b" }, 0.45f),
        new Def(SomXer.Desmaio, new[] { "sfx_desmayo", "sfx_desmayo_b" }, 0.8f, 0.03f),
        new Def(SomXer.Disparo, new[] { "sfx_disparo", "sfx_disparo_b" }, 0.5f, 0.06f, true),
        new Def(SomXer.Disparos, new[] { "sfx_disparos", "sfx_disparos_b" }, 0.6f, 0.02f),
        new Def(SomXer.Vitoria, new[] { "sfx_vitoria", "sfx_vitoria_b" }, 0.55f, 0f),
        new Def(SomXer.Derrota, new[] { "sfx_derrota", "sfx_derrota_b" }, 0.6f, 0f),
        new Def(SomXer.Moedas, new[] { "sfx_moedas", "sfx_moedas_b" }, 0.7f),
        new Def(SomXer.Billetes, new[] { "sfx_billetes", "sfx_billetes_b" }, 0.8f),
        new Def(SomXer.ArcadeMoeda, new[] { "sfx_arcade_moeda", "sfx_arcade_moeda_b" }, 0.5f, 0f),
        new Def(SomXer.ArcadeMover, new[] { "sfx_arcade_mover", "sfx_arcade_mover_b" }, 0.5f, 0f),
        new Def(SomXer.ArcadeConfirmar, new[] { "sfx_arcade_confirmar", "sfx_arcade_confirmar_b" }, 0.5f, 0f),
        new Def(SomXer.ArcadeGameOver, new[] { "sfx_arcade_gameover", "sfx_arcade_gameover_b" }, 0.5f, 0f),
        new Def(SomXer.Ambiente, new[] { "amb_rua_noite_loop", "amb_rua_noite_b_loop" }, 1f, 0f),
    };

    [MenuItem("Tools/Xeringas/Construir sons")]
    public static void Construir()
    {
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Audio")) AssetDatabase.CreateFolder("Assets/Resources", "Audio");

        SonsXeringasConfig cfg = AssetDatabase.LoadAssetAtPath<SonsXeringasConfig>(RutaConfig);
        bool nova = cfg == null;
        if (nova) { cfg = ScriptableObject.CreateInstance<SonsXeringasConfig>(); AssetDatabase.CreateAsset(cfg, RutaConfig); }

        List<SonsXeringasConfig.Entrada> lista = new List<SonsXeringasConfig.Entrada>(cfg.entradas ?? new SonsXeringasConfig.Entrada[0]);
        int ficheiros = 0, faltan = 0;
        foreach (Def d in Defs)
        {
            List<AudioClip> clips = new List<AudioClip>();
            foreach (string n in d.nomes)
            {
                string ruta = ProcurarClip(n);
                if (ruta == null) { Debug.LogWarning("[Sons] falta o clip " + n + " en " + PastaClips); faltan++; continue; }
                AjustarImportacion(ruta);
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
                if (c != null) { clips.Add(c); ficheiros++; }
            }
            SonsXeringasConfig.Entrada e = lista.Find(x => x != null && x.son == d.son);
            if (e == null)
            {
                e = new SonsXeringasConfig.Entrada { son = d.son, nome = d.son.ToString(), volume = d.volume, pitchAleatorio = d.pitch, espacial = d.espacial };
                lista.Add(e);
            }
            e.nome = d.son.ToString();
            e.clips = clips.ToArray();
        }
        cfg.entradas = lista.ToArray();
        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();
        Debug.Log("[Sons] táboa " + (nova ? "creada" : "actualizada") + ": " + cfg.entradas.Length + " eventos, " + ficheiros + " clips, " + faltan + " faltan");
    }

    private static string ProcurarClip(string nome)
    {
        foreach (string ext in new[] { ".mp3", ".wav", ".ogg" })
        {
            string r = PastaClips + "/" + nome + ext;
            if (File.Exists(r)) return r;
        }
        return null;
    }

    // Efectos curtos: descomprimidos en memoria (sen latencia); os bucles tamén, sen carga en segundo plano
    private static void AjustarImportacion(string ruta)
    {
        AudioImporter imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
        if (imp == null) return;
        AudioImporterSampleSettings s = imp.defaultSampleSettings;
        if (s.loadType == AudioClipLoadType.DecompressOnLoad && s.preloadAudioData && !imp.loadInBackground) return;
        s.loadType = AudioClipLoadType.DecompressOnLoad;
        s.preloadAudioData = true;
        imp.defaultSampleSettings = s;
        imp.loadInBackground = false;
        imp.SaveAndReimport();
    }
}
