using UnityEngine;

namespace EchoRunner
{
    /// <summary>Música adaptativa (calma ↔ persecución) y efectos con reserva de fuentes y paneo por posición.</summary>
    public class AudioManager : SceneSingleton<AudioManager>
    {
        [SerializeField] AudioLibrary library; [SerializeField] AudioSource ambientSource, chaseSource, chargeSource; [SerializeField] AudioSource[] pool;
        AudioLibrary.Entry[] map; int next; float chaseMix, duck = 1f, heartbeat; ThreatLevel threat;
        readonly float[] lastPlayed = new float[32];

        protected override void Awake()
        {
            base.Awake();
            map = new AudioLibrary.Entry[System.Enum.GetValues(typeof(Sfx)).Length]; foreach (var e in library.entries) map[(int)e.id] = e;
            ambientSource.clip = library.ambient; chaseSource.clip = library.chase; ambientSource.loop = chaseSource.loop = true; ambientSource.volume = chaseSource.volume = 0f;
            chargeSource.clip = map[(int)Sfx.Charge].clip;
        }

        void Start() { ambientSource.Play(); chaseSource.Play(); }
        void OnEnable() => GameEvents.ThreatChanged += OnThreat;
        void OnDisable() => GameEvents.ThreatChanged -= OnThreat;
        void OnThreat(ThreatLevel t) => threat = t;

        void Update()
        {
            float dt = Time.unscaledDeltaTime; var s = ProgressService.Settings;
            chaseMix = Mathf.MoveTowards(chaseMix, threat == ThreatLevel.Chase && GameManager.IsPlaying ? 1f : 0f, dt * 1.6f);
            duck = Mathf.MoveTowards(duck, Time.timeScale == 0f ? .35f : 1f, dt * 3f);
            ambientSource.volume = s.music * .75f * (1f - chaseMix * .6f) * duck; chaseSource.volume = s.music * .85f * chaseMix * duck;
            if (threat != ThreatLevel.Chase || !GameManager.IsPlaying) { heartbeat = 0f; return; }
            heartbeat -= Time.deltaTime; if (heartbeat <= 0f) { heartbeat = .75f; Play(Sfx.Heartbeat, .8f); }
        }

        void PlayInternal(Sfx id, float volume, float pitchVar, float pan)
        {
            var e = map[(int)id]; if (!e.clip) return;
            if (Time.unscaledTime - lastPlayed[(int)id] < .03f && Time.unscaledTime >= lastPlayed[(int)id]) return;    // evita sumar el mismo sonido en un fotograma
            lastPlayed[(int)id] = Time.unscaledTime;
            var src = pool[next]; next = (next + 1) % pool.Length;
            src.Stop(); src.clip = e.clip; src.volume = e.volume * volume * ProgressService.Settings.sfx; src.pitch = 1f + Random.Range(-pitchVar, pitchVar); src.panStereo = pan; src.Play();
        }

        public static void Play(Sfx id, float volume = 1f, float pitchVar = .05f) { if (Instance) Instance.PlayInternal(id, volume, pitchVar, 0f); }

        public static void PlayAt(Sfx id, Vector2 position, float volume = 1f, float range = 9f)
        {
            if (!Instance || !GameManager.Instance || !GameManager.Instance.Player) return;
            Vector2 d = position - GameManager.Instance.Player.Position; float a = 1f - d.magnitude / range; if (a <= 0f) return;
            Instance.PlayInternal(id, volume * a, .08f, Mathf.Clamp(d.x / 6f, -.8f, .8f));
        }

        public static void StartCharge() { if (!Instance) return; Instance.chargeSource.volume = .5f * ProgressService.Settings.sfx; Instance.chargeSource.pitch = 1.8f; Instance.chargeSource.Play(); }
        public static void StopCharge() { if (Instance) Instance.chargeSource.Stop(); }
    }
}
