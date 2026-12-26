using System;
using System.Collections.Generic;
using System.Linq;
using EchoRanking.Cloud;
using EchoRunner.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EchoRunner.Tests
{
    public class RankingTests
    {
        [Test] public void MenosPulsosMenosDeteccionesYMenosTiempoSiempreSuman()
        {
            int best = RankingRules.Points(0, 8, 0, 0, 45); Assert.AreEqual(10000, best);
            int normal = RankingRules.Points(4, 8, 1, 40, 45); Assert.Greater(RankingRules.Points(3, 8, 1, 40, 45), normal); Assert.Greater(RankingRules.Points(4, 8, 0, 40, 45), normal); Assert.Greater(RankingRules.Points(4, 8, 1, 30, 45), normal);
            Assert.AreEqual(0, RankingRules.Points(500, 8, 999, 9999, 45) / 10, "nunca baja de cero");
        }

        [Test] public void LaMemoriaYElSigiloGananALaVelocidad()
            => Assert.Greater(RankingRules.Points(3, 8, 0, 60, 45), RankingRules.Points(14, 8, 2, 12, 45));

        [Test] public void SeRechazanLasPartidasImposibles()
        {
            Assert.IsNull(RankingRules.Check(0, 2, 0, 20, 25)); Assert.IsNotNull(RankingRules.Check(0, 2, 0, 3, 25)); Assert.IsNotNull(RankingRules.Check(0, 2, 0, 60, 20)); Assert.IsNotNull(RankingRules.Check(0, -1, 0, 20, 25));
            Assert.IsNotNull(RankingRules.Check(12, 2, 0, 200, 250)); Assert.IsNotNull(RankingRules.Check(0, 2, 0, double.NaN, 25)); Assert.IsNotNull(RankingRules.Check(0, 2, 0, double.PositiveInfinity, 25));
        }

        /// <summary>El fallo del 26-12-2026: el servidor dormido se enteraba tarde del comienzo y la partida del primer nivel se perdía.</summary>
        [TestCase(14f, 0f)] [TestCase(14f, 5f)] [TestCase(14f, 30f)] [TestCase(120f, 20f)]
        public void UnaPartidaAnotadaTardeTambienPuntua(float time, float sinceRegistered)
            => Assert.IsNull(RankingRules.Check(0, 3, 0, time, sinceRegistered + RankingService.SecondsToWait(time, sinceRegistered)));

        /// <summary>Si falla: actualiza RankingRules con los valores del mensaje y despliega el módulo EchoRanking.</summary>
        [Test] public void ElServidorConoceLosNivelesActuales()
        {
            var levels = LevelBakery.Catalog.levels; Assert.AreEqual(levels.Length, RankingRules.Levels); float speed = AssetDatabase.FindAssets("t:PlayerConfig").Select(g => AssetDatabase.LoadAssetAtPath<PlayerConfig>(AssetDatabase.GUIDToAssetPath(g))).Max(c => c.runSpeed); var path = new List<Vector2>();
            for (int i = 0; i < levels.Length; i++)
            {
                Assert.AreEqual(levels[i].parPulses, RankingRules.ParPulses[i], $"pulsos par, nivel {i + 1}"); Assert.AreEqual(levels[i].parTime, RankingRules.ParTime[i], .01, $"tiempo par, nivel {i + 1}");
                var root = UnityEngine.Object.Instantiate(levels[i].prefab);
                try
                {
                    var nav = root.Navigator; nav.Build(); Vector2 start = root.PlayerSpawn.position, exit = root.GetComponentInChildren<ExitPortal>(true).transform.position;
                    float Length(Vector2 a, Vector2 b) { Assert.IsTrue(nav.FindPath(a, b, path)); float t = 0f; for (int k = 1; k < path.Count; k++) t += Vector2.Distance(path[k - 1], path[k]); return t; }
                    float dist = Length(start, exit); foreach (var s in root.GetComponentsInChildren<EchoShard>(true)) dist = Mathf.Max(dist, Length(start, s.transform.position) + Length(s.transform.position, exit));
                    double min = dist / speed; Assert.That(RankingRules.MinTime[i], Is.InRange(min * .8, min * .95), $"tiempo mínimo, nivel {i + 1}: {min * .9:0.0}");
                }
                finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
            }
        }

        [Test] public void LaSemanaDelServidorCoincideConElReinicio()
        {
            var monday = new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc); Assert.AreEqual(RankingRules.Week(monday.AddSeconds(-1)) + 1, RankingRules.Week(monday)); Assert.AreEqual(-1, RankingRules.Week(new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Utc)));
            Assert.AreEqual(TimeSpan.FromSeconds(1), RankingService.UntilReset(monday.AddSeconds(-1))); Assert.AreEqual(TimeSpan.FromDays(7), RankingService.UntilReset(monday));
        }

        [Test] public void LasTemporadasDeCampeonesCoincidenConElServidor()
        {
            Assert.AreEqual(0, RankingRules.Week(RankingService.SeasonOne)); Assert.AreEqual(0, RankingService.SeasonEnding(RankingService.SeasonOne), "lo anterior a la primera temporada no da corona");
            Assert.AreEqual(1, RankingService.SeasonEnding(RankingService.SeasonOne.AddDays(7).AddSeconds(5)));
        }

        [TestCase(0, "Muñón_7")] [TestCase(11, "a-b-c")] [TestCase(3, "")]
        public void ElEnlaceDeUnRetoSeLeeIgualQueSeEscribe(int level, string name)
        {
            var c = ChallengeService.Parse("https://x.io/juego/" + ChallengeService.Query(new ChallengeService.Challenge { level = level, points = 8583, name = name })).Value;
            Assert.AreEqual(level, c.level); Assert.AreEqual(8583, c.points); Assert.AreEqual(name == "" ? ChallengeService.Anonymous : name, c.name);
        }

        [TestCase("https://x.io/")] [TestCase("https://x.io/?reto=")] [TestCase("https://x.io/?reto=0-500-Ana")] [TestCase("https://x.io/?reto=1-99999-Ana")] [TestCase("https://x.io/?reto=1--5-Ana")] [TestCase("https://x.io/?reto=a-b")]
        public void SeIgnoranLosRetosMalFormados(string url) => Assert.IsNull(ChallengeService.Parse(url));

        [Test] public void UnApodoNoPermitidoNoSeEnsena() => Assert.AreEqual(ChallengeService.Anonymous, ChallengeService.Parse("https://x.io/?reto=1-500-%3Csize%3D99%3E").Value.name);

        [TestCase("Eco_7", true)] [TestCase("Muñón", true)] [TestCase("ab", false)] [TestCase("a b c", false)] [TestCase("<size=99>", false)] [TestCase("demasiadolargo", false)] [TestCase("M1erda", false)] [TestCase("", false)]
        public void ElApodoSeComprueba(string name, bool ok) => Assert.AreEqual(ok, Nickname.Problem(name) == null, Nickname.Problem(name));

        [Test] public void ElApodoSeEnsenaSinElNumeroDelServicio() { Assert.AreEqual("Ana", Nickname.Display("Ana#1234")); Assert.AreEqual("Eco 1234", Nickname.Display("Eco#1234")); }
    }
}
