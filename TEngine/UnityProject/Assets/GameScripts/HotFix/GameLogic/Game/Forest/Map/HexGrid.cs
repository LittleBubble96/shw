using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    // Pointy-top axial coordinates. One world unit from center to corner.
    public static class HexGrid
    {
        public const float Width = 1.73205081f;
        static readonly Vector2Int[] Steps = {
            new(1, 0), new(0, 1), new(-1, 1), new(-1, 0), new(0, -1), new(1, -1)
        };

        public static Vector2Int Neighbor(Vector2Int p,int direction) => p+Steps[direction];

        public static int Distance(Vector2Int a) =>
            Mathf.Max(Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.y)), Mathf.Abs(a.x + a.y));

        public static IEnumerable<Vector2Int> Neighbors(Vector2Int cell, int radius)
        {
            foreach (var step in Steps)
                if (Distance(cell + step) <= radius) yield return cell + step;
        }

        public static Vector2 Center(Vector2Int cell) =>
            new(Width * (cell.x + .5f * cell.y), 1.5f * cell.y);

        public static Vector2Int Pick(Vector2 position)
        {
            float r = position.y / 1.5f, q = position.x / Width - r * .5f;
            int x = Mathf.RoundToInt(q), y = Mathf.RoundToInt(r), z = Mathf.RoundToInt(-q-r);
            // Restore x+y+z=0 by correcting the component with greatest rounding error.
            float dx = Mathf.Abs(x-q), dy = Mathf.Abs(y-r), dz = Mathf.Abs(z+q+r);
            if (dx > dy && dx > dz) x = -y-z;
            else if (dy > dz) y = -x-z;
            return new Vector2Int(x, y);
        }
    }
}

