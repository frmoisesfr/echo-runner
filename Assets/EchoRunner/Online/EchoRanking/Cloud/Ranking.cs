using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.Leaderboards.Model;

namespace EchoRanking.Cloud
{
    /// <summary>Lo que recibe el juego al enviar una partida.</summary>
    public class RankingResult
    {
        public bool Accepted, NewRecord; public string Reason = "";
        public int Points, LevelBest, LevelRank, Total, GlobalRank; public string LevelTier = "", GlobalTier = "";
    }

    public class RankingSetup : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config) => config.Dependencies.AddSingleton<IGameApiClient>(GameApiClient.Create());
    }

    /// <summary>
    /// Valida y puntúa en el servidor. El juego nunca envía puntos: envía los datos de la partida y aquí se calculan.
    /// Los campos públicos se guardan por jugador entre llamadas.
    /// </summary>
    [StateScope(Scope.Player)]
    public class Ranking
    {
        public string RunId; public int RunLevel; public long RunStart;
        public int WeekNumber; public int[] Best = new int[0]; public int[] Record = new int[0];

        readonly ILogger<Ranking> logger;
        public Ranking(ILogger<Ranking> logger) => this.logger = logger;

        /// <summary>El servidor apunta cuándo empieza la partida. El identificador sirve una sola vez.</summary>
        [CloudCodeFunction("StartRun")]
        public string StartRun(int level)
        {
            if (level < 0 || level >= RankingRules.Levels) return "";
            RunId = Guid.NewGuid().ToString("N"); RunLevel = level; RunStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return RunId;
        }

        [CloudCodeFunction("FinishRun")]
        public async Task<RankingResult> FinishRun([CloudCodeService] IExecutionContext context, [CloudCodeService] IGameApiClient api, string runId, int pulses, int detections, double time)
        {
            if (string.IsNullOrEmpty(runId) || runId != RunId) return new RankingResult { Reason = "partida" };
            int level = RunLevel; double elapsed = (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - RunStart) / 1000.0;
            string reason = RankingRules.Check(level, pulses, detections, time, elapsed);
            if (reason != null)
            {
                RunId = null; logger.LogWarning("Partida rechazada ({Reason}) en el nivel {Level}", reason, level + 1);
                return new RankingResult { Reason = reason };
            }

            int week = RankingRules.Week(DateTime.UtcNow); var best = new int[RankingRules.Levels];
            if (week == WeekNumber && Best != null) Array.Copy(Best, best, Math.Min(Best.Length, best.Length));
            int points = RankingRules.Points(pulses, RankingRules.ParPulses[level], detections, time, RankingRules.ParTime[level]);
            best[level] = Math.Max(best[level], points); int total = 0; foreach (int b in best) total += b;

            var one = await Write(context, api, RankingRules.LevelBoard(level), best[level]); var all = await Write(context, api, RankingRules.GlobalBoard, total);

            // Récord histórico: solo se escribe lo que mejora. Incluye las marcas semanales guardadas antes de existir esta tabla.
            var record = new int[RankingRules.Levels]; if (Record != null) Array.Copy(Record, record, Math.Min(Record.Length, record.Length));
            bool improved = false, first = record[level] == 0; int before = record[level];
            for (int i = 0; i < record.Length; i++)
            {
                int known = Best != null && i < Best.Length ? Math.Max(Best[i], best[i]) : best[i]; if (known <= record[i]) continue;
                record[i] = known; improved = true; await Write(context, api, RankingRules.RecordBoard(i), known);
            }
            if (improved) { int sum = 0; foreach (int r in record) sum += r; await Write(context, api, RankingRules.GlobalRecordBoard, sum); }

            RunId = null; WeekNumber = week; Best = best; Record = record;   // solo se consume si todas las escrituras han ido bien
            return new RankingResult
            {
                Accepted = true, NewRecord = !first && record[level] > before, Points = points, LevelBest = best[level], Total = total,
                LevelRank = one.Rank + 1, LevelTier = one.Tier ?? "", GlobalRank = all.Rank + 1, GlobalTier = all.Tier ?? ""
            };
        }

        // Se escribe con el permiso del servicio: los jugadores lo tienen denegado en EchoRankingAcceso.ac.
        static async Task<LeaderboardEntryWithUpdatedTime> Write(IExecutionContext context, IGameApiClient api, string board, int score)
            => (await api.Leaderboards.AddLeaderboardPlayerScoreAsync(context, context.ServiceToken, Guid.Parse(context.ProjectId), board, context.PlayerId, new AddLeaderboardScore(score))).Data;
    }
}
