using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    public sealed class RiverNetwork
    {
        // Integer lattice: x in half hex widths, y in half corner radii.
        static readonly Vector2Int[] Corners = {
            new(0,2), new(1,1), new(1,-1), new(0,-2), new(-1,-1), new(-1,1)
        };

        public sealed class Junction
        {
            public readonly Vector2 Position;
            public readonly List<Vector2Int> Banks = new(3);
            internal readonly List<Junction> Links = new(3);
            internal readonly int Id;
            internal int Cost = int.MaxValue;
            internal int Height;
            internal bool Mountain;
            public Landform? Outlet { get; internal set; }
            public int WaterLevel { get; internal set; }
            public int Flow { get; internal set; }
            public int Incoming { get; internal set; }
            public Junction Next { get; internal set; }

            internal Junction(Vector2Int key, int id)
            {
                Position = new Vector2(key.x * HexGrid.Width * .5f, key.y * .5f);
                Id = id;
            }
        }

        readonly List<Junction> sources = new();
        readonly Dictionary<Vector2Int,List<Vector2Int>> crossings = new();
        public IReadOnlyList<Junction> Sources => sources;
        public bool IsRiparian(Vector2Int cell) => crossings.ContainsKey(cell);
        public bool Crosses(Vector2Int a, Vector2Int b) =>
            crossings.TryGetValue(a,out var neighbors) && neighbors.Contains(b);

        public RiverNetwork(IReadOnlyDictionary<Vector2Int,TerrainCell> terrain, int radius)
        {
            var outlets = new Dictionary<Vector2Int,TerrainCell>();
            foreach (var pair in terrain)
            {
                if (!pair.Value.IsWater) continue;
                var center = new Vector2Int(2*pair.Key.x+pair.Key.y,3*pair.Key.y);
                foreach (var corner in Corners) outlets[center+corner] = pair.Value;
            }
            var vertices = new Dictionary<Vector2Int,Junction>();
            var nodes = new List<Junction>();
            foreach (var pair in terrain)
            {
                if (pair.Value.IsWater) continue;
                var cell = pair.Key;
                var center = new Vector2Int(2*cell.x+cell.y,3*cell.y);
                Junction previous = null;
                for (int i=0; i<=6; i++)
                {
                    var key = center + Corners[i%6];
                    if (!vertices.TryGetValue(key,out var v))
                    {
                        v = new Junction(key,nodes.Count);
                        nodes.Add(v);
                        vertices.Add(key,v);
                    }
                    if (i<6)
                    {
                        v.Banks.Add(cell);
                        v.Height += pair.Value.Elevation;
                        v.Mountain |= pair.Value.Kind == Landform.Mountain;
                    }
                    if (previous != null && !previous.Links.Contains(v))
                    {
                        previous.Links.Add(v);
                        v.Links.Add(previous);
                    }
                    previous = v;
                }
            }
            foreach (var pair in vertices)
                if (outlets.TryGetValue(pair.Key,out var water))
                {
                    pair.Value.Height = water.Elevation * pair.Value.Banks.Count;
                    pair.Value.Outlet = water.Kind;
                }
            Drain(nodes);
            for (int i=0; i<Math.Max(1,radius/3+1); i++)
            {
                Junction best = null;
                float score = -1;
                foreach (var v in nodes)
                {
                    if (v.Flow != 0 || v.Next == null) continue;
                    int length = 0;
                    var end = v;
                    while (end.Next != null && end.Flow == 0)
                    {
                        end = end.Next;
                        length++;
                    }
                    bool lakeInlet = i==0 && end.Outlet==Landform.Lake;
                    int minLength = lakeInlet ? 3 : Mathf.Clamp(radius-2,1,5);
                    if (length < minLength) continue;
                    float distance = 6;
                    foreach (var other in sources)
                        distance = Mathf.Min(distance, Vector2.Distance(v.Position,other.Position));
                    if (distance < Math.Min(3,radius*.6f)) continue;
                    float rank = length + distance + v.Height*.009f + (v.Mountain ? 12 : 0);
                    if (end.Next != null && end.Flow > 0) rank += 8;
                    if (lakeInlet) rank += 35;
                    if (rank > score) { best = v; score = rank; }
                }
                if (best == null) break;
                sources.Add(best);
                for (var v=best; v!=null; v=v.Next)
                {
                    v.Flow++;
                    if (v.Flow > 1 || v.Next == null) continue;
                    v.Next.Incoming++;
                    var a = v.Banks.Find(v.Next.Banks.Contains);
                    var b = v.Banks.Find(p => p != a && v.Next.Banks.Contains(p));
                    Register(a,b);
                    Register(b,a);
                }
            }
        }

        void Register(Vector2Int a, Vector2Int b)
        {
            if (!crossings.TryGetValue(a,out var cells)) crossings.Add(a,cells = new List<Vector2Int>());
            cells.Add(b);
        }

        // Flood inland from all outlets. Fill depressions to the spill level;
        // the strictly increasing path cost breaks ties on flat water.
        static void Drain(List<Junction> nodes)
        {
            var queue = new SortedSet<(int cost,int id)>();
            foreach (var v in nodes)
            {
                v.Height /= v.Banks.Count;
                if (v.Banks.Count == 3) continue;
                v.Cost = v.WaterLevel = v.Height;
                queue.Add((v.Cost,v.Id));
            }
            while (queue.Count != 0)
            {
                var item = queue.Min;
                queue.Remove(item);
                var v = nodes[item.id];
                foreach (var u in v.Links)
                {
                    if (u.Banks.Count != 3) continue;
                    int cost = v.Cost + 18 + v.Height/12 + Math.Max(0,v.WaterLevel-u.Height);
                    if (cost >= u.Cost) continue;
                    queue.Remove((u.Cost,u.Id));
                    u.Next = v;
                    u.WaterLevel = Math.Max(v.WaterLevel,u.Height);
                    u.Cost = cost;
                    queue.Add((cost,u.Id));
                }
            }
        }
    }
}



