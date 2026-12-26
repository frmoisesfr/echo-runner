using System.Collections;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>Resultado de una partida, para la pantalla de victoria.</summary>
    public struct RunResult { public int stars, pulses, parPulses, detections, xp; public float time, parTime; public bool pulseStar, stealthStar, newRecord, hasNext; public string title; }

    /// <summary>Dirige el flujo: menú → intro → partida → resultado.</summary>
    [DefaultExecutionOrder(-90)]
    public class GameManager : SceneSingleton<GameManager>
    {
        [SerializeField] PlayerController player; [SerializeField] PulseEmitter pulse; [SerializeField] DecoyThrower decoys; [SerializeField] CameraRig cameraRig; [SerializeField] UIManager ui; [SerializeField] SonarTransition transition;
        public DecoyThrower Decoys => decoys;

        public GameState State { get; private set; } = GameState.Boot; public GameMode Mode { get; private set; } = GameMode.Attract;
        public PlayerController Player => player; public PulseEmitter Pulse => pulse;
        public int LevelIndex { get; private set; } public int Depth { get; private set; } public RunResult LastResult { get; private set; }
        public int ShardsTaken { get; private set; } public int Failures => failures;
        public static bool IsPlaying => Instance && Instance.State == GameState.Playing;

        int pulses, detections, failures, abyssSeed; float time; bool busy, skipIntro; ThreatLevel threat; float attractTimer;

        protected override void Awake()
        {
            base.Awake(); Time.timeScale = 1f; Application.runInBackground = false;
            QualitySettings.vSyncCount = Application.isMobilePlatform ? 0 : 1; Application.targetFrameRate = Application.isMobilePlatform ? 60 : -1; Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void OnEnable() { GameEvents.PulseEmitted += OnPulse; }
        void OnDisable() { GameEvents.PulseEmitted -= OnPulse; }
        void OnPulse(bool charged) { if (State == GameState.Playing) pulses++; }

        void Start() { InputReader.Instance.PausePressed += TogglePause; LoadAttract(); transition.SetClosed(); transition.Open(new Vector2(.5f, .62f), .2f); ui.Show(ScreenId.Menu); OfferChallenge(); RankingService.Warm(); }

        void OfferChallenge()
        {
            var c = ChallengeService.Pending; if (!c.HasValue) return; if (c.Value.level >= LevelManager.Instance.Catalog.Count) { ChallengeService.Pending = null; return; }
            ui.ShowOverlay(ScreenId.Challenge);
        }

        protected override void OnDestroy() { base.OnDestroy(); if (InputReader.Instance) InputReader.Instance.PausePressed -= TogglePause; Time.timeScale = 1f; }

        void SetState(GameState s) { State = s; GameEvents.StateChanged?.Invoke(s); }

        // ------------------------------------------------------------------ menú
        void LoadAttract()
        {
            Mode = GameMode.Attract; player.gameObject.SetActive(false); LevelManager.Instance.LoadDefinition(LevelManager.Instance.Catalog.lab, 0);
            foreach (var e in LevelManager.Instance.Current.Enemies) e.gameObject.SetActive(false);
            cameraRig.Attract(LevelManager.Instance.Current.WorldBounds); attractTimer = .3f; SetThreat(ThreatLevel.Calm); SetState(GameState.Menu);
        }

        public void GoToMenu(ScreenId screen = ScreenId.Menu) { if (!busy) StartCoroutine(MenuRoutine(screen)); }

        IEnumerator MenuRoutine(ScreenId screen)
        {
            busy = true; SetState(GameState.Loading); yield return transition.Close(new Vector2(.5f, .5f)); Time.timeScale = 1f; failures = 0;
            ui.HideAll(true); LoadAttract(); yield return null; transition.Open(new Vector2(.5f, .62f)); ui.Show(screen); busy = false;
        }

        // ------------------------------------------------------------------ inicio de partida
        public void PlayLevel(int index) { if (index != LevelIndex || Mode != GameMode.Campaign) failures = 0; LevelIndex = Mathf.Clamp(index, 0, LevelManager.Instance.Catalog.Count - 1); Begin(GameMode.Campaign); }
        public void PlayAbyss(int depth = 1) { failures = 0; Depth = depth; abyssSeed = Random.Range(1, 1000000); Begin(GameMode.Endless); }
        public void PlayLab() => Begin(GameMode.Lab);
        public void Retry() => Begin(Mode);

        public void Next()
        {
            if (Mode == GameMode.Endless) { failures = 0; Depth++; Begin(GameMode.Endless); }
            else if (LevelIndex + 1 < LevelManager.Instance.Catalog.Count) PlayLevel(LevelIndex + 1); else GoToMenu(ScreenId.Levels);
        }

        void Begin(GameMode mode) { if (busy) return; Mode = mode; StartCoroutine(BeginRoutine()); }

        IEnumerator BeginRoutine()
        {
            busy = true; SetState(GameState.Loading); AudioManager.Play(Sfx.Transition); yield return transition.Close(new Vector2(.5f, .5f)); Time.timeScale = 1f;
            if (ChallengeService.Beaten) { ChallengeService.Active = null; ChallengeService.Beaten = false; }
            if (Mode == GameMode.Campaign) RankingService.BeginRun(LevelIndex);
            ui.HideAll(true); FxDirector.ResetAll(); SetThreat(ThreatLevel.Calm); GameEvents.HintRequested?.Invoke(null);
            pulses = detections = 0; time = 0f; ShardsTaken = 0;

            var lm = LevelManager.Instance; player.gameObject.SetActive(true); player.SetControl(false);
            if (Mode == GameMode.Campaign) lm.LoadDefinition(lm.Catalog.levels[LevelIndex], failures); else if (Mode == GameMode.Endless) lm.LoadAbyss(Depth, abyssSeed, failures); else lm.LoadDefinition(lm.Catalog.lab, 0);
            var info = lm.Info;
            player.WaveColor = info.color; player.MemorySeconds = lm.Snapshot.memorySeconds; player.Spawn(lm.Current.PlayerSpawn.position);
            pulse.RegenMultiplier = lm.Snapshot.energyRegen; pulse.Unlimited = Mode == GameMode.Lab; pulse.RadiusScale = pulse.SpeedScale = 1f; pulse.ResetEnergy(); decoys.SetCount(Mode == GameMode.Lab ? 9 : 0);
            GameEvents.ShardsChanged?.Invoke(0, lm.Current.Shards.Length); InputReader.Instance.ResetVirtual();
            yield return null;

            // Intro: una gran onda recorre el laberinto. Es el momento de memorizar.
            SetState(GameState.Intro); skipIntro = false; ui.ShowIntro(info, Mode); cameraRig.Overview(lm.Current.WorldBounds);
            transition.Open(cameraRig.Viewport(player.Position));
            yield return Wait(.55f);
            float reach = lm.Current.WorldBounds.size.magnitude; float memory = lm.Snapshot.introMemory;
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = player.Position, radius = reach * 1.45f, speed = reach / 1.3f, memory = memory + 1f, intensity = 1.05f, width = .4f, color = info.color, kind = EchoKind.Ambient, source = this });
            AudioManager.Play(Sfx.PulseCharged); FxDirector.Pulse(1f); VfxManager.Ring(player.Position, 5f, .8f, info.color);
            if (failures > 0 && lm.Difficulty.AssistAmount(failures) > 0f) GameEvents.Toast?.Invoke("Oídos más torpes", "Los enemigos oyen un poco peor en este intento");
            yield return Wait(1.1f + memory);

            ui.HideIntro(); cameraRig.Follow(player.transform, 1f); player.Visual.Appear(); yield return Wait(.75f);
            player.SetControl(true); ui.Show(ScreenId.Hud); SetState(GameState.Playing); busy = false;
            // quien llega por un reto puede no haber jugado nunca: empieza por la pista de los controles
            var rival = Mode == GameMode.Campaign ? ChallengeService.For(LevelIndex) : null; if (rival.HasValue) GameEvents.Toast?.Invoke("Reto de " + rival.Value.name, $"Supera {RankingRow.Number(rival.Value.points)} puntos");
            string hint = rival.HasValue && ProgressService.TotalStars == 0 ? lm.Catalog.levels[0].hint : info.hint;
            if (!string.IsNullOrEmpty(hint)) GameEvents.HintRequested?.Invoke(hint);
            if (Mode == GameMode.Lab || lm.Current.Shards.Length == 0) lm.Current.Exit.Open(true);
        }

        IEnumerator Wait(float seconds) { for (float t = 0; t < seconds && !skipIntro; t += Time.deltaTime) yield return null; }
        public void SkipIntro() { if (State == GameState.Intro) skipIntro = true; }

        // ------------------------------------------------------------------ partida
        void Update()
        {
            if (State == GameState.Menu) { AttractPulses(); return; }
            if (State != GameState.Playing) return;
            time += Time.deltaTime;
            var level = LevelManager.Instance.Current; if (!level) return;
            var t = ThreatLevel.Calm;
            foreach (var e in level.Enemies)
            {
                if (!e || !e.isActiveAndEnabled) continue; var s = e.Machine.CurrentId;
                if (s == EnemyStateId.Chase) { t = ThreatLevel.Chase; break; }
                if (s == EnemyStateId.Alert || s == EnemyStateId.Investigate || s == EnemyStateId.Search) t = ThreatLevel.Alert;
            }
            SetThreat(t);
        }

        void SetThreat(ThreatLevel t) { if (t == threat) return; threat = t; GameEvents.ThreatChanged?.Invoke(t); }

        /// <summary>En el menú, el laberinto de fondo se dibuja solo con pulsos al azar.</summary>
        void AttractPulses()
        {
            attractTimer -= Time.deltaTime; if (attractTimer > 0f) return; attractTimer = Random.Range(1.3f, 2.2f);
            var b = LevelManager.Instance.Current.WorldBounds; var colors = LevelManager.Instance.Catalog.abyssColors;
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y)), radius = Random.Range(5f, 9f), speed = 4.5f, memory = 2.6f, intensity = .55f, width = .2f, color = colors[Random.Range(0, colors.Length)], kind = EchoKind.Ambient, source = this });
        }

        public float ElapsedTime => time;
        public void RegisterDetection() { if (State == GameState.Playing) { detections++; FxDirector.Shake(.10f, .2f); } }
        public void DecoyCollected() => decoys.SetCount(decoys.Count + 1);

        public void ShardCollected()
        {
            ShardsTaken++; ProgressService.Data.shards++; if (ProgressService.Data.shards >= 25) ProgressService.Unlock(AchievementId.Collector);
            var level = LevelManager.Instance.Current; GameEvents.ShardsChanged?.Invoke(ShardsTaken, level.Shards.Length);
            if (ShardsTaken >= level.Shards.Length) { level.Exit.Open(); GameEvents.HintRequested?.Invoke("Portal activado. Sigue sus ondas verdes."); }
        }

        public void PlayerReachedExit(ExitPortal exit) { if (State == GameState.Playing && !busy) StartCoroutine(WinRoutine(exit)); }

        IEnumerator WinRoutine(ExitPortal exit)
        {
            busy = true; SetState(GameState.Won); SetThreat(ThreatLevel.Calm); player.SetControl(false); GameEvents.HintRequested?.Invoke(null);
            Vector2 p = exit.transform.position; player.Visual.EnterPortal(p, .75f); exit.PlayEnter(); AudioManager.Play(Sfx.Win); cameraRig.Punch(-.18f, .9f);
            yield return new WaitForSeconds(.55f);
            VfxManager.Spawn(VfxId.PortalBurst, p, new Color(.4f, 1f, .75f)); FxDirector.Flash(new Color(.5f, 1f, .85f, .35f), .5f); FxDirector.Pulse(1f);
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = p, radius = 40f, speed = 16f, memory = 4f, intensity = 1f, width = .4f, color = new Color(.4f, 1f, .75f), kind = EchoKind.Ambient, source = this });
            yield return new WaitForSeconds(1f);
            if (Mode == GameMode.Lab) { busy = false; GoToMenu(); yield break; }
            LastResult = Score(); ui.Show(ScreenId.Result); busy = false;
        }

        RunResult Score()
        {
            var lm = LevelManager.Instance; var r = new RunResult { title = lm.Info.title, pulses = pulses, parPulses = lm.Info.parPulses, detections = detections, time = time, parTime = lm.Info.parTime };
            r.pulseStar = pulses <= r.parPulses; r.stealthStar = detections == 0; r.stars = 1 + (r.pulseStar ? 1 : 0) + (r.stealthStar ? 1 : 0);
            r.xp = 60 + r.stars * 40 + ShardsTaken * 10 + (time <= r.parTime ? 40 : 0);
            if (Mode == GameMode.Campaign)
            {
                float best = ProgressService.BestTime(LevelIndex); r.newRecord = best > 0f && time < best; r.hasNext = LevelIndex + 1 < lm.Catalog.Count; ProgressService.RecordLevel(LevelIndex, r.stars, time);
                RankingService.FinishRun(LevelIndex, pulses, detections, time);
            }
            else { r.hasNext = true; r.newRecord = Depth > ProgressService.Data.abyssBest; ProgressService.Data.abyssBest = Mathf.Max(Depth, ProgressService.Data.abyssBest); if (Depth >= 5) ProgressService.Unlock(AchievementId.IntoTheAbyss); }
            ProgressService.AddXp(r.xp); ProgressService.Unlock(AchievementId.FirstEcho);
            if (r.stealthStar && lm.Current.Enemies.Length > 0) ProgressService.Unlock(AchievementId.Ghost); if (pulses <= 1) ProgressService.Unlock(AchievementId.PhotographicMemory);
            return r;
        }

        public void PlayerDied() { if (State == GameState.Playing) StartCoroutine(LoseRoutine()); }

        IEnumerator LoseRoutine()
        {
            busy = true; SetState(GameState.Lost); SetThreat(ThreatLevel.Calm); failures++; GameEvents.HintRequested?.Invoke(null); HapticService.Heavy(); AudioManager.Play(Sfx.Lose);
            Time.timeScale = .3f; cameraRig.Punch(-.25f, 1.2f); yield return new WaitForSecondsRealtime(.8f); Time.timeScale = 1f;
            // se revela el laberinto: el jugador ve qué le rodeaba y aprende
            Color c = new(1f, .3f, .4f); Tween.To(this, .8f, t => EchoWaveSystem.Instance.Ambient = new Color(c.r, c.g, c.b, t * .32f), Ease.OutQuad);
            yield return new WaitForSecondsRealtime(.5f); ui.Show(ScreenId.GameOver); busy = false;
        }

        // ------------------------------------------------------------------ pausa
        public void TogglePause() { if (State == GameState.Playing) Pause(); else if (State == GameState.Paused) Resume(); }
        public void Pause() { if (State != GameState.Playing || busy) return; pulse.CancelCharge(); InputReader.Instance.ResetVirtual(); SetState(GameState.Paused); Time.timeScale = 0f; ui.Show(ScreenId.Pause); }
        public void Resume() { if (State != GameState.Paused) return; Time.timeScale = 1f; SetState(GameState.Playing); ui.Show(ScreenId.Hud); }
        void OnApplicationPause(bool paused) { if (paused) Pause(); }
#if !UNITY_EDITOR
        void OnApplicationFocus(bool focus) { if (!focus) Pause(); }
#endif
    }
}
