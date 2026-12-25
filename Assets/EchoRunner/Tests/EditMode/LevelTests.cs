using EchoRunner.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace EchoRunner.Tests
{
    /// <summary>Garantías de diseño: todo laberinto tiene solución y la dificultad nunca baja.</summary>
    public class LevelTests
    {
        static DifficultyProfile Profile => AssetDatabase.LoadAssetAtPath<DifficultyProfile>("Assets/EchoRunner/Data/DifficultyProfile.asset");

        [Test] public void LosNivelesDeCampanaSePuedenCompletar()
        {
            foreach (var d in LevelBakery.Catalog.levels) { string error = LevelBakery.Validate(d.prefab); Assert.IsTrue(string.IsNullOrEmpty(error), $"{d.name}: {error}"); }
            string lab = LevelBakery.Validate(LevelBakery.Catalog.lab.prefab); Assert.IsTrue(string.IsNullOrEmpty(lab), lab);
        }

        [Test] public void ElAbismoSiempreTieneSolucion([Values(1, 3, 6, 10, 16, 40)] int depth)
        {
            var s = Profile.Evaluate(UnityEngine.Mathf.Min(1.5f, .2f + depth * .085f));
            for (int seed = 1; seed <= 150; seed++) { var m = MazeGenerator.Generate(seed * 7919, s); Assert.IsTrue(m.IsSolvable(), $"semilla {seed * 7919}, profundidad {depth}"); Assert.IsTrue(m.IsSolvable(m.GuardedCells()), $"un enemigo quieto tapa el paso, semilla {seed * 7919}"); Assert.AreEqual(s.shards, m.shards.Count, $"fragmentos, semilla {seed * 7919}"); }
        }

        [Test] public void LaMismaSemillaDaElMismoLaberinto()
        {
            var s = Profile.Evaluate(.6f); var a = MazeGenerator.Generate(1234, s); var b = MazeGenerator.Generate(1234, s);
            Assert.AreEqual(a.exit, b.exit); CollectionAssert.AreEqual(a.floor, b.floor); CollectionAssert.AreEqual(a.shards, b.shards);
        }

        [Test] public void LaDificultadCreceDeFormaContinua()
        {
            var last = Profile.Evaluate(0f);
            for (float t = .05f; t <= 1.5f; t += .05f)
            {
                var n = Profile.Evaluate(t); Assert.LessOrEqual(n.memorySeconds, last.memorySeconds + .001f); Assert.LessOrEqual(n.energyRegen, last.energyRegen + .001f);
                Assert.GreaterOrEqual(n.enemySpeed, last.enemySpeed - .001f); Assert.GreaterOrEqual(n.enemyHearing, last.enemyHearing - .001f); Assert.GreaterOrEqual(n.enemies, last.enemies); Assert.GreaterOrEqual(n.width * n.height, last.width * last.height); last = n;
            }
        }

        [Test] public void LaAyudaSoloLlegaTrasVariasDerrotasYTieneTope()
        {
            var p = Profile; Assert.AreEqual(0f, p.AssistAmount(0)); Assert.AreEqual(0f, p.AssistAmount(p.failuresBeforeAssist - 1)); Assert.Greater(p.AssistAmount(p.failuresBeforeAssist), 0f); Assert.LessOrEqual(p.AssistAmount(99), p.maxAssist);
        }
    }

    public class StateMachineTests
    {
        class Probe : EnemyState { readonly EnemyStateId id; public int entered, exited; public Probe(EnemyStateId i) : base(null) => id = i; public override EnemyStateId Id => id; public override void Enter() => entered++; public override void Exit() => exited++; }

        [Test] public void CadaCambioSaleDeUnEstadoYEntraEnOtro()
        {
            var m = new EnemyStateMachine(); var a = new Probe(EnemyStateId.Patrol); var b = new Probe(EnemyStateId.Chase); m.Add(a); m.Add(b);
            m.Go(EnemyStateId.Patrol); m.Tick(.5f); Assert.AreEqual(.5f, m.TimeInState, .001f); m.Go(EnemyStateId.Chase);
            Assert.AreEqual(1, a.entered); Assert.AreEqual(1, a.exited); Assert.AreEqual(1, b.entered); Assert.AreEqual(EnemyStateId.Chase, m.CurrentId); Assert.AreEqual(0f, m.TimeInState);
        }
    }
}
