using System.Collections.Generic;
using GravityShift.Core;
using NUnit.Framework;
using UnityEditor;

namespace GravityShift.Tests
{
    public sealed class LevelTests
    {
        static LevelCatalog Catalog => AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/GravityShift/Settings/Catalogo.asset");

        [Test]
        public void TodosLosPrefabsDeNivelTienenSolucion()
        {
            Assert.AreEqual(24, Catalog.LevelCount);
            for (int i = 0; i < Catalog.LevelCount; i++)
            {
                Level level = Catalog.Get(i, out _, out _);
                SolverResult r = LevelSolver.Solve(level.ToSpec(), level.energy);
                Assert.IsTrue(r.Solved, $"Nivel {i + 1} «{level.title}» no tiene solución");
                Assert.LessOrEqual(r.Flips, level.parFlips, level.title);
            }
        }

        [Test]
        public void SinEnergiaNoSePuedeGanarUnNivelQueExigeCambiar()
        {
            Level level = Catalog.Get(0, out _, out _);
            Assert.IsFalse(LevelSolver.Solve(level.ToSpec(), 0).Solved);
        }

        [Test]
        public void ElGeneradorSiempreDaNivelesResolubles([Values(1, 4, 8, 14, 20)] int depth)
        {
            for (int seed = 0; seed < 40; seed++)
            {
                LevelSpec s = LevelGenerator.Generate(seed * 37 + 5, depth);
                Assert.IsTrue(LevelSolver.Solve(s, s.Energy).Solved, $"semilla {seed}, dificultad {depth}");
            }
        }

        [Test]
        public void LaMismaSemillaDaElMismoNivel()
        {
            LevelSpec a = LevelGenerator.Generate(20261225, 6, true), b = LevelGenerator.Generate(20261225, 6, true);
            CollectionAssert.AreEqual(a.Map, b.Map);
            Assert.AreEqual(a.TimeLimit, b.TimeLimit);
        }

        [Test]
        public void LasEstrellasPremianAhorroYRapidez()
        {
            Assert.AreEqual(3, ScoreRules.Stars(2, 9, 2, 10, out _, out _));
            Assert.AreEqual(2, ScoreRules.Stars(3, 9, 2, 10, out bool saver, out bool fast));
            Assert.IsFalse(saver);
            Assert.IsTrue(fast);
            Assert.AreEqual(1, ScoreRules.Stars(9, 99, 2, 10, out _, out _));
        }
    }
}
