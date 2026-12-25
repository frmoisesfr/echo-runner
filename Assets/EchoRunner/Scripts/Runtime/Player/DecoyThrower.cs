using UnityEngine;

namespace EchoRunner
{
    /// <summary>Lanza un señuelo que suena lejos del jugador y atrae a los enemigos.</summary>
    public class DecoyThrower : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] DecoyBeacon decoyPrefab;
        [SerializeField] LayerMask wallMask;
        InputReader input;
        public int Count { get; private set; }

        void Start() { input = InputReader.Instance; if (input) input.DecoyPressed += Throw; }
        void OnDestroy() { if (input) input.DecoyPressed -= Throw; }
        public void SetCount(int n) { Count = n; GameEvents.DecoysChanged?.Invoke(Count); }

        void Throw()
        {
            if (!player.ControlEnabled || Time.timeScale == 0f) return;
            if (Count <= 0) { AudioManager.Play(Sfx.Empty, .7f); return; }
            SetCount(Count - 1);
            float range = player.Config.decoyRange;
            var hit = Physics2D.CircleCast(player.Position, .15f, player.Facing, range, wallMask);
            Vector2 target = player.Position + player.Facing * (hit ? Mathf.Max(0f, hit.distance - .05f) : range);
            var d = Instantiate(decoyPrefab, player.Position, Quaternion.identity, LevelManager.Instance.DynamicRoot);
            d.Launch(target, player.Config);
            AudioManager.Play(Sfx.DecoyThrow);
        }
    }
}
