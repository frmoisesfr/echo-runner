using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EchoRunner
{
    /// <summary>Convierte un MazeLayout en un nivel real. Lo usan el editor (para crear prefabs) y el Abismo (en vivo).</summary>
    public static class LevelAssembler
    {
        /// <param name="spawn">Cómo se crea cada pieza: Instantiate en juego, InstantiatePrefab en el editor.</param>
        public static LevelRoot Build(MazeLayout m, LevelPieces p, Func<Object, Transform, Object> spawn, int seed)
        {
            var level = (LevelRoot)spawn(p.levelTemplate, null); var root = level.transform; var rng = new System.Random(seed);
            Transform Group(string n) { var g = root.Find(n); if (g) return g; var o = new GameObject(n).transform; o.SetParent(root, false); return o; }
            Vector3 At(Vector2Int c) => new(c.x + .5f - m.width / 2f, c.y + .5f - m.height / 2f, 0f);
            T Place<T>(T prefab, string group, Vector2Int cell, string name) where T : Component { var o = (T)spawn(prefab, Group(group)); o.transform.localPosition = At(cell); o.name = name; return o; }

            level.Floor.transform.parent.localPosition = new Vector3(-m.width / 2f, -m.height / 2f, 0f);
            for (int x = 0; x < m.width; x++) for (int y = 0; y < m.height; y++)
            {
                var c = new Vector3Int(x, y, 0);
                if (m.floor[x, y]) level.Floor.SetTile(c, p.floors[rng.NextDouble() < .72 ? 0 : 1 + rng.Next(p.floors.Length - 1)]); else level.Walls.SetTile(c, p.wall);
            }
            level.PlayerSpawn.localPosition = At(m.start);
            Place(p.exit, "Objetivos", m.exit, "Portal_Salida");
            for (int i = 0; i < m.shards.Count; i++) Place(p.shard, "Objetivos", m.shards[i], $"Fragmento_{i + 1}");
            for (int i = 0; i < m.doors.Count; i++)
            {
                var d = Place(p.door, "Puzles", m.doors[i].cell, $"Puerta_{i + 1}"); if (!m.doors[i].vertical) d.transform.localRotation = Quaternion.identity; else d.transform.localRotation = Quaternion.Euler(0, 0, 90);
                Place(p.resonator, "Puzles", m.doors[i].resonator, $"Resonador_{i + 1}").doors = new[] { d };
            }
            for (int i = 0; i < m.spikes.Count; i++) Place(p.spikes, "Peligros", m.spikes[i], $"Puas_{i + 1}").PhaseOffset = (float)rng.NextDouble() * 3f;
            for (int i = 0; i < m.glass.Count; i++) Place(p.glass, "Peligros", m.glass[i], $"Cristales_{i + 1}");
            for (int i = 0; i < m.decoys.Count; i++) Place(p.decoy, "Objetos", m.decoys[i], $"Senuelo_{i + 1}");
            for (int i = 0; i < m.enemies.Count; i++)
            {
                var e = m.enemies[i]; var prefab = p.enemies[Mathf.Clamp(e.type, 0, p.enemies.Length - 1)]; var b = Place(prefab, "Enemigos", e.route[0], $"{prefab.name}_{i + 1}");
                var route = b.transform.Find("Patrulla"); if (!route) continue;
                for (int k = 0; k < e.route.Count && e.route.Count > 1; k++) { var w = new GameObject($"Punto_{k + 1}").transform; w.SetParent(route, false); w.position = root.TransformPoint(At(e.route[k])); }
            }
            return level;
        }
    }
}
