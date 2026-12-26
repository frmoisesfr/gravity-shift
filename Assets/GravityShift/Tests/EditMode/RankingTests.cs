using System;
using NUnit.Framework;
using GravityShift.Core;
using GravityShift.EditorTools;

namespace GravityShift.Tests
{
    /// <summary>Reglas del ranking: qué marcas valen, apodos y marcas pendientes de enviar.</summary>
    public sealed class RankingTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 26, 23, 59, 0, DateTimeKind.Utc);

        [SetUp] public void Open() => Progress.InMemory = true;
        [TearDown] public void Close() => Progress.InMemory = false;

        [Test]
        public void LosLimitesDelServidorCorrespondenALosNiveles() =>
            CollectionAssert.AreEqual(LevelTools.FastestTimes(), CampaignLimits.FastestMs,
                "Ha cambiado un nivel: usa el menú Gravity Shift/Actualizar límites del ranking y vuelve a publicar el módulo");

        [Test]
        public void SeRechazanLasMarcasImposibles()
        {
            int fastest = CampaignLimits.FastestMs[0];
            Assert.IsTrue(RunRules.Valid("nivel_01", fastest, 0, Now));
            Assert.IsFalse(RunRules.Valid("nivel_01", fastest - 1, 0, Now));
            Assert.IsFalse(RunRules.Valid("nivel_01", RunRules.SlowestMs + 1, 0, Now));
            foreach (string board in new[] { "nivel_00", "nivel_25", "nivel_1", "nivel_-1", "otra", "", null })
                Assert.IsFalse(RunRules.Valid(board, 60000, 0, Now), board);
        }

        [Test]
        public void ElRetoSoloValeEnSuDia()
        {
            int day = RunRules.Day(Now);
            Assert.AreEqual(20261226, day);
            Assert.IsTrue(RunRules.Valid(RunRules.DailyBoard, 60000, day, Now));
            Assert.IsFalse(RunRules.Valid(RunRules.DailyBoard, 60000, day, Now.AddMinutes(2)));
            Assert.IsFalse(RunRules.Valid(RunRules.DailyBoard, RunRules.FastestMs(RunRules.Daily(day)) - 1, day, Now));
        }

        [Test]
        public void TodosLosApodosPropuestosValen()
        {
            for (int i = 1; i < 3000; i++) { string n = Nickname.Suggest(i * 7919); Assert.IsTrue(Nickname.Allowed(n), n); }
        }

        [TestCase("Ana", true)] [TestCase("Íñigo_7", true)] [TestCase("ab", false)] [TestCase("con espacio", false)]
        [TestCase("M1erd4", false)] [TestCase("f_u_c_k", false)] [TestCase("DemasiadoLargo", false)] [TestCase("<b>x</b>", false)]
        public void FiltroDeApodos(string name, bool allowed) => Assert.AreEqual(allowed, Nickname.Allowed(name));

        [Test]
        public void LosNombresAjenosSeMuestranLimpios()
        {
            Assert.AreEqual("Ana", Nickname.Display("Ana#1234"));
            Assert.AreEqual("Robot1234", Nickname.Display("fuck#1234"));
            Assert.AreEqual("Robot1234", Nickname.Display("<size=90>#1234"));
        }

        [Test]
        public void SoloQuedanPendientesLasMarcasMejores()
        {
            Progress.Complete(1, 2, 12.345f);
            CollectionAssert.AreEqual(new[] { "nivel_02" }, Progress.Unsent());
            Progress.MarkSent("nivel_02", 12345);
            Progress.Complete(1, 3, 13);
            Assert.IsEmpty(Progress.Unsent());
            Assert.IsTrue(Progress.Complete(1, 3, 11.9f));
            CollectionAssert.AreEqual(new[] { "nivel_02" }, Progress.Unsent());
            Progress.CompleteDaily(20200101, 30);
            CollectionAssert.DoesNotContain(Progress.Unsent(), RunRules.DailyBoard, "Un reto de otro día ya no cuenta");
        }

        [Test]
        public void TextosDelRanking()
        {
            Assert.AreEqual("1:05,32", Ranking.Clock(65329));
            Assert.AreEqual("Te faltan 0,40 s para superar a Ana", Ranking.Describe(new Standing { Rank = 2, BestMs = 9400, AheadMs = 9000, AheadName = "Ana#1" }));
            Assert.AreEqual("Empatas con Ana", Ranking.Describe(new Standing { Rank = 2, BestMs = 9000, AheadMs = 9000, AheadName = "Ana#1" }));
        }
    }
}
