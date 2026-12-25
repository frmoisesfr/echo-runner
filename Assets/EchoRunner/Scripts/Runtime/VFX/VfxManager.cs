using UnityEngine;

namespace EchoRunner
{
    public enum VfxId { PulseSparks, ShardBurst, HitBurst, PortalBurst }

    /// <summary>Reserva de partículas y anillos: nada se crea ni se destruye durante la partida.</summary>
    public class VfxManager : SceneSingleton<VfxManager>
    {
        [System.Serializable] public struct Entry { public VfxId id; public ParticleSystem prefab; public int count; }
        [SerializeField] Entry[] effects; [SerializeField] VfxRing ringPrefab; [SerializeField] int ringCount = 12;
        ParticleSystem[][] pools; int[] cursor; VfxRing[] rings; int ringCursor;

        protected override void Awake()
        {
            base.Awake(); int n = System.Enum.GetValues(typeof(VfxId)).Length; pools = new ParticleSystem[n][]; cursor = new int[n];
            foreach (var e in effects) { var p = new ParticleSystem[e.count]; for (int i = 0; i < e.count; i++) p[i] = Instantiate(e.prefab, transform); pools[(int)e.id] = p; }
            rings = new VfxRing[ringCount]; for (int i = 0; i < ringCount; i++) { rings[i] = Instantiate(ringPrefab, transform); rings[i].gameObject.SetActive(false); }
        }

        public static void Spawn(VfxId id, Vector2 pos, Color color)
        {
            if (!Instance) return; var pool = Instance.pools[(int)id]; if (pool == null) return; int i = Instance.cursor[(int)id]; Instance.cursor[(int)id] = (i + 1) % pool.Length;
            var ps = pool[i]; ps.transform.position = pos; var main = ps.main; main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, .6f)); ps.Clear(); ps.Play();
        }

        public static void Ring(Vector2 pos, float radius, float time, Color color)
        {
            if (!Instance) return; var r = Instance.rings[Instance.ringCursor]; Instance.ringCursor = (Instance.ringCursor + 1) % Instance.rings.Length; r.Play(pos, radius, time, color);
        }
    }
}
