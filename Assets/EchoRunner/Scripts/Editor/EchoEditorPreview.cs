using UnityEditor;
using UnityEngine;

namespace EchoRunner.EditorTools
{
    /// <summary>
    /// Fuera de Play enciende la luz del laberinto para poder editarlo. Con el menú se puede ver "a oscuras".
    /// Solo afecta al editor.
    /// </summary>
    [InitializeOnLoad]
    static class EchoEditorPreview
    {
        const string Key = "EchoRunner.LuzEditor", Menu_ = "Echo Runner/Iluminar laberinto en el editor";
        static readonly int Ambient = Shader.PropertyToID("_EchoAmbient");
        static EchoEditorPreview() { EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) Apply(); }; EditorApplication.delayCall += Apply; }
        static bool On { get => EditorPrefs.GetBool(Key, true); set => EditorPrefs.SetBool(Key, value); }
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Shader.SetGlobalFloat("_EchoWaveCount", 0f); Shader.SetGlobalVector(Ambient, new Vector4(.30f, .92f, 1f, On ? .85f : 0f)); SceneView.RepaintAll();
        }
        [MenuItem(Menu_)] static void Toggle() { On = !On; Apply(); }
        [MenuItem(Menu_, true)] static bool Check() { Menu.SetChecked(Menu_, On); return !EditorApplication.isPlaying; }
    }
}
