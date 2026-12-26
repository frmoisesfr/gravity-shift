using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using GravityShift.Core;
using Object = UnityEngine.Object;

namespace GravityShift.Tests
{
    /// <summary>Ranking en la escena real con un servicio simulado, sin usar la red.</summary>
    public sealed class RankingFlowTests
    {
        sealed class FakeService : RankingService
        {
            public bool Offline;
            public string Name = "", Pending;
            public readonly Dictionary<string, int> Sent = new Dictionary<string, int>();

            public override bool Available => true;
            public override Task Connect() => Reply(true);
            public override Task Rename(string nickname) { if (!Offline) Name = nickname; return Reply(true); }
            public override string TakeNotice() { string t = Pending; Pending = null; return t; }

            public override Task<Standing> Submit(string board, int ms, int day, bool brief)
            {
                if (!Offline) Sent[board] = ms;
                return Reply(new Standing { Accepted = true, Rank = 2, Total = 9, BestMs = ms, AheadName = "Ana#1234", AheadMs = ms - 400 });
            }

            public override Task<RankingTable> Read(string board, int rows)
            {
                var t = new RankingTable { Total = 2 };
                t.Rows.Add(new RankingEntry { Rank = 1, Ms = 7000, Name = "Ana#1234" });
                if (Sent.TryGetValue(board, out int ms)) { t.Me = new RankingEntry { Rank = 2, Ms = ms, Name = Name, Mine = true }; t.Rows.Add(t.Me); }
                return Reply(t);
            }

            async Task<T> Reply<T>(T value)
            {
                await Task.Yield();
                if (Offline) throw new Exception("sin conexión");
                return value;
            }
        }

        GameApp app;
        FakeService service;

        [UnitySetUp]
        public IEnumerator Open()
        {
            Progress.InMemory = true;
            yield return SceneManager.LoadSceneAsync("GravityShift");
            yield return null;
            app = Object.FindAnyObjectByType<GameApp>();
            app.Ranking.Service = service = app.gameObject.AddComponent<FakeService>();
            while (app.Busy) yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close() { Progress.InMemory = false; yield return null; }

        static bool Shows(Component root, string text) =>
            root.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(text));

        static T Panel<T>() where T : Component => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        static IEnumerator Until(Func<bool> done, string what)
        {
            for (float t = 0; t < 5 && !done(); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(done(), what);
        }

        IEnumerator Win()
        {
            app.PlayCampaign(0);
            yield return null;
            while (app.Busy || app.Session.Level == null) yield return null;
            Progress.Complete(0, 3, 8);
            Panel<ResultPanel>().ShowWin(app, app.Session.Level, 3, true, true, 2, 8, false, 3);
        }

        [UnityTest]
        public IEnumerator ElegirApodoEnviaLasMarcasYApareceEnLaTabla()
        {
            Progress.Complete(0, 3, 8);
            app.OpenRanking("nivel_01");
            var panel = Panel<RankingPanel>();
            yield return Until(() => Shows(panel, "Ana"), "No se ve la tabla");
            Assert.IsEmpty(service.Sent, "Sin apodo no se envía nada");
            app.AskNickname(() => app.OpenRanking("nivel_01"));
            Panel<NicknamePanel>().GetComponentInChildren<TMP_InputField>().text = "Robo7";
            Panel<NicknamePanel>().Save();
            yield return Until(() => service.Sent.ContainsKey("nivel_01"), "No se envió la marca");
            Assert.AreEqual(8000, service.Sent["nivel_01"]);
            Assert.AreEqual("Robo7", Progress.Nickname);
            app.OpenRanking("nivel_01");
            yield return Until(() => Shows(panel, "0:08,00"), "No sale la marca propia");
        }

        [UnityTest]
        public IEnumerator LaPrimeraPartidaPideApodoYGuardaSola()
        {
            app.PlayCampaign(0);
            yield return null;
            var ask = Panel<NicknamePanel>();
            Assert.IsTrue(ask.Visible, "No pide el apodo");
            Assert.IsNull(app.Session.Level, "Empieza sin esperar al apodo");
            ask.GetComponentInChildren<TMP_InputField>().text = "Robo7";
            ask.Save();
            yield return Until(() => app.Session.Level != null && !app.Busy, "No empieza el nivel");
            Progress.Complete(0, 3, 8);
            Panel<ResultPanel>().ShowWin(app, app.Session.Level, 3, true, true, 2, 8, false, 3);
            yield return Until(() => service.Sent.ContainsKey("nivel_01") && service.Name == "Robo7", "No se guarda la marca");

            // Desde la portada se abre la tabla en la que está esa marca, no el reto vacío.
            Assert.AreEqual("nivel_01", Progress.LatestBoard);
            app.OpenRanking(Progress.LatestBoard);
            yield return Until(() => Shows(Panel<RankingPanel>(), "0:08,00"), "No sale la marca propia");
        }

        [UnityTest]
        public IEnumerator SinApodoSePuedeJugarIgual()
        {
            app.PlayCampaign(0);
            yield return null;
            var ask = Panel<NicknamePanel>();
            ask.GetComponentsInChildren<UnityEngine.UI.Button>().Last().onClick.Invoke();
            yield return Until(() => app.Session.Level != null, "Cerrar no deja jugar");
            Assert.AreEqual("", Progress.Nickname);
        }

        [UnityTest]
        public IEnumerator ElApodoElegidoSinConexionSeRegistraDespues()
        {
            service.Offline = true;
            app.Ranking.Join("Robo7");
            Progress.Complete(0, 3, 8);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("Robo7", Progress.Nickname);
            Assert.IsTrue(Progress.NameWaiting);
            service.Offline = false;
            app.Ranking.Sync();
            yield return Until(() => service.Name == "Robo7" && service.Sent.ContainsKey("nivel_01") && !Progress.NameWaiting, "No se registró");
        }

        [UnityTest]
        public IEnumerator AlTerminarSeVeElPuestoYQuienVaDelante()
        {
            Progress.Nickname = "Robo7";
            yield return Win();
            yield return Until(() => Shows(Panel<ResultPanel>(), "Puesto 2 de 9"), "No se ve el puesto");
            Assert.IsTrue(Shows(Panel<ResultPanel>(), "Te faltan 0,40 s para superar a Ana"));
        }

        [UnityTest]
        public IEnumerator SinConexionSeGuardaLaMarcaYSeEnviaDespues()
        {
            Progress.Nickname = "Robo7";
            service.Offline = true;
            yield return Win();
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.Contains(Progress.Unsent(), "nivel_01");
            app.OpenRanking("nivel_01");
            yield return Until(() => Shows(Panel<RankingPanel>(), "No hay conexión"), "No avisa del fallo");
            service.Offline = false;
            app.OpenRanking("nivel_01");
            yield return Until(() => service.Sent.ContainsKey("nivel_01"), "No se reenvió");
            yield return Until(() => Progress.Unsent().Count == 0, "Sigue pendiente");
        }

        [UnityTest]
        public IEnumerator ElAvisoDelServicioSeMuestra()
        {
            service.Pending = "Aviso de prueba";
            app.OpenRanking(RunRules.DailyBoard);
            yield return Until(() => Shows(Panel<NoticePanel>(), "Aviso de prueba"), "No se ve el aviso");
        }
    }
}
