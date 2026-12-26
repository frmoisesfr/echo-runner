using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EchoRanking.Client;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using UnityEngine;

namespace EchoRunner
{
    public enum SubmitState { None, Sending, Done, Offline, Rejected }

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
        public static int Points { get; private set; } public static int LevelRank { get; private set; } public static string League { get; private set; }
        public static event Action Changed;

        static Task ready; static RankingClient client; static string runId; static int runLevel = -1; static Task<string> starting; static int submission;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Enabled = true; State = SubmitState.None; Changed = null; ready = null; client = null; runId = null; runLevel = -1; starting = null; submission = 0; }

        public static bool HasName => PlayerPrefs.HasKey(ChosenKey);
        public static string Name => PlayerPrefs.GetString(ChosenKey, "");
        public static string Board(int level) => level < 0 ? GlobalBoard : $"nivel_{level + 1:00}";
        /// <summary>Las tablas se reinician los lunes a las 00:00 UTC.</summary>
        public static TimeSpan UntilReset(DateTime utc) { int days = ((int)DayOfWeek.Monday - (int)utc.DayOfWeek + 7) % 7; var next = utc.Date.AddDays(days == 0 ? 7 : days); return next - utc; }

        // ------------------------------------------------------------------ sesión
        static Task Ready() { if (!Enabled) throw new InvalidOperationException("Clasificación desactivada"); if (ready == null || ready.IsFaulted || ready.IsCanceled) ready = Connect(); return ready; }

        static async Task Connect()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            var auth = AuthenticationService.Instance; if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            client = new RankingClient(auth.PlayerId);
            string current = await auth.GetPlayerNameAsync(false); string wanted = HasName ? Name : Nickname.Default;
            if (string.IsNullOrEmpty(current) || !current.StartsWith(wanted + "#")) await auth.UpdatePlayerNameAsync(wanted);
        }

        // ------------------------------------------------------------------ partida
        /// <summary>Avisa al servidor del comienzo. Si la partida anterior de este nivel no se llegó a enviar, sirve la misma.</summary>
        public static void BeginRun(int level)
        {
            submission++; SetState(SubmitState.None); if (!Enabled) return;
            if (runLevel == level && (runId != null || starting != null && !starting.IsCompleted)) return;
            runLevel = level; runId = null; starting = StartOnServer(level);
        }

        static async Task<string> StartOnServer(int level)
        {
            try { await Ready(); string id = await client.StartRun(level); if (runLevel == level) runId = id; return id; }
            catch (Exception e) { Quiet(e); return null; }
        }

        public static async void FinishRun(int level, int pulses, int detections, float time)
        {
            if (!Enabled) return;
            int mine = ++submission; SetState(SubmitState.Sending);
            string id = runLevel == level && starting != null ? await starting : null;
            // la partida se gasta aquí: un segundo intento en el mismo nivel pide otra
            runId = null; runLevel = -1; starting = null;
            if (string.IsNullOrEmpty(id)) { if (mine == submission) SetState(SubmitState.Offline); return; }
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    var r = await client.FinishRun(id, pulses, detections, time); if (mine != submission) return;
                    if (!r.Accepted && attempt > 0 && r.Reason == "partida") { SetState(SubmitState.None); return; }   // el primer envío llegó y solo se perdió la respuesta
                    Points = r.Points; LevelRank = r.LevelRank; League = r.LevelTier; SetState(r.Accepted ? SubmitState.Done : SubmitState.Rejected); return;
                }
                catch (Exception e) { Quiet(e); }
                await Awaitable.WaitForSecondsAsync(1.5f * (attempt + 1)); if (mine != submission) return;
            }
            SetState(SubmitState.Offline);
        }

        static void SetState(SubmitState s) { State = s; Changed?.Invoke(); }
        // sin conexión no es un error del juego: se anota sin alarmar
        static void Quiet(Exception e) => Debug.Log($"Clasificación no disponible: {e.Message}");

        // ------------------------------------------------------------------ consulta y apodo
        /// <summary>Nivel desde 0, o -1 para la tabla global. Lanza una excepción si no hay conexión.</summary>
        public static async Task<RankPage> Load(int level)
        {
            await Ready(); var api = LeaderboardsService.Instance; string board = Board(level), me = AuthenticationService.Instance.PlayerId;
            var top = await api.GetScoresAsync(board, new GetScoresOptions { Limit = PageSize }); var page = new RankPage { total = top.Total };
            foreach (var e in top.Results) { var row = new RankRow { rank = e.Rank + 1, score = (int)Math.Round(e.Score), name = Nickname.Display(e.PlayerName), league = e.Tier, mine = e.PlayerId == me }; page.rows.Add(row); if (row.mine) page.me = row; }
            if (page.me == null && page.total > page.rows.Count)
                try { var e = await api.GetPlayerScoreAsync(board); page.me = new RankRow { rank = e.Rank + 1, score = (int)Math.Round(e.Score), name = Nickname.Display(e.PlayerName), league = e.Tier, mine = true }; }
                catch (Unity.Services.Leaderboards.Exceptions.LeaderboardsException e) when (e.Reason == Unity.Services.Leaderboards.Exceptions.LeaderboardsExceptionReason.EntryNotFound) { }
            return page;
        }

        public static async Task Rename(string name)
        {
            await Ready(); await AuthenticationService.Instance.UpdatePlayerNameAsync(name); PlayerPrefs.SetString(ChosenKey, name); PlayerPrefs.Save(); Changed?.Invoke();
        }
    }
}
