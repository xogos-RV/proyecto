using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Engade o compoñente SacoBotin (e MinixogoPulso) ao saco da praia (bolsa_almejas)
// para poder axustar os parámetros no Inspector. Se a escena non o ten, engádese só en
// execución con valores por defecto.
public static class SacoEditor
{
    [MenuItem("Patinete/Saco: engadir SacoBotin a bolsa_almejas (Playa)")]
    public static void EngadirSaco()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Sae de Play antes de engadir o SacoBotin");
            return;
        }

        Scene playa = SceneManager.GetSceneByPath("Assets/Scenes/Playa.unity");
        bool abertaPorMin = false;
        if (!playa.IsValid() || !playa.isLoaded)
        {
            playa = EditorSceneManager.OpenScene("Assets/Scenes/Playa.unity", OpenSceneMode.Additive);
            abertaPorMin = true;
        }

        GameObject saco = null;
        foreach (GameObject raiz in playa.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "bolsa_almejas") { saco = t.gameObject; break; }
            }
            if (saco != null) break;
        }

        if (saco == null)
        {
            Debug.LogWarning("Non se atopou bolsa_almejas en Playa");
            return;
        }

        if (saco.GetComponent<SacoBotin>() == null)
        {
            Undo.AddComponent<SacoBotin>(saco);
            EditorSceneManager.MarkSceneDirty(playa);
            EditorSceneManager.SaveScene(playa);
            Debug.Log("SacoBotin engadido a bolsa_almejas e escena Playa gardada");
        }
        else
        {
            Debug.Log("bolsa_almejas xa ten SacoBotin");
        }
        Selection.activeGameObject = saco;

        if (abertaPorMin && SceneManager.sceneCount > 1)
        {
            EditorSceneManager.CloseScene(playa, true);
        }
    }
}

// Animación de dor ao cortarse (Mixamo "Small Hit Reaction From The Right"):
// importa o FBX (Generic, avatar de Remy, sen loop), crea Dolor_chan.anim (sen desprazamento da
// cadeira e á súa altura) e engade ao Animator o estado "Dolor" (trigger "Dolor").
public static class DolorEditor
{
    const string Fbx = "Assets/Animations/Downloads/Dolor/Remy@Standing React Small From Right.fbx";
    const string ClipPath = "Assets/Animations/Downloads/Dolor/Dolor_chan.anim";

    [MenuItem("Patinete/Dolor: preparar clip e estado no Animator")]
    public static void Menu() { Debug.Log(Preparar()); }

    public static string Preparar()
    {
        var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
        if (imp == null) return "Non se atopou " + Fbx;
        var av = AssetDatabase.LoadAssetAtPath<Avatar>("Assets/3D_MODELS/Players/RemyGenericAvatar.asset");
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.sourceAvatar = av;
        imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips) { c.name = "Dolor"; c.loopTime = false; c.loopPose = false; c.heightFromFeet = true; }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();

        AnimationClip orixe = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__preview__"));
        if (orixe == null) return "O FBX non ten clip";

