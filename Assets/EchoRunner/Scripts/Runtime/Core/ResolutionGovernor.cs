using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EchoRunner
{
    /// <summary>
    /// Mantiene la imagen a resolución nativa y solo baja la del mundo si el dispositivo no llega a los fotogramas.
    /// La interfaz se dibuja siempre a resolución completa.
    /// </summary>
    public class ResolutionGovernor : MonoBehaviour
    {
        [SerializeField, Range(.5f, 1f)] float minScale = .6f; [SerializeField] float slowMs = 24f, fastMs = 18f, window = 2f;
        UniversalRenderPipelineAsset asset; float original, time; int frames, drops; float cooldown = 4f;
        public float Scale => asset ? asset.renderScale : 1f;

        void OnEnable() { asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (asset) original = asset.renderScale; }
        void OnDisable() { if (asset) asset.renderScale = original; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; if (!asset || Application.isEditor || dt > .25f) return;   // ignora cargas y pestañas en segundo plano
            if (cooldown > 0f) { cooldown -= dt; return; }
            time += dt; frames++; if (time < window) return;
            float ms = time / frames * 1000f; time = 0f; frames = 0;
            if (ms > slowMs && asset.renderScale > minScale) { asset.renderScale = Mathf.Max(minScale, asset.renderScale - .15f); drops++; cooldown = 1f; }
            else if (ms < fastMs && asset.renderScale < original && drops < 3) { asset.renderScale = Mathf.Min(original, asset.renderScale + .15f); cooldown = 8f; }
        }
    }
}
