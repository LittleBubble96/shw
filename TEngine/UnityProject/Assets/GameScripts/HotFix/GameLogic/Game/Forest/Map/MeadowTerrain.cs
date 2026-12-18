using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    public enum Landform { Meadow, Forest, Hill, Mountain, Lake, Sea }

    public readonly struct TerrainCell
    {
        public readonly int Elevation;
        public bool IsWater => Kind == Landform.Lake || Kind == Landform.Sea;
        public readonly Landform Kind;
        public TerrainCell(int elevation, Landform kind)
        {
            Elevation = elevation;
            Kind = kind;
        }
    }

    public static class MeadowTerrain
    {
        static void ShapeWater(Dictionary<Vector2Int,TerrainCell> cells, int radius, float x, float y)
        {
            if (radius < 3) return;
            var keys = new List<Vector2Int>(cells.Keys);
            var sea = new Queue<Vector2Int>();
            void Flood(Vector2Int p)
            {
                cells[p] = new TerrainCell(0,Landform.Sea);
                sea.Enqueue(p);
            }
            foreach (var p in keys)
                if (HexGrid.Distance(p)==radius) Flood(p);

            // Only flood inwards from open sea, leaving isolated basins inland.
            while (sea.Count>0)
            {
                foreach (var p in HexGrid.Neighbors(sea.Dequeue(),radius))
                {
                    int depth = radius-HexGrid.Distance(p);
                    if (cells[p].IsWater || depth>=radius-2) continue;
                    var pos = HexGrid.Center(p);
                    float noise = Mathf.PerlinNoise(x+pos.x*.14f,y+pos.y*.14f);
                    if (depth < .45f+Mathf.Min(5,radius*.31f)*(1-noise) && cells[p].Kind!=Landform.Mountain)
                        Flood(p);
                }
            }
            // Keep the lake enclosed by at least one land cell. Grow from
            // the lowest available basin along its lowest connected rim.
            if (radius < 6) return;
            var candidates = new HashSet<Vector2Int>();
            Vector2Int basin = default;
            int lowest = int.MaxValue;
            foreach (var p in keys)
            {
                if (HexGrid.Distance(p)<2 || cells[p].IsWater || cells[p].Elevation>=440) continue;
                bool inland=true;
                foreach (var n in HexGrid.Neighbors(p,radius))
                    if (cells[n].IsWater) inland=false;
                if (!inland) continue;
                candidates.Add(p);
                if (cells[p].Elevation>=lowest) continue;
                lowest=cells[p].Elevation;
                basin=p;
            }
            if (lowest==int.MaxValue) return;
            var rim = new List<Vector2Int> { basin };
            for (int i=0; i<Mathf.Clamp(radius/2,3,10) && rim.Count>0; i++)
            {
                var p = rim[0];
                foreach (var n in rim)
                    if (cells[n].Elevation < cells[p].Elevation) p=n;
                rim.Remove(p);
                candidates.Remove(p);
                cells[p]=new TerrainCell(lowest,Landform.Lake);
                foreach (var n in HexGrid.Neighbors(p,radius))
                    if (candidates.Contains(n) && !rim.Contains(n)) rim.Add(n);
            }
        }
        // Blend overlapping radial footprints to round the shore while keeping
        // the same cell centers as the selection grid. Red = water, green = lake.
        public static Texture2D WaterMask(IReadOnlyDictionary<Vector2Int,TerrainCell> cells, int radius)
        {
            int size = (radius+2)*40;
            var pixels = new Color32[size*size];
            const int range=17;
            for (int r=-radius-1; r<=radius+1; r++)
            for (int q=-radius-1; q<=radius+1; q++)
            {
                var p=new Vector2Int(q,r);
                if (radius<3 || HexGrid.Distance(p)>radius+1) continue;
                if (cells.TryGetValue(p,out var cell) && !cell.IsWater) continue;
                var center = HexGrid.Center(p)*10 + Vector2.one*((size-1)*.5f);
                int cx=Mathf.RoundToInt(center.x), cy=Mathf.RoundToInt(center.y);
                for (int j=cy-range; j<=cy+range; j++)
                for (int i=cx-range; i<=cx+range; i++)
                {
                    float d = (new Vector2(i,j)-center).magnitude / HexGrid.Width / 10;
                    if (d>=1) continue;
                    int index=j*size+i;
                    var c=pixels[index];
                    c.r=(byte)Mathf.Min(255,c.r+Mathf.RoundToInt(255*(1-d*d*(3-2*d))));
                    if (cell.Kind==Landform.Lake) c.g=255;
                    pixels[index]=c;
                }
            }
            var mask=new Texture2D(size,size,TextureFormat.RGBA32,false,true)
                { name="Shoreline", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
            mask.SetPixels32(pixels);
            mask.Apply(false,true);
            return mask;
        }

        public static Dictionary<Vector2Int,TerrainCell> Generate(int radius, int seed)
        {
            var rng = new System.Random(seed);
            int turns = rng.Next(6);
            var peaks = new HashSet<Vector2Int>();
            // Each step in r changes q by 0 or -1, so the ridge never skips a hex.
            int start = Mathf.Max(2, Mathf.RoundToInt(radius * .36f));
            for (int band = start; band < radius; band += 7)
            for (int side = -1; side <= 1; side += 2)
            {
                int length = Mathf.Min(radius, rng.Next(5,10));
                int offset = rng.Next(-radius/3, radius/3+1);
                int q = side * band;
                for (int r = 0; r <= length; r++)
                {
                    int row = r + offset - length/2;
                    if (r == 0) q -= Mathf.FloorToInt(row * .5f);
                    else if (rng.NextDouble() < .5) q--;
                    var p = new Vector2Int(q,row);
                    for (int k = 0; k < turns; k++) p = new Vector2Int(-p.y,p.x+p.y);
                    if (HexGrid.Distance(p) > 1 && HexGrid.Distance(p) <= radius) peaks.Add(p);
                }
            }
            peaks.RemoveWhere(p => !HasPeakNeighbor(p));
            bool HasPeakNeighbor(Vector2Int p)
            {
                foreach (var n in HexGrid.Neighbors(p,radius))
                    if (peaks.Contains(n)) return true;
                return false;
            }

            var result = new Dictionary<Vector2Int,TerrainCell>();
            float x = rng.Next(100,5000), y = rng.Next(100,5000);
            for (int r = -radius; r <= radius; r++)
            for (int q = Mathf.Max(-radius,-radius-r); q <= Mathf.Min(radius,radius-r); q++)
            {
                var p = new Vector2Int(q,r);
                Vector2 pos = HexGrid.Center(p);
                float h = Mathf.PerlinNoise(x+pos.x*.12f,y+pos.y*.12f);
                float moisture = Mathf.PerlinNoise(y+pos.x*.16f,x+pos.y*.16f);
                var kind = Landform.Meadow;
                if (peaks.Contains(p)) kind = Landform.Mountain;
                else if (HexGrid.Distance(p) > 1 && (h > .74f || HasPeakNeighbor(p) && h > .41f))
                    kind = Landform.Hill;
                else if (p != Vector2Int.zero && moisture > .54f) kind = Landform.Forest;
                int elevation = Mathf.RoundToInt(Mathf.Clamp01(h)*420);
                if (kind == Landform.Hill) elevation += 440;
                if (kind == Landform.Mountain) elevation += 920;
                result.Add(p,new TerrainCell(elevation,kind));
            }
            ShapeWater(result,radius,x,y);
            return result;
        }
    }
}


