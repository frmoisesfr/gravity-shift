using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GravityShift.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.Leaderboards.Model;

namespace RankingMundial.Cloud
{
    /// <summary>
    /// Única puerta de entrada al ranking. Se ejecuta en los servidores de Unity: revisa cada marca
    /// con las mismas reglas del juego (GravityShift.Core) y solo entonces la guarda.
    /// Los jugadores no pueden escribir en las tablas directamente (ver Permisos.ac).
    /// </summary>
    public class RankingGate
    {
        // El reto de hoy se genera una vez por servidor y día.
        static readonly object Lock = new object();
        static int limitDay, limitMs;

        /// <param name="day">Día del reto (aaaammdd); 0 en los niveles.</param>
        /// <param name="brief">true para guardar sin consultar a quién se tiene delante.</param>
        [CloudCodeFunction("Submit")]
        public async Task<Standing> Submit(IExecutionContext context, string board, int ms, int day, bool brief)
        {
            DateTime now = DateTime.UtcNow;
            int floor = board == RunRules.DailyBoard && day == RunRules.Day(now) ? DailyLimit(day) : 0;
            if (string.IsNullOrEmpty(context.PlayerId) || !RunRules.Valid(board, ms, day, now, floor)) return new Standing();

            IGameApiClient api = GameApiClient.Create();
            Guid project = Guid.Parse(context.ProjectId);
            string token = context.ServiceToken, player = context.PlayerId;

            var saved = await api.Leaderboards.AddLeaderboardPlayerScoreAsync(context, token, project, board, player, new AddLeaderboardScore(ms));
            var result = new Standing { Accepted = true, Rank = saved.Data.Rank + 1, BestMs = (int)saved.Data.Score };
            if (brief) return result;

            var page = await api.Leaderboards.GetLeaderboardScoresAsync(context, token, project, board, null, 0, 1);
            result.Total = Math.Max(page.Data.Total, result.Rank);
            if (result.Rank > 1)
            {
                var near = await api.Leaderboards.GetLeaderboardScoresPlayerRangeAsync(context, token, project, board, player, null, 1);
                List<LeaderboardEntry> list = near.Data.Results;
                int me = list.FindIndex(e => e.PlayerId == player);
                if (me > 0)
                {
                    result.AheadName = list[me - 1].PlayerName ?? "";
                    result.AheadMs = (int)list[me - 1].Score;
                }
            }
            return result;
        }

        static int DailyLimit(int day)
        {
            lock (Lock)
            {
                if (limitDay != day) { limitMs = Math.Max(1, RunRules.FastestMs(RunRules.Daily(day))); limitDay = day; }
                return limitMs;
            }
        }
    }
}
