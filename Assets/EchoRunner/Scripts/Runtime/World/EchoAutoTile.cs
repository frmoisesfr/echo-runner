using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EchoRunner
{
    /// <summary>Muro inteligente de 47 piezas: elige su sprite según los 8 vecinos. Se pinta con la Tile Palette normal.</summary>
    [CreateAssetMenu(menuName = "Echo Runner/Auto Tile", fileName = "TILE_Wall")]
    public class EchoAutoTile : TileBase
    {
        [Tooltip("Máscara de vecinos de cada sprite (N, NE, E, SE, S, SO, O, NO)")] public int[] masks = Array.Empty<int>();
        public Sprite[] sprites = Array.Empty<Sprite>();
        [NonSerialized] Dictionary<int, Sprite> lookup;

        static readonly Vector3Int[] Dirs = { new(0, 1), new(1, 1), new(1, 0), new(1, -1), new(0, -1), new(-1, -1), new(-1, 0), new(-1, 1) };

        public override void OnEnable() { base.OnEnable(); lookup = null; }

        public override void RefreshTile(Vector3Int p, ITilemap map) { map.RefreshTile(p); foreach (var d in Dirs) map.RefreshTile(p + d); }

        public override void GetTileData(Vector3Int p, ITilemap map, ref TileData data)
        {
            int m = 0; for (int i = 0; i < 8; i++) if (map.GetTile(p + Dirs[i]) == this) m |= 1 << i;
            for (int i = 1; i < 8; i += 2) if ((m >> (i - 1) & 1) == 0 || (m >> ((i + 1) % 8) & 1) == 0) m &= ~(1 << i);
            if (lookup == null || lookup.Count == 0) { lookup = new Dictionary<int, Sprite>(); for (int i = 0; i < masks.Length && i < sprites.Length; i++) lookup[masks[i]] = sprites[i]; }
            data.sprite = lookup.TryGetValue(m, out var s) ? s : sprites.Length > 0 ? sprites[0] : null;
            data.color = Color.white; data.transform = Matrix4x4.identity; data.flags = TileFlags.LockTransform; data.colliderType = Tile.ColliderType.Grid;
        }
    }
}
