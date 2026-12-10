using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Prepara no Animator do xogador da praia o oco para a animación de afogarse:
// - parámetro Trigger "Afogarse" (o que lanza PlayerControllerPlaya ao afogarse)
// - estado "Afogamento" (Any State -> Afogamento con Afogarse)
// Mentres non haxa clip de Mixamo úsase de reserva Floating.anim (bracea no aire,
// parece loitar na auga) e despois PlayerControllerPlaya lanza "Muerte".
// Para poñer o clip bo: selecciona o clip (dentro do FBX) no Project e usa
// "Patinete/Afogamento: usar o clip seleccionado".
// Tamén prepara o andar pola auga:
// - parámetros "EnAgua" (Bool) e "VelocidadeAgua" (Float, multiplicador de velocidade)
// - estado "AndarAgua" (Movement <-> AndarAgua segundo EnAgua). De reserva usa a
//   mesma blend tree de Movement ralentizada con VelocidadeAgua. Co clip de Mixamo
//   ("Patinete/Auga: usar o clip seleccionado para AndarAgua") monta unha blend tree
//   PlayerIdle -> clip de andar pola auga.
public static class AfogamentoAnimatorEditor
{
    public const string ControllerPath = "Assets/Animations/Player/PlayerAnimController.controller";
    public const string ClipReservaPath = "Assets/Animations/Player/Floating.anim";
    public const string Parametro = "Afogarse";
    public const string Estado = "Afogamento";

    public const string EstadoAgua = "AndarAgua";

    [MenuItem("Patinete/Auga: preparar estado AndarAgua no Animator")]
    public static void PrepararAguaMenu()
    {
        Debug.Log(PrepararAgua(null));
    }

    [MenuItem("Patinete/Auga: usar o clip seleccionado para AndarAgua")]
    public static void UsarAguaSeleccionadoMenu()
    {
        AnimationClip clip = ClipSeleccionado();
        if (clip == null)
        {
            EditorUtility.DisplayDialog("AndarAgua", "Selecciona no Project un AnimationClip (ou o FBX que o contén).", "Vale");
            return;
        }
        Debug.Log(PrepararAgua(clip));
    }

