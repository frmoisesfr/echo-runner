using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EchoRanking.Client;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Leaderboards;
using UnityEngine;

namespace EchoRunner
{
    public enum SubmitState { None, Sending, Done, Offline, Rejected }

    public enum RankView { Week, Records, Champions }
    /// <summary>En la vista de campeones, rank es el número de temporada.</summary>
    public struct RankRow { public int rank, score; public string name, league; public bool mine; }
    public class RankPage { public readonly List<RankRow> rows = new(); public RankRow? me; public int total; }

    /// <summary>
    /// Clasificación en Unity Leaderboards. Entra de forma anónima, y es el servidor (Assets/EchoRunner/Online) quien valida y puntúa.
    /// Nada de aquí bloquea la partida: sin conexión, el juego sigue igual.
    /// </summary>
    public static class RankingService
    {
        const string ChosenKey = "EchoRunner.Apodo", GlobalBoard = "global"; const int PageSize = 50;

        /// <summary>Las pruebas automáticas lo apagan para no escribir en las tablas reales.</summary>
        public static bool Enabled { get; set; } = true;
        public static SubmitState State { get; private set; }
        public static int Points { get; private set; } public static int LevelRank { get; private set; } public static string League { get; private set; } public static int LevelBest { get; private set; } public static bool NewRecord { get; private set; }
        /// <summary>Quien va justo por delante en el nivel o, si se va en cabeza, quien va justo detrás.</summary>
        public static RankRow? Rival { get; private set; }
        public static event Action Changed;

        /// <summary>Una partida anotada en el servidor. Registered es el instante local en que respondió.</summary>
        class Run { public int level; public Task<string> start; public string id; public float registered; public bool finishing; }
        static Task ready; static RankingClient client; static Run current; static Task lastStart = Task.CompletedTask, lastFinish = Task.CompletedTask; static int submission;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Enabled = true; State = SubmitState.None; Changed = null; ready = null; client = null; current = null; lastStart = lastFinish = Task.CompletedTask; submission = 0; }

        public static bool HasName => PlayerPrefs.HasKey(ChosenKey);
        public static string Name => PlayerPrefs.GetString(ChosenKey, "");
        public static string Board(int level) => level < 0 ? GlobalBoard : $"nivel_{level + 1:00}";
        public static string RecordBoard(int level) => level < 0 ? "record_global" : $"record_{level + 1:00}";
        /// <summary>Las tablas se reinician los lunes a las 00:00 UTC.</summary>
        public static TimeSpan UntilReset(DateTime utc) { int days = ((int)DayOfWeek.Monday - (int)utc.DayOfWeek + 7) % 7; var next = utc.Date.AddDays(days == 0 ? 7 : days); return next - utc; }

        // ------------------------------------------------------------------ sesión
        static Task Ready() { if (!Enabled) throw new InvalidOperationException("Clasificación desactivada"); if (ready == null || ready.IsFaulted || ready.IsCanceled) ready = Connect(); return ready; }

