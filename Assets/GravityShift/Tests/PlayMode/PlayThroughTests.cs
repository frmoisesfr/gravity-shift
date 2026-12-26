using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GravityShift.Tests
{
    /// <summary>Un piloto automático completa los niveles con la física y los mandos del juego.</summary>
    public sealed class PlayThroughTests
    {
        GameApp app;

        [UnitySetUp]
        public IEnumerator Open()
        {
            Progress.InMemory = true;
            yield return SceneManager.LoadSceneAsync("GravityShift");
            yield return null;
            app = Object.FindAnyObjectByType<GameApp>();
            app.Ranking.Service = null; // sin red ni petición de apodo
            while (app.Busy) yield return null;
            WorldFx.Speed = 8;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            WorldFx.Speed = 1;
            Progress.InMemory = false;
            yield return null;
        }

        IEnumerator Ready()
        {
            yield return null;
            while (app.Busy || app.Session.Level == null) yield return null;
            app.SkipIntro();
            while (!app.Session.Running) yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CampañaCompleta([Values(1, 2, 3, 4, 5, 6)] int world)
        {
            var bad = new List<string>();
            for (int i = (world - 1) * 4; i < world * 4; i++)
            {
                app.PlayCampaign(i);
                yield return Ready();
                Level level = app.Session.Level;
                var pilot = new Autopilot(app);
                yield return pilot.Run(90);
                string line = $"Nivel {i + 1} «{level.title}»: {(pilot.Won ? "GANADO" : "FALLO")}{pilot.Report}, meta {level.parTime:0.0}s, límite {level.timeLimit:0.0}s, cambios {app.Robot.Gravity.FlipsUsed}/{level.parFlips}, estrellas {Progress.Stars(i)}";
                Debug.Log("[PILOTO] " + line);
                if (!pilot.Won) bad.Add(line);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SinFinSeSupera()
        {
            app.PlayEndless();
            for (int n = 0; n < 8; n++)
            {
                yield return Ready();
                Level level = app.Session.Level;
                var pilot = new Autopilot(app);
                yield return pilot.Run(90);
                Debug.Log($"[PILOTO] Sin fin {app.Depth}: {(pilot.Won ? "GANADO" : "FALLO")}{pilot.Report}, meta {level.parTime:0.0}s");
                Assert.IsTrue(pilot.Won, $"Sin fin {app.Depth}: {pilot.Report}");
                app.NextLevel();
                while (app.Session.Level == level) yield return null;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator RetoDiarioSeSupera()
        {
            app.PlayDaily();
            yield return Ready();
            var pilot = new Autopilot(app);
            yield return pilot.Run(90);
            Debug.Log($"[PILOTO] Reto diario: {pilot.Won}{pilot.Report}");
            Assert.IsTrue(pilot.Won, pilot.Report);
            Assert.IsTrue(Progress.DailyDone);
        }

        [UnityTest]
        public IEnumerator FlipGravityGastaEnergiaYSeBloqueaAlAgotarla()
        {
            app.PlayCampaign(0);
            yield return Ready();
            GravityController g = app.Robot.Gravity;
            int start = g.Energy;
            for (int i = 0; i < start; i++)
            {
                g.FlipGravity();
                yield return new WaitForSeconds(0.9f);
            }
            Assert.AreEqual(0, g.Energy);
            int sign = g.Sign;
            bool denied = false;
            g.Denied += noEnergy => denied = noEnergy;
            g.FlipGravity();
            Assert.IsTrue(denied);
            Assert.AreEqual(sign, g.Sign);
        }

        [UnityTest]
        public IEnumerator PausaDetieneElReloj()
        {
            app.PlayCampaign(0);
            yield return Ready();
            app.TogglePause();
            yield return null;
            float t = app.Session.Elapsed;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(t, app.Session.Elapsed, 0.001f);
            app.TogglePause();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.Greater(app.Session.Elapsed, t);
        }
    }
}