    public static string PrepararAgua(AnimationClip clipAgua)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) return "Non se atopou " + ControllerPath;

        if (!controller.parameters.Any(p => p.name == "EnAgua"))
            controller.AddParameter("EnAgua", AnimatorControllerParameterType.Bool);
        if (!controller.parameters.Any(p => p.name == "VelocidadeAgua"))
        {
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "VelocidadeAgua", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
            });
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState Buscar(string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
        AnimatorState movement = Buscar("Movement");
        AnimatorState escarbar = Buscar("Escarbar");
        AnimatorState caendo = Buscar("Falling Idle");
        if (movement == null) return "Non hai estado Movement";

        AnimatorState agua = Buscar(EstadoAgua);
        if (agua == null)
        {
            agua = sm.AddState(EstadoAgua, new Vector3(300, 260, 0));
        }

        if (clipAgua != null)
        {
            // Blend tree propia: parado (o idle de Movement) -> andar pola auga
            Motion idle = null;
            if (movement.motion is BlendTree btMov && btMov.children.Length > 0) idle = btMov.children[0].motion;
            var bt = new BlendTree { name = "AndarAguaTree", blendParameter = "Movement", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(bt, controller);
            if (idle != null) bt.AddChild(idle, 0f);
            bt.AddChild(clipAgua, 0.5f);
            bt.AddChild(clipAgua, 1f);
            agua.motion = bt;
            agua.speedParameterActive = false;
        }
        else if (agua.motion == null)
        {
            agua.motion = movement.motion; // reserva: andar normal ralentizado
            agua.speedParameter = "VelocidadeAgua";
            agua.speedParameterActive = true;
        }

        void Transicion(AnimatorState de, AnimatorState a, string param, AnimatorConditionMode modo)
        {
            if (de == null || a == null) return;
            if (de.transitions.Any(t => t.destinationState == a && t.conditions.Any(c => c.parameter == param && c.mode == modo))) return;
            var t = de.AddTransition(a);
            t.AddCondition(modo, 0, param);
            t.hasExitTime = false;
            t.duration = 0.25f;
        }
        Transicion(movement, agua, "EnAgua", AnimatorConditionMode.If);
        Transicion(agua, movement, "EnAgua", AnimatorConditionMode.IfNot);
        Transicion(agua, escarbar, "Escarbando", AnimatorConditionMode.If);
        Transicion(agua, caendo, "isGrounded", AnimatorConditionMode.IfNot);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return $"Animator: estado '{EstadoAgua}' con motion '{(agua.motion != null ? agua.motion.name : "ningún")}', parámetros EnAgua / VelocidadeAgua";
    }

    [MenuItem("Patinete/Afogamento: preparar estado no Animator")]
    public static void PrepararMenu()
    {
        Debug.Log(Preparar(null));
    }

    [MenuItem("Patinete/Afogamento: usar o clip seleccionado")]
    public static void UsarSeleccionadoMenu()
    {
        AnimationClip clip = ClipSeleccionado();
        if (clip == null)
        {
            EditorUtility.DisplayDialog("Afogamento", "Selecciona no Project un AnimationClip (ou o FBX que o contén).", "Vale");
            return;
        }
        Debug.Log(Preparar(clip));
    }

    private static AnimationClip ClipSeleccionado()
    {
        if (Selection.activeObject is AnimationClip c) return c;
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (string.IsNullOrEmpty(path)) return null;
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(a => !a.name.StartsWith("__preview__"));
    }

    // clip == null: só crea o que falte (co clip de reserva se o estado non ten ningún)
    public static string Preparar(AnimationClip clip)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) return "Non se atopou " + ControllerPath;

        if (!controller.parameters.Any(p => p.name == Parametro))
        {
            controller.AddParameter(Parametro, AnimatorControllerParameterType.Trigger);
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState estado = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == Estado);
        if (estado == null)
        {
            estado = sm.AddState(Estado, new Vector3(520, 380, 0));
        }

        if (clip != null)
        {
            estado.motion = clip;
        }
        else if (estado.motion == null)
        {
            estado.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipReservaPath);
        }

        bool ten = sm.anyStateTransitions.Any(t => t.destinationState == estado
            && t.conditions.Any(c => c.parameter == Parametro));
        if (!ten)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(estado);
            t.AddCondition(AnimatorConditionMode.If, 0, Parametro);
            t.hasExitTime = false;
            t.duration = 0.2f;
            t.canTransitionToSelf = false;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return $"Animator: estado '{Estado}' con motion '{(estado.motion != null ? estado.motion.name : "ningún")}', trigger '{Parametro}'";
    }
}

// Pataleo mentres a burbulla conta atrás (parámetro Bool "Pataleando"):
// AndarAgua -> Afogamento cando Pataleando; Afogamento -> AndarAgua / Movement se deixa
// de estar mergullado. A velocidade do estado Afogamento multiplícase por VelocidadeAgua
// (PlayerControllerPlaya pon velocidadePatalexo, ~1,9).
public static class PataleoAnimatorEditor
{
    [MenuItem("Patinete/Afogamento: pataleo coa burbulla (Pataleando)")]
    public static void Menu()
    {
        Debug.Log(Preparar());
    }

    public static string Preparar()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AfogamentoAnimatorEditor.ControllerPath);
        if (controller == null) return "Non se atopou o Animator";
        if (!controller.parameters.Any(p => p.name == "Pataleando"))
            controller.AddParameter("Pataleando", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState Buscar(string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
        AnimatorState afog = Buscar("Afogamento");
        AnimatorState agua = Buscar("AndarAgua");
        AnimatorState mov = Buscar("Movement");
        if (afog == null || agua == null) return "Faltan estados Afogamento / AndarAgua";

        afog.speedParameter = "VelocidadeAgua";
        afog.speedParameterActive = true;

        void Trans(AnimatorState de, AnimatorState a, AnimatorConditionMode modo)
        {
            if (de == null || a == null) return;
            if (de.transitions.Any(t => t.destinationState == a && t.conditions.Any(c => c.parameter == "Pataleando" && c.mode == modo))) return;
            var t = de.AddTransition(a);
            t.AddCondition(modo, 0, "Pataleando");
            t.hasExitTime = false;
            t.duration = 0.25f;
        }
        Trans(agua, afog, AnimatorConditionMode.If);
        Trans(mov, afog, AnimatorConditionMode.If);
        Trans(afog, agua, AnimatorConditionMode.IfNot);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return "Animator: Pataleando -> Afogamento (" + (afog.motion ? afog.motion.name : "sen clip") + "), velocidade x VelocidadeAgua";
    }
}
