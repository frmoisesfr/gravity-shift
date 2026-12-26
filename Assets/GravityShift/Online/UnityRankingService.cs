using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GravityShift.Core;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

namespace GravityShift.Online
{
    /// <summary>Ranking mundial con los servicios de Unity: sesión anónima, tablas y revisión en el servidor.</summary>
    public sealed class UnityRankingService : RankingService
    {
        // El editor usa un entorno aparte para que las pruebas no ensucien las tablas reales.
        [SerializeField] string environment = "production", testEnvironment = "pruebas";
        Task connecting;
        string notice;
        long noticeDate;

        public override bool Available => !string.IsNullOrEmpty(Application.cloudProjectId);

        public override async Task Connect()
        {
            if (UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn) return;
            // Varias pantallas pueden pedir conexión a la vez: comparten el mismo intento.
            Task attempt = connecting ??= SignIn();
            try { await attempt; }
            finally { if (connecting == attempt) connecting = null; }
        }

        async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) 
            {
                bool test = Application.isEditor || Application.absoluteURL.Contains("ranking=" + testEnvironment);
                await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(test ? testEnvironment : environment));
            }
            IAuthenticationService auth = AuthenticationService.Instance;
            try { await auth.SignInAnonymouslyAsync(); }
            catch (AuthenticationException e) when (e.Notifications != null) { Keep(e.Notifications); throw; }
            // Avisos legales de Unity para el jugador (Ley de Servicios Digitales europea).
            if (long.TryParse(auth.LastNotificationDate, out long last) && last > Progress.NoticeRead)
                Keep(await auth.GetNotificationsAsync());
        }

        void Keep(List<Notification> list)
        {
            if (list == null) return;
            foreach (Notification n in list)
                if (long.TryParse(n.CreatedAt, out long at) && at > Progress.NoticeRead && at > noticeDate)
                {
                    noticeDate = at;
                    notice = n.Message;
                }
        }

        public override string TakeNotice()
        {
            string text = notice;
            if (text != null) Progress.NoticeRead = noticeDate;
            notice = null;
            return text;
        }

        public override async Task Rename(string nickname)
        {
            await Connect();
            await AuthenticationService.Instance.UpdatePlayerNameAsync(nickname);
        }

        public override async Task<Standing> Submit(string board, int ms, int day, bool brief)
        {
            await Connect();
            var data = new Dictionary<string, object> { ["board"] = board, ["ms"] = ms, ["day"] = day, ["brief"] = brief };
            return await CloudCodeService.Instance.CallModuleEndpointAsync<Standing>("RankingMundial", "Submit", data);
        }

        public override async Task<RankingTable> Read(string board, int rows)
        {
            await Connect();
            string me = AuthenticationService.Instance.PlayerId;
            LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(board, new GetScoresOptions { Limit = rows });
            var table = new RankingTable { Total = page.Total };
            foreach (LeaderboardEntry e in page.Results)
            {
                RankingEntry row = Row(e, me);
                table.Rows.Add(row);
                if (row.Mine) table.Me = row;
            }
            if (table.Me == null && page.Total > page.Results.Count)
                try { table.Me = Row(await LeaderboardsService.Instance.GetPlayerScoreAsync(board), me); }
                catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound) { }
            return table;
        }

        static RankingEntry Row(LeaderboardEntry e, string me) =>
            new RankingEntry { Rank = e.Rank + 1, Name = Nickname.Display(e.PlayerName), Ms = (int)e.Score, Mine = e.PlayerId == me };
    }
}
