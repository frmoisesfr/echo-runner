using UnityEngine;

namespace EchoRunner
{
    /// <summary>Al emitir un eco, la forma de la onda sonora se dibuja a ambos lados del protagonista.</summary>
    public class PulseWaveform : MonoBehaviour
    {
        [SerializeField] PlayerController player; [SerializeField] LineRenderer left, right; [SerializeField] float duration = 1.1f, reach = 2.1f, chargedReach = 3.4f, height = .6f, gap = .42f;
        const int Points = 72; readonly Vector3[] a = new Vector3[Points], b = new Vector3[Points]; float t = 1f, length, power;

        void Awake() { left.positionCount = right.positionCount = Points; left.useWorldSpace = right.useWorldSpace = false; Hide(); }
        void OnEnable() => GameEvents.PulseEmitted += Play;
        void OnDisable() { GameEvents.PulseEmitted -= Play; Hide(); }
        void Hide() { t = 1f; left.enabled = right.enabled = false; }
        void Play(bool charged) { t = 0f; length = charged ? chargedReach : reach; power = charged ? 1f : .7f; left.enabled = right.enabled = true; }

        void LateUpdate()
        {
            if (t >= 1f) return; t += Time.deltaTime / duration; if (t >= 1f) { Hide(); return; }
            float open = 1f - Mathf.Pow(1f - t, 4f), fade = 1f - t * t, time = Time.time * 26f;
            for (int i = 0; i < Points; i++)
            {
                float k = i / (Points - 1f), x = gap + k * length * open, envelope = Mathf.Sin(Mathf.Pow(1f - k, 1.4f) * Mathf.PI) * (1f - k * .5f);
                float wave = Mathf.Sin(k * 74f - time) * (.55f + .45f * Mathf.Sin(k * 23f + 1.3f)) * (.6f + .4f * Mathf.Sin(k * 9f - time * .3f)); float y = wave * envelope * height * power * (1f - t * .6f);
                a[i] = new Vector3(-x, y); b[i] = new Vector3(x, y);
            }
            left.SetPositions(a); right.SetPositions(b); var c = player.WaveColor; c.a = fade; var end = c; end.a = fade * .15f; left.startColor = right.startColor = c; left.endColor = right.endColor = end;
        }
    }
}