        static async Task Connect()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync(Options());
            var auth = AuthenticationService.Instance; if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            client = new RankingClient(auth.PlayerId);
            try
            {
                string known = await auth.GetPlayerNameAsync(false); string wanted = HasName ? Name : Nickname.Default;
                if (string.IsNullOrEmpty(known) || !known.StartsWith(wanted + "#")) await auth.UpdatePlayerNameAsync(wanted);
            }
            catch (Exception e) { Quiet(e); }   // sin apodo también se puntúa: se vuelve a intentar en la próxima sesión
        }

        /// <summary>El editor y las compilaciones servidas en local usan un entorno aparte: probar no ensucia las tablas reales.</summary>
        public static bool TestEnvironment => Application.isEditor || Application.absoluteURL.StartsWith("http://localhost");
        static InitializationOptions Options()
        {
            var o = new InitializationOptions().SetEnvironmentName(TestEnvironment ? "pruebas" : "production"); return TestEnvironment ? o.SetProfile("pruebas") : o;
        }

        // ------------------------------------------------------------------ partida
        /// <summary>Conecta y despierta el servidor desde el menú: tras un rato sin uso, su primera respuesta tarda más de 20 segundos.</summary>
        public static async void Warm()
        {
            for (int attempt = 0; attempt < 3 && Enabled; attempt++)
                try { await Ready(); await client.StartRun(-1); return; }   // un nivel que no existe: responde sin anotar nada
                catch (Exception e) { Quiet(e); await Awaitable.WaitForSecondsAsync(1f + attempt); }
        }

        /// <summary>Avisa al servidor del comienzo. Si la partida anterior de este nivel no se llegó a enviar, sirve la misma.</summary>
        public static void BeginRun(int level)
        {
            submission++; Rival = null; SetState(SubmitState.None); if (!Enabled) return;
            if (current != null && current.level == level && (current.id != null || !current.start.IsCompleted)) return;
            current = new Run { level = level }; Register(current, 5);
        }

        static void Register(Run run, int attempts)
        {
            // al enviar no se espera a nadie: los comienzos posteriores ya esperan a este envío
            if (run.finishing) { run.start = StartOnServer(run, attempts, Task.CompletedTask); return; }
            lastStart = run.start = StartOnServer(run, attempts, Task.WhenAll(lastStart, lastFinish));
        }

        /// <summary>El servidor recuerda una sola partida por jugador: cada comienzo espera a que se resuelva lo anterior.</summary>
        static async Task<string> StartOnServer(Run run, int attempts, Task previous)
        {
            await previous;
            for (int attempt = 0; attempt < attempts && (run == current || run.finishing); attempt++)
            {
                try { await Ready(); string id = await client.StartRun(run.level); run.registered = Time.realtimeSinceStartup; return run.id = id; }
                catch (Exception e) { Quiet(e); }
                await Awaitable.WaitForSecondsAsync(Mathf.Min(8f, 1 << attempt));
            }
            return null;
        }

        /// <summary>El servidor rechaza una partida más larga que el tiempo que él ha medido. Si se enteró tarde del comienzo, se espera lo que falta.</summary>
        public static float SecondsToWait(float time, float sinceRegistered) => Mathf.Max(0f, time - 2f - sinceRegistered);

        public static void FinishRun(int level, int pulses, int detections, float time)
        {
            if (!Enabled) return;
            int mine = ++submission; SetState(SubmitState.Sending); var run = current != null && current.level == level ? current : new Run { level = level };
            // la partida se gasta aquí: un segundo intento en el mismo nivel pide otra
            run.finishing = true; current = null; lastFinish = Submit(run, mine, pulses, detections, time, lastFinish);
        }

        /// <summary>Sigue en segundo plano aunque se pase al siguiente nivel: solo la pantalla deja de actualizarse. Nunca lanza excepciones.</summary>
        static async Task Submit(Run run, int mine, int pulses, int detections, float time, Task previous)
        {
            await previous; bool maybeSent = false;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    if (run.start != null) await run.start;
                    if (string.IsNullOrEmpty(run.id)) { Register(run, 2); if (string.IsNullOrEmpty(await run.start)) break; }
                    float wait = SecondsToWait(time, Time.realtimeSinceStartup - run.registered); if (wait > 0f) await Awaitable.WaitForSecondsAsync(wait);
                    var r = await client.FinishRun(run.id, pulses, detections, time);
                    if (!r.Accepted && r.Reason == "partida")
                    {
                        if (maybeSent) { if (mine == submission) SetState(SubmitState.None); return; }   // un envío anterior llegó y solo se perdió la respuesta
                        run.id = null; run.start = null; continue;
                    }
                    if (mine != submission) return;
                    Points = r.Points; LevelRank = r.LevelRank; LevelBest = r.LevelBest; NewRecord = r.NewRecord; League = r.LevelTier; SetState(r.Accepted ? SubmitState.Done : SubmitState.Rejected);
                    if (r.Accepted) _ = FindRival(run.level, mine); return;
                }
                catch (Exception e) { Quiet(e); maybeSent = true; }
                await Awaitable.WaitForSecondsAsync(1.5f * (attempt + 1));
            }
            if (mine == submission) SetState(SubmitState.Offline);
        }

        static async Task FindRival(int level, int mine)
        {
            try
            {
                var around = await LeaderboardsService.Instance.GetPlayerRangeAsync(Board(level), new GetPlayerRangeOptions { RangeLimit = 1 }); if (mine != submission) return;
                string me = AuthenticationService.Instance.PlayerId; RankRow? ahead = null, behind = null; bool passed = false;
                foreach (var e in around.Results) { if (e.PlayerId == me) { passed = true; LevelRank = e.Rank + 1; } else if (!passed) ahead = Row(e, false); else behind ??= Row(e, false); }
                Rival = ahead ?? behind; Changed?.Invoke();
            }
            catch (Exception e) { Quiet(e); }   // sin rival, la pantalla enseña solo los puntos
        }

        static RankRow Row(Unity.Services.Leaderboards.Models.LeaderboardEntry e, bool mine) => new() { rank = e.Rank + 1, score = (int)Math.Round(e.Score), name = Nickname.Display(e.PlayerName), league = e.Tier, mine = mine };

        static void SetState(SubmitState s) { State = s; Changed?.Invoke(); }
        // sin conexión no es un error del juego: se anota sin alarmar
        static void Quiet(Exception e) => Debug.Log($"Clasificación no disponible: {e.Message}");

        // ------------------------------------------------------------------ consulta y apodo
        /// <summary>Nivel desde 0, o -1 para la tabla global. Lanza una excepción si no hay conexión.</summary>
        public static async Task<RankPage> Load(int level, RankView view = RankView.Week)
        {
            await Ready(); if (view == RankView.Champions) return await LoadChampions(level);
            var api = LeaderboardsService.Instance; string board = view == RankView.Records ? RecordBoard(level) : Board(level), me = AuthenticationService.Instance.PlayerId;
            var top = await api.GetScoresAsync(board, new GetScoresOptions { Limit = PageSize }); var page = new RankPage { total = top.Total };
            foreach (var e in top.Results) { var row = Row(e, e.PlayerId == me); page.rows.Add(row); if (row.mine) page.me = row; }
            if (page.me == null && page.total > page.rows.Count)
                try { var e = await api.GetPlayerScoreAsync(board); page.me = Row(e, true); }
                catch (Unity.Services.Leaderboards.Exceptions.LeaderboardsException e) when (e.Reason == Unity.Services.Leaderboards.Exceptions.LeaderboardsExceptionReason.EntryNotFound) { }
            return page;
        }

        /// <summary>La primera temporada oficial. Lo jugado antes de esta fecha fue de prueba y no da corona.</summary>
        public static readonly DateTime SeasonOne = new(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);
        /// <summary>Temporada que terminó en esa fecha: 0 o menos es anterior a la primera.</summary>
        public static int SeasonEnding(DateTime end) => (int)Math.Round((end.ToUniversalTime() - SeasonOne).TotalDays / 7.0);
        static readonly Dictionary<string, (string id, RankRow row)> champions = new();

        static async Task<RankPage> LoadChampions(int level)
        {
            var api = LeaderboardsService.Instance; string board = Board(level), me = AuthenticationService.Instance.PlayerId; var page = new RankPage();
            var versions = await api.GetVersionsAsync(board, new GetVersionsOptions { Limit = 12 }); versions.Results.Sort((a, b) => b.End.CompareTo(a.End));
            foreach (var v in versions.Results)
            {
                int season = SeasonEnding(v.End); if (season < 1) continue; string key = board + v.Id;
                if (!champions.TryGetValue(key, out var c))
                {
                    var top = await api.GetVersionScoresAsync(board, v.Id, new GetVersionScoresOptions { Limit = 1 }); if (top.Results.Count == 0) continue;
                    var e = top.Results[0]; c = (e.PlayerId, Row(e, false)); c.row.rank = season; champions[key] = c;   // una temporada cerrada ya no cambia
                }
                c.row.mine = c.id == me; page.rows.Add(c.row);
            }
            page.total = page.rows.Count; return page;
        }

        public static async Task Rename(string name)
        {
            await Ready(); await AuthenticationService.Instance.UpdatePlayerNameAsync(name); PlayerPrefs.SetString(ChosenKey, name); PlayerPrefs.Save(); Changed?.Invoke();
        }
    }
}
