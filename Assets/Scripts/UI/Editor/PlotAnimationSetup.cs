using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

internal static class PlotAnimationSetup
{
    [MenuItem("Filomena/Crear Animator de riego")]
    private static void CreateController()
    {
        const string folder = "Assets/Art/Animations/Resources";
        const string path = folder + "/PlotPulse.controller";
        if (System.IO.File.Exists(path) || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Art/Animations", "Resources");

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var clip = new AnimationClip { name = "Water", frameRate = 60 };
        clip.SetCurve("", typeof(Transform), "m_LocalScale.x", Pulse(1.06f));
        clip.SetCurve("", typeof(Transform), "m_LocalScale.y", Pulse(.92f));
        clip.SetCurve("", typeof(Transform), "m_LocalScale.z", Pulse(1f));
        AssetDatabase.AddObjectToAsset(clip, controller);
        var machine = controller.layers[0].stateMachine;
        var state = machine.AddState("Water");
        state.motion = clip;
        machine.defaultState = state;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssetIfDirty(controller);
    }

    private static AnimationCurve Pulse(float peak) =>
        new AnimationCurve(new Keyframe(0, 1), new Keyframe(.09f, peak), new Keyframe(.18f, 1));
}
