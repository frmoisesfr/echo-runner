using UnityEngine;

namespace EchoRunner
{
    /// <summary>Muestra una pista mientras el jugador está dentro. Texto distinto para táctil y teclado.</summary>
    public class HintZone : MonoBehaviour
    {
        [TextArea] public string touchText; [TextArea] public string keyboardText; [SerializeField] bool once = true; bool shown;
        void OnTriggerEnter2D(Collider2D o)
        {
            if (!o.CompareTag("Player") || shown && once) return; shown = true;
            bool touch = InputReader.Instance && InputReader.Instance.UsingTouch;
            GameEvents.HintRequested?.Invoke(touch || string.IsNullOrEmpty(keyboardText) ? touchText : keyboardText);
        }
    }
}