        // altura da cadeira do idle do xogador
        float alturaIdle = 0.972f;
        var idle = AssetDatabase.FindAssets("PlayerIdle t:AnimationClip").Select(g => AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(c => c != null && c.name == "PlayerIdle");
        if (idle != null)
        {
            foreach (var b in AnimationUtility.GetCurveBindings(idle))
                if (b.propertyName == "m_LocalPosition.y" && b.path.EndsWith("Hips") && b.path.Split('/').Length <= 2)
                    alturaIdle = AnimationUtility.GetEditorCurve(idle, b).Evaluate(0f);
        }

        var copia = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        bool nova = copia == null;
        if (nova) copia = new AnimationClip();
        EditorUtility.CopySerialized(orixe, copia);
        copia.name = "Dolor_chan";
        float dy = 0f, x0 = 0f, z0 = 0f;
        foreach (var b in AnimationUtility.GetCurveBindings(orixe))
        {
            if (!b.path.EndsWith("Hips") || b.path.Split('/').Length > 2) continue;
            AnimationCurve cv = AnimationUtility.GetEditorCurve(orixe, b);
            if (b.propertyName == "m_LocalPosition.y") dy = alturaIdle - cv.Evaluate(0f);
        }
        foreach (var b in AnimationUtility.GetCurveBindings(orixe))
        {
            if (!b.path.EndsWith("Hips") || b.path.Split('/').Length > 2) continue;
            if (!b.propertyName.StartsWith("m_LocalPosition")) continue;
            AnimationCurve cv = AnimationUtility.GetEditorCurve(orixe, b);
            var novo = new AnimationCurve();
            foreach (Keyframe k in cv.keys)
            {
                Keyframe n = k;
                if (b.propertyName == "m_LocalPosition.y") n.value = k.value + dy;
                else n.value = cv.Evaluate(0f); // sen desprazamento horizontal: a cadeira queda onde estaba
                if (b.propertyName != "m_LocalPosition.y") { n.inTangent = 0f; n.outTangent = 0f; }
                novo.AddKey(n);
            }
            AnimationUtility.SetEditorCurve(copia, b, novo);
        }
        var cfg = AnimationUtility.GetAnimationClipSettings(copia);
        cfg.loopTime = false; cfg.loopBlendPositionY = false; cfg.loopBlendOrientation = false; cfg.loopBlendPositionXZ = false;
        AnimationUtility.SetAnimationClipSettings(copia, cfg);
        if (nova) AssetDatabase.CreateAsset(copia, ClipPath);
        EditorUtility.SetDirty(copia);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AfogamentoAnimatorEditor.ControllerPath);
        if (controller == null) return "Non se atopou o Animator";
        if (!controller.parameters.Any(p => p.name == "Dolor")) controller.AddParameter("Dolor", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState Buscar(string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
        AnimatorState dolor = Buscar("Dolor");
        if (dolor == null) dolor = sm.AddState("Dolor", new Vector3(520, 460, 0));
        dolor.motion = copia;
        if (!sm.anyStateTransitions.Any(t => t.destinationState == dolor))
        {
            var t = sm.AddAnyStateTransition(dolor);
            t.AddCondition(AnimatorConditionMode.If, 0, "Dolor");
            t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = true;
        }
        AnimatorState escarbar = Buscar("Escarbar"), movement = Buscar("Movement");
        void Volta(AnimatorState a, AnimatorConditionMode modo)
        {
            if (a == null || dolor.transitions.Any(t => t.destinationState == a)) return;
            var t = dolor.AddTransition(a);
            t.AddCondition(modo, 0, "Escarbando");
            t.hasExitTime = true; t.exitTime = 0.92f; t.duration = 0.15f;
        }
        Volta(escarbar, AnimatorConditionMode.If);
        Volta(movement, AnimatorConditionMode.IfNot);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return $"Dolor: clip {copia.name} ({copia.length:F2} s, cadeira Y {alturaIdle:F3}, dy {dy:F3}), estado 'Dolor' co trigger 'Dolor'";
    }
}

// Fonte única da UI: Cowboy Movie SDF (a do menú). Pon Cowboy en todos os TMP_Text das escenas
// abertas que non a teñan (menos os textos de depuración da escena Patinete) e como fonte por defecto de TMP.
public static class FonteEditor
{
    [MenuItem("Patinete/Fonte: usar Cowboy en todos os textos da escena aberta")]
    public static void Menu() { Debug.Log(Aplicar()); }

    public static string Aplicar()
    {
        var cowboy = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/Cowboy Movie SDF.asset");
        if (cowboy == null) return "Non hai Cowboy Movie SDF";
        string r = "";
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.gameObject.scene.path.EndsWith("Patinete.unity")) continue;
            if ((t.fontStyle & FontStyles.UpperCase) == 0)
            {
                // o TTF de Cowboy só ten maiúsculas: as minúsculas ("kg") saen baleiras
                t.fontStyle |= FontStyles.UpperCase;
                EditorUtility.SetDirty(t);
                r += $"{t.gameObject.scene.name}/{t.name} (estilo UpperCase)\n";
            }
            if (t.font == cowboy) continue;
            string antes = t.font != null ? t.font.name : "-";
            t.font = cowboy;
            t.fontSharedMaterial = cowboy.material;
            EditorUtility.SetDirty(t);
            r += $"{t.gameObject.scene.name}/{t.name} ({antes} -> Cowboy)\n";
        }
        foreach (var sc in Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(UnityEngine.SceneManagement.SceneManager.GetSceneAt))
        {
            if (sc.isDirty) EditorSceneManager.SaveScene(sc);
        }
        var ajustes = TMP_Settings.instance;
        if (ajustes != null)
        {
            var so = new SerializedObject(ajustes);
            var prop = so.FindProperty("m_defaultFontAsset");
            if (prop != null && prop.objectReferenceValue != cowboy)
            {
                prop.objectReferenceValue = cowboy;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ajustes);
                AssetDatabase.SaveAssets();
                r += "TMP Settings: fonte por defecto = Cowboy\n";
            }
        }
        return r.Length > 0 ? r : "Todo xa usaba Cowboy";
    }
}
