using UnityEngine;

namespace EchoRunner
{
    public class EchoDoor : MonoBehaviour
    {
        [SerializeField] Transform leafA, leafB; [SerializeField] SpriteRenderer[] sprites; [SerializeField] Collider2D blocker; [SerializeField] Color waveColor = new(.72f, .45f, 1f);
        GridNavigator navigator; Vector3 restA, restB; bool open;
        public bool IsOpen => open;

        void Awake() { restA = leafA.localPosition; restB = leafB.localPosition; }
        public void Prepare(GridNavigator nav) { navigator = nav; nav.SetBlocked(transform.position, true); }

        public void SetOpen(bool value)
        {
            if (open == value) return; open = value; blocker.enabled = !value;
            if (navigator) navigator.SetBlocked(transform.position, !value);
            AudioManager.PlayAt(Sfx.Door, transform.position, 1f, 14f);
            if (value) EchoWaveSystem.Instance.Emit(new EchoWave { origin = transform.position, radius = 3.6f, speed = 6f, memory = 2.6f, intensity = .9f, width = .16f, color = waveColor, kind = EchoKind.Ambient, source = this });
            Tween.Kill(this); float a = value ? 0f : 1f, b = 1f - a;
            Tween.To(this, .55f, t =>
            {
                float k = Mathf.LerpUnclamped(a, b, t);
                leafA.localPosition = restA + Vector3.left * k * .42f; leafB.localPosition = restB + Vector3.right * k * .42f;
                leafA.localScale = leafB.localScale = new Vector3(1f - k * .8f, 1f, 1f);
                foreach (var s in sprites) { var c = s.color; c.a = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * .8f; s.color = c; }
            }, Ease.InOutCubic, 0f, false);
        }
    }
}
