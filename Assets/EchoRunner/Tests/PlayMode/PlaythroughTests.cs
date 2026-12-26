using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EchoRunner.Tests
{
    /// <summary>Un robot juega la partida real (escena, físicas, puertas y portal) usando la misma entrada que el joystick.</summary>
    public class PlaythroughTests
    {
        readonly List<Vector2> path = new();

        [UnitySetUp] public IEnumerator Setup() { ProgressService.UseSlot(".Pruebas"); RankingService.Enabled = false; ProgressService.ResetAll(); yield return SceneManager.LoadSceneAsync("EchoRunner"); yield return new WaitForSecondsRealtime(1f); Application.runInBackground = true; }
        [TearDown] public void TearDown() { Time.timeScale = 1f; ProgressService.ResetAll(); ProgressService.UseSlot(""); RankingService.Enabled = true; }

        IEnumerator Load(int index)
        {
            var gm = GameManager.Instance; gm.PlayLevel(index); float t = 0f;
            while (gm.State != GameState.Playing && t < 15f) { t += Time.unscaledDeltaTime; if (gm.State == GameState.Intro) gm.SkipIntro(); yield return null; }
            Assert.AreEqual(GameState.Playing, gm.State, "la partida no empieza");
        }

        IEnumerator Bot(float maxSeconds, bool sneak, bool careful = false)
        {
            var gm = GameManager.Instance; var lv = LevelManager.Instance.Current; float t = 0f, stalled = 0f; int bestLeft = 999, shardsSeen = 0;
            while (gm.State == GameState.Playing && t < maxSeconds)
            {
                t += Time.deltaTime; var p = gm.Player.Position; Vector2? goal = null; Resonator target = null;
                foreach (var s in lv.Shards.Where(s => s.isActiveAndEnabled).OrderBy(s => Vector2.Distance(s.transform.position, p))) if (lv.Navigator.FindPath(p, s.transform.position, path)) { goal = s.transform.position; break; }
                if (goal == null && gm.ShardsTaken >= lv.Shards.Length && lv.Navigator.FindPath(p, lv.Exit.transform.position, path)) goal = lv.Exit.transform.position;
                if (goal == null) foreach (var r in lv.GetComponentsInChildren<Resonator>()) if (!r.IsActive && lv.Navigator.FindPath(p, r.transform.position, path)) { target = r; goal = r.transform.position; break; }
                if (careful && goal != null) Detour(lv, p, goal.Value);
                Vector2 dir = Vector2.zero;
                if (goal != null && path.Count > 0)
                {
                    var next = path.Count > 1 ? path[1] : goal.Value; var here = path[0];
                    // centra primero el cuerpo en el pasillo
                    if (path.Count > 1) { var along = (next - here).normalized; var off = p - here; var side = off - along * Vector2.Dot(off, along); dir = side.magnitude > .16f ? -side : next - p; } else dir = next - p;
                    dir = dir.sqrMagnitude > .0025f ? dir.normalized * (sneak ? .4f : 1f) : Vector2.zero;
                }
                if (path.Count < bestLeft || gm.ShardsTaken != shardsSeen) { bestLeft = path.Count; shardsSeen = gm.ShardsTaken; stalled = 0f; } else if ((stalled += Time.deltaTime) > 14f) { stalled = 0f; bestLeft = 999; }
                if (careful && path.Count > 0 && stalled < 9f) dir = Careful(lv, p, path.Count > 1 ? path[1] : path[0], dir);
                InputReader.Instance.SetVirtualMove(dir);
                if (target && Vector2.Distance(p, target.transform.position) < 1.6f && gm.Pulse.Energy >= 1f) { InputReader.Instance.VirtualPulseDown(); InputReader.Instance.VirtualPulseUp(); }
                yield return null;
            }
            InputReader.Instance.SetVirtualMove(Vector2.zero); Bot_time = t;
        }
        float Bot_time;

        readonly List<Vector2> probe = new(); 
        float Danger(LevelRoot lv, Vector2 at) { float best = 99f; foreach (var e in lv.Enemies) if (e.isActiveAndEnabled && e.Machine.CurrentId != EnemyStateId.Stunned && lv.Navigator.FindPath(at, e.Position, probe)) best = Mathf.Min(best, probe.Count - 1); return best; }

        /// <summary>Camino que rodea a los enemigos: a los quietos siempre; a los que patrullan, mientras estén cerca de la ruta.</summary>
        void Detour(LevelRoot lv, Vector2 start, Vector2 goal)
        {
            foreach (float keep in new[] { 2.6f, 1.6f })
            {
                Vector2Int Key(Vector2 v) => Vector2Int.RoundToInt(v * 2f);
                bool Avoid(Vector2 c) { foreach (var e in lv.Enemies) { if (e.Machine.CurrentId == EnemyStateId.Stunned) continue; float r = e.Config.stationary || e.Machine.CurrentId == EnemyStateId.Dormant ? .9f : keep; if (Vector2.Distance(e.Position, c) < r) return true; } return false; }
                lv.Navigator.FindPath(goal, goal, probe); var g = probe[0]; lv.Navigator.FindPath(start, start, probe); var s = probe[0];
                var from = new Dictionary<Vector2Int, Vector2> { [Key(g)] = g }; var q = new Queue<Vector2>(); q.Enqueue(g); bool found = g == s;
                while (q.Count > 0 && !found) { var c = q.Dequeue(); foreach (var o in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left }) { var n = c + o; if (from.ContainsKey(Key(n)) || !lv.Navigator.IsWalkable(n) || Key(n) != Key(s) && Avoid(n)) continue; from[Key(n)] = c; if (Key(n) == Key(s)) { found = true; break; } q.Enqueue(n); } }
                if (!found) continue;
                path.Clear(); var k = s; path.Add(k); while (Key(k) != Key(g)) { k = from[Key(k)]; path.Add(k); } return;
            }
        }

        /// <summary>Se aparta de los enemigos cercanos y espera a que bajen las púas, como haría una persona atenta.</summary>
        Vector2 Careful(LevelRoot lv, Vector2 p, Vector2 next, Vector2 dir)
        {
            foreach (var s in lv.GetComponentsInChildren<SpikeTrap>()) if (Vector2.Distance(s.transform.position, next) < .3f && Vector2.Distance(s.transform.position, p) > .5f && !s.IsSafe(.65f)) return Vector2.zero;
            lv.Navigator.FindPath(p, p, probe); var here = probe[0]; float now = Danger(lv, here); if (now > 4f || Danger(lv, next) >= Mathf.Max(now, 3f)) return now < 7f ? dir * .45f : dir;   // cerca de alguien, en sigilo
            Vector2 best = here; float score = now; foreach (var o in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left }) if (lv.Navigator.IsWalkable(here + o)) { float d = Danger(lv, here + o); if (d > score) { score = d; best = here + o; } }
            var m = best - p; return m.sqrMagnitude > .01f ? m.normalized : Vector2.zero;
        }

        [UnityTest, Timeout(240000)] public IEnumerator TodosLosNivelesSeTerminanDePrincipioAFin()
        {
            var gm = GameManager.Instance;
            for (int i = 0; i < LevelManager.Instance.Catalog.Count; i++)
            {
                yield return Load(i); foreach (var e in LevelManager.Instance.Current.Enemies) e.gameObject.SetActive(false); foreach (var s in LevelManager.Instance.Current.GetComponentsInChildren<SpikeTrap>()) s.enabled = false;
                Time.timeScale = 8f; yield return Bot(200f, false); Assert.AreEqual(GameState.Won, gm.State, $"nivel {i + 1}: {gm.ShardsTaken} fragmentos tras {Bot_time:0} s"); Time.timeScale = 1f;
                float w = 0f; while (w < 4f && !ProgressService.IsUnlocked(i + 1)) { w += Time.unscaledDeltaTime; yield return null; }
                Assert.Greater(ProgressService.Stars(i), 0); yield return new WaitForSecondsRealtime(.3f);
            }
        }

        /// <summary>Informe de equilibrio (se lanza a mano): cómo le va a un robot que conoce el camino.</summary>
        [UnityTest, Explicit, Category("Equilibrio"), Timeout(240000)] public IEnumerator InformeDeEquilibrio([Values("corriendo", "sigilo", "prudente")] string estilo, [Values("2,3,4,5,6,7", "8", "9,10,11,12")] string niveles)
        {
            var gm = GameManager.Instance; var log = new System.Text.StringBuilder($"EQUILIBRIO {estilo}:"); int chases = 0; string hits = ""; void Hit(Vector2 from) { string who = "púas"; foreach (var e in LevelManager.Instance.Current.Enemies) if (Vector2.Distance(e.Position, from) < .1f) who = e.Config.displayName; hits += who + " "; } GameEvents.PlayerHit += Hit; var last = ThreatLevel.Calm; void Count(ThreatLevel t) { if (t == ThreatLevel.Chase && last != t) chases++; last = t; } GameEvents.ThreatChanged += Count;
            foreach (int i in niveles.Split(',').Select(n => int.Parse(n) - 1))
            {
                chases = 0; hits = ""; int tries = 0;
                do { tries++; yield return Load(i); Time.timeScale = 10f; yield return Bot(180f, estilo == "sigilo", estilo == "prudente"); Time.timeScale = 1f; yield return new WaitForSecondsRealtime(1.8f); } while (gm.State != GameState.Won && tries < 5);
                log.Append($" N{i + 1} {(gm.State == GameState.Won ? "gana" : "no gana")} en {tries} intento(s), {gm.ElapsedTime:0}s de {LevelManager.Instance.Info.parTime:0}s, persecuciones {chases}, golpes [{hits}];");
            }
            GameEvents.ThreatChanged -= Count; GameEvents.PlayerHit -= Hit; Debug.Log(log);
        }

        [UnityTest, Timeout(60000)] public IEnumerator UnPulsoCercanoAlertaAlEnemigoYUnoLejanoNo()
        {
            yield return Load(4); var gm = GameManager.Instance; var foe = LevelManager.Instance.Current.Enemies[0];
            EchoWave Wave(Vector2 at) => new() { origin = at, radius = 5f, speed = 12f, memory = 2f, intensity = 1f, width = .2f, color = Color.white, kind = EchoKind.PlayerPulse, noiseRadius = 5f, source = gm.Player };
            foreach (var s in LevelManager.Instance.Current.GetComponentsInChildren<SpikeTrap>()) s.enabled = false;
            EchoWaveSystem.Instance.Emit(Wave(foe.transform.position + Vector3.right * 80f)); yield return new WaitForSeconds(.4f); Assert.That(foe.Machine.CurrentId, Is.EqualTo(EnemyStateId.Patrol).Or.EqualTo(EnemyStateId.Dormant));
            EchoWaveSystem.Instance.Emit(Wave(foe.transform.position + Vector3.right * .5f)); yield return new WaitForSeconds(.5f); Assert.That(foe.Machine.CurrentId, Is.Not.EqualTo(EnemyStateId.Patrol).And.Not.EqualTo(EnemyStateId.Dormant));
        }

        [UnityTest, Timeout(60000)] public IEnumerator PausaDerrotaYReintento()
        {
            yield return Load(0); var gm = GameManager.Instance; gm.Pause(); Assert.AreEqual(0f, Time.timeScale); gm.Resume(); Assert.AreEqual(1f, Time.timeScale);
            int hp = gm.Player.Health; gm.Player.Hit(Vector2.zero); Assert.AreEqual(hp - 1, gm.Player.Health); gm.Player.Hit(Vector2.zero); Assert.AreEqual(hp - 1, gm.Player.Health, "hay un margen tras cada golpe");
            float t = 0f; while (gm.State == GameState.Playing && t < 12f) { t += Time.deltaTime; if (!gm.Player.IsInvulnerable) gm.Player.Hit(Vector2.zero); yield return null; }
            Assert.AreEqual(GameState.Lost, gm.State); yield return new WaitForSecondsRealtime(2f); gm.Retry(); yield return new WaitForSecondsRealtime(2f); Assert.AreEqual(hp, gm.Player.Health);
        }

        [UnityTest, Timeout(60000)] public IEnumerator ElAbismoYElLaboratorioArrancan()
        {
            var gm = GameManager.Instance; gm.PlayAbyss(6); yield return new WaitForSecondsRealtime(2.5f); gm.SkipIntro(); yield return new WaitForSecondsRealtime(1.2f); Assert.AreEqual(GameState.Playing, gm.State);
            gm.GoToMenu(); yield return new WaitForSecondsRealtime(2f); Assert.AreEqual(GameState.Menu, gm.State); gm.PlayLab(); yield return new WaitForSecondsRealtime(2f); gm.SkipIntro(); yield return new WaitForSecondsRealtime(1.2f); Assert.AreEqual(GameState.Playing, gm.State);
        }
    }
}
