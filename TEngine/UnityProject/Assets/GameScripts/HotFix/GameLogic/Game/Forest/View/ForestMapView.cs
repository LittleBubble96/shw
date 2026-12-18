using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    public sealed partial class ForestLevel
    {
        void CreateShadow()
        {
            falloff = new Texture2D(64,64, TextureFormat.RGBA32,true);
            for (int y=0; y<64; y++)
            for (int x=0; x<64; x++)
            {
                float a = Mathf.Clamp01(1 - new Vector2(x-31.5f,y-31.5f).sqrMagnitude/992f);
                falloff.SetPixel(x,y,new Color(.13f,.18f,.09f,a*a*.48f));
            }
            falloff.Apply(true,true);
            shadow = Sprite.Create(falloff,new Rect(0,0,64,64),Vector2.one*.5f,64);
        }

        void Populate()
        {
            if (scenery) { scenery.SetActive(false); Destroy(scenery); }
            scenery = new GameObject("Terrain");
            scenery.transform.SetParent(surface.transform,false);
            if (mask) Destroy(mask);
            mask = MeadowTerrain.WaterMask(Terrain,radius);
            coast.SetTexture("_WaterMask",mask);
            water.SetTexture("_WaterMask",mask);
            props.Clear();
            if (riverMesh) Destroy(riverMesh);
            riverMesh = RiverMesh.Build(Rivers);
            var channels = new GameObject("Rivers",typeof(MeshFilter),typeof(MeshRenderer));
            channels.transform.SetParent(scenery.transform,false);
            channels.GetComponent<MeshFilter>().sharedMesh = riverMesh;
            channels.GetComponent<MeshRenderer>().sharedMaterial = water;
            var rng = new System.Random(seed ^ 137);
            float Range(float lo,float hi) => Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            foreach (var entry in Terrain)
            {
                if (entry.Value.IsWater) continue;
                var center = HexGrid.Center(entry.Key);
                var banks = new List<Vector2>();
                GameObject group = null;
                foreach (var n in HexGrid.Neighbors(entry.Key,radius))
                    if (Terrain[n].IsWater || Rivers.Crosses(entry.Key,n))
                        banks.Add((HexGrid.Center(n)-center)/HexGrid.Width);
                void Place(Sprite sprite,float x,float y,float height,float aspect=1)
                {
                    if (!group)
                    {
                        group = new GameObject($"Props {entry.Key}");
                        group.transform.SetParent(scenery.transform,false);
                        group.SetActive(Sight.At(entry.Key)!=Visibility.Unseen);
                        props.Add(entry.Key,group);
                    }
                    Vector2 offset = new Vector2(x,y);
                    // Keep roots and small props inland on the actual water-facing sides.
                    if (sprite != peak && banks.Count>0)
                    {
                        foreach (var normal in banks)
                        {
                            float overhang = Vector2.Dot(offset,normal)-.38f;
                            if (overhang>0) offset -= normal*overhang;
                        }
                    }
                    Vector2 pos = center + offset;
                    var obj = new GameObject(sprite.name,typeof(SpriteRenderer));
                    obj.transform.SetParent(group.transform,false);
                    obj.transform.position = pos;
                    float size = height / sprite.bounds.size.y;
                    obj.transform.localScale = new Vector3(size*aspect,size,1);
                    var renderer = obj.GetComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.flipX = rng.Next(2)==0;
                    renderer.sortingOrder = -14000 + Mathf.RoundToInt(-pos.y*200);
                    if (sprite == tree || sprite == sapling)
                        renderer.color = Color.Lerp(new Color(.64f,.85f,.72f), Color.white, Range(0,1));
                    var shade = new GameObject("Shade",typeof(SpriteRenderer));
                    shade.transform.SetParent(group.transform,false);
                    shade.transform.position = pos;
                    float width = sprite.bounds.size.x*size*aspect;
                    shade.transform.localScale = new Vector3(width*1.5f,width*.47f,1);
                    var sr = shade.GetComponent<SpriteRenderer>();
                    sr.sprite = shadow;
                    sr.sortingOrder = -30000;
                }
                switch (entry.Value.Kind)
                {
                    case Landform.Mountain:
                        Place(peak,Range(-.1f,.1f),-.52f,1.27f+(entry.Value.Elevation-920)*.0014f,1.06f);
                        // One shared saddle per pair, behind the front peak.
                        foreach (var n in HexGrid.Neighbors(entry.Key,radius))
                        {
                            if (n.y < entry.Key.y || n.y == entry.Key.y && n.x < entry.Key.x) continue;
                            if (Terrain[n].Kind != Landform.Mountain) continue;
                            var offset = (HexGrid.Center(n)-center)*.5f;
                            Place(peak,offset.x,offset.y-.41f,Range(.9f,1.16f),1.34f);
                        }
                        Place(peak,Range(-.57f,-.34f),-.61f,Range(.48f,.85f));
                        Place(rock,.42f,-.63f,.25f);
                        break;
                    case Landform.Hill:
                        Place(rock,Range(-.31f,.21f),Range(-.29f,.06f),Range(.41f,.66f));
                        Place(rock,Range(.16f,.49f),Range(-.48f,-.33f),Range(.23f,.39f));
                        Place(tuft,Range(-.53f,-.23f),-.44f,.18f);
                        break;
                    case Landform.Forest:
                        int count = rng.Next(5,9);
                        float turn = Range(0,6.28f);
                        for (int i=0; i<count; i++)
                        {
                            float angle = turn + 2.4f*i;
                            float d = Mathf.Sqrt((float)i/count)*(banks.Count>0 ? .53f : .68f);
                            Place(rng.Next(3)==0 ? sapling : tree,Mathf.Cos(angle)*d,
                                Mathf.Sin(angle)*d*.83f-.22f,Range(.42f,.76f));
                        }
                        break;
                    default:
                        if (rng.Next(4)!=0)
                            Place(rng.Next(4)==0 ? flowers : tuft,Range(-.49f,.49f),Range(-.55f,.35f),Range(.12f,.22f));
                        break;
                }
            }
            actors=new MapActors(Game,scenery.transform,house,watchtower,baiLu,walkFrames,shadow);
            actors.Pose(HexGrid.Center(Explorer.Cell),Vector2.zero);
            fog?.Dispose();
            fog=new FogView(radius,paper);
            RefreshVision();
        }

        Mesh Build()
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var cells = new List<Vector3>();
            var triangles = new List<int>();
            float w = HexGrid.Width * .5f;
            Vector2[] corners = { new(0,1), new(w,.5f), new(w,-.5f), new(0,-1), new(-w,-.5f), new(-w,.5f) };
            for (int r = -radius; r <= radius; r++)
            for (int q = Mathf.Max(-radius,-radius-r); q <= Mathf.Min(radius,radius-r); q++)
            {
                var center = HexGrid.Center(new Vector2Int(q,r));
                meshCells.Add(new Vector2Int(q,r));
                int first = vertices.Count;
                for (int i = -1; i < 6; i++)
                {
                    var p = i < 0 ? center : center + corners[i];
                    // Shared edges must project to identical pixels under opaque fog.
                    p.x = Mathf.Round(p.x/w)*w;
                    vertices.Add(p);
                    uv.Add(p / 8f); // Continuous grass across shared edges.
                    cells.Add(new Vector3(q, r, i < 0 ? 1 : 0));
                    if (i < 0) continue;
                    triangles.Add(first);
                    triangles.Add(first + 1 + i);
                    triangles.Add(first + 1 + (i+1)%6);
                }
            }
            var result = new Mesh { name = "Hex meadow", subMeshCount = 4 };
            result.SetVertices(vertices);
            result.SetUVs(0, uv);
            result.SetUVs(1, cells);
            result.SetTriangles(triangles, 0);
            result.SetTriangles(triangles, 1);
            result.SetTriangles(triangles, 2);
            result.SetTriangles(triangles, 3);
            return result;
        }

        void RefreshSite(Vector2Int cell)
        {
            if(Sight.At(cell)!=Visibility.Visible) return;
            UpdateCells();
        }

        void RefreshVision()
        {
            fog.Refresh(Sight,meshCells);
            UpdateCells();
        }

        void UpdateCells()
        {
            visibility.Clear();
            borderColors.Clear();
            foreach (var p in meshCells)
            {
                var status=Sight.At(p);
                bool known=status!=Visibility.Unseen;
                actors.RefreshSite(p);
                if(props.TryGetValue(p,out var group))
                    group.SetActive(known && !memory.Sites.ContainsKey(p));
                var state = new Vector3((int)status,(int)Game.Survey(p,MapWorld.Player).Kind,
                    known ? Game.BorderMask(p,memory) : 0);
                Color32 color=state.z>0 ? BorderColor(memory.Owner(p)) : Color.clear;
                for (int i=0; i<7; i++)
                {
                    visibility.Add(state);
                    borderColors.Add(color);
                }
            }
            mesh.SetUVs(2,visibility);
            mesh.SetColors(borderColors);
            if(!session.Moving && Terrain.ContainsKey(selection)) SelectCell(selection);
        }

        void Grid(bool visible)
        {
            showGrid=visible;
            territory.SetFloat("_Grid",visible?1:0);
        }

        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if(!paper) { Graphics.Blit(source,destination); return; }
            float height=2*view.orthographicSize;
            var p=transform.position;
            paper.SetVector("_View",new Vector4(p.x,p.y,height*view.aspect,height));
            Graphics.Blit(source,destination,paper);
        }
    }
}
