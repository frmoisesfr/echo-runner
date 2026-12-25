using UnityEngine;

namespace EchoRunner
{
    /// <summary>Acceso global a un sistema que vive en la escena (grupo "SISTEMAS" de la Hierarchy).</summary>
    [DefaultExecutionOrder(-100)]
    public abstract class SceneSingleton<T> : MonoBehaviour where T : SceneSingleton<T>
    {
        public static T Instance { get; private set; }
        protected virtual void Awake() { Instance = (T)this; }
        protected virtual void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
