using System.Collections.Generic;
using UnityEngine;
using Node = ForestMap.RiverNetwork.Junction;

namespace ForestMap
{
    public static class RiverMesh
    {
        // Draw each bank/water band for the whole network before the next band.
        // Round caps overlap at forks without leaving a bank across the water.
        static readonly (float scale,Color32 tint)[] Bands = {
            (1.44f,new Color32(134,112,74,255)),
            (1.30f,new Color32(226,197,140,255)),
            (1.08f,new Color32(225,245,209,255)),
            (.96f,new Color32(115,207,197,255)),
            (.68f,new Color32(64,166,182,255))
        };

        readonly struct Sample
        {
            public readonly Vector2 Point;
            public readonly float Radius;
            public Sample(Vector2 point,float radius) { Point=point; Radius=radius; }
        }

        static List<Sample> Reach(Node start)
        {
            float width = .055f + .055f*Mathf.Sqrt(start.Flow);
            var controls = new List<Vector2> { start.Position };
            var previous = start;
            var v = start.Next;
            while (v.Next != null && v.Incoming == 1)
            {
                // Soften the repeating hex zigzag without moving either end of a reach.
                var p = v.Position;
                float bend = Mathf.PerlinNoise(37+p.x*.47f,17+p.y*.47f);
                var offset = Vector2.Perpendicular((v.Next.Position-previous.Position).normalized);
                float drift = Mathf.PerlinNoise(86+p.x*.34f,39+p.y*.34f)-.5f;
                controls.Add(Vector2.Lerp(p,(previous.Position+v.Next.Position)*.5f,.12f+.62f*bend)
                    + offset*Mathf.Clamp(drift*.42f,-.13f,.13f));
                previous = v;
                v = v.Next;
            }
            controls.Add(v.Position);
            var path = new List<Sample> { new(start.Position,start.Incoming==0 ? width*1.35f : width) };
            for (int i=1; i<controls.Count-1; i++)
            {
                var a = (controls[i-1]+controls[i])*.5f;
                var b = (controls[i]+controls[i+1])*.5f;
                for (int k=0; k<8; k++)
                {
                    float t = k/8f;
                    Vector2 p = Vector2.Lerp(Vector2.Lerp(a,controls[i],t),Vector2.Lerp(controls[i],b,t),t);
                    float variation = Mathf.PerlinNoise(80+p.x,80+p.y)-.5f;
                    path.Add(new Sample(p,width*(1+.67f*variation)));
                }
            }
            path.Add(new Sample(v.Position,width));
            if (v.Outlet.HasValue)
                path.Add(new Sample(v.Position+(v.Position-previous.Position)*.42f,width*1.8f));
            return path;
        }

        public static Mesh Build(RiverNetwork rivers)
        {
            var reaches = new List<List<Sample>>();
            var visited = new HashSet<Node>();
            foreach (var head in rivers.Sources)
                for (var n=head; n.Next!=null && visited.Add(n); n=n.Next)
                    if (n.Incoming!=1) reaches.Add(Reach(n));

            var points = new List<Vector3>();
            var colors = new List<Color32>();
            var indices = new List<int>();
            foreach (var band in Bands)
            {
                int Add(Vector2 p)
                {
                    points.Add(p);
                    colors.Add(band.tint);
                    return points.Count-1;
                }
                void Cap(Sample s)
                {
                    int center = Add(s.Point);
                    for (int k=0; k<=16; k++)
                    {
                        float angle = k*Mathf.PI/8;
                        int id = Add(s.Point+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*s.Radius*band.scale);
                        if (k==0) continue;
                        indices.Add(center); indices.Add(id); indices.Add(id-1);
                    }
                }
                foreach (var path in reaches)
                {
                    for (int i=0; i<path.Count; i++)
                    {
                        var tangent = path[Mathf.Min(i+1,path.Count-1)].Point-path[Mathf.Max(0,i-1)].Point;
                        var side = Vector2.Perpendicular(tangent.normalized)*path[i].Radius*band.scale;
                        int j = Add(path[i].Point+side);
                        Add(path[i].Point-side);
                        if (i==0) continue;
                        indices.Add(j-2); indices.Add(j); indices.Add(j-1);
                        indices.Add(j-1); indices.Add(j); indices.Add(j+1);
                    }
                    Cap(path[0]);
                    Cap(path[path.Count-1]);
                }
            }
            var mesh = new Mesh { name="River channels" };
            if (points.Count>65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            return mesh;
        }
    }
}



