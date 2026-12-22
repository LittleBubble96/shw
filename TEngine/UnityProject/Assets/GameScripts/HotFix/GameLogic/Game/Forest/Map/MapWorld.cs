using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    public enum SiteKind { Village, Watchtower, Farm, LumberMill, Quarry, Home }
    public readonly struct Site
    {
        public readonly int Id, Faction, Range;
        public readonly SiteKind Kind;
        internal Site(int id,int faction,SiteKind kind,int range)
        {
            Id=id; Faction=faction; Kind=kind; Range=range;
        }
    }

    // Simulation only. No Camera, scene objects or Unity lifecycle dependencies.
    public sealed class MapWorld
    {
        public const int Player=1;
        public readonly int Radius;
        public readonly IReadOnlyDictionary<Vector2Int,TerrainCell> Terrain;
        public readonly RiverNetwork Rivers;
        readonly Deposits deposits;
        readonly Dictionary<Vector2Int,int> owners=new();
        readonly Dictionary<Vector2Int,Site> sites=new();
        readonly Dictionary<int,Vision> vision=new();
        readonly Dictionary<int,MapMemory> memories=new();
        public MapMemory Memory(int faction)
        {
            if(!memories.TryGetValue(faction,out var memory))
                memories.Add(faction,memory=new MapMemory(this,Sight(faction)));
            return memory;
        }
        int nextId;
        public event Action<Vector2Int> CellChanged;
        public IReadOnlyDictionary<Vector2Int,Site> Sites => sites;

        public MapWorld(int radius,int seed,int villageRange)
        {
            Radius=radius;
            Terrain=MeadowTerrain.Generate(radius,seed);
            Rivers=new RiverNetwork(Terrain,radius);
            deposits=new Deposits(Terrain,Rivers,radius,seed);
            SetOwner(Vector2Int.zero,Player);
            foreach(var p in HexGrid.Neighbors(Vector2Int.zero,radius)) SetOwner(p,Player);
            Build(Vector2Int.zero,Player,SiteKind.Village,villageRange);
        }

        public int AllocateId() => ++nextId;
        public Vision Sight(int faction)
        {
            if(!vision.TryGetValue(faction,out var result)) vision.Add(faction,result=new Vision(Radius));
            return result;
        }
        public Deposit Survey(Vector2Int p,int faction) =>
            Sight(faction).At(p)==Visibility.Unseen ? default : deposits.At(p);
        public int Owner(Vector2Int p) => owners.TryGetValue(p,out int owner) ? owner : 0;
        // Bits run counterclockwise from the east edge, matching HexGrid.Steps.
        public int BorderMask(Vector2Int p,MapMemory observer=null)
        {
            int Read(Vector2Int pos) => observer==null ? Owner(pos) : observer.Owner(pos);
            int owner=Read(p), mask=0;
            if(owner==0) return 0;
            for(int i=0;i<6;i++)
                if(Read(HexGrid.Neighbor(p,i))!=owner) mask |= 1<<i;
            return mask;
        }

        public void SetOwner(Vector2Int p,int faction)
        {
            if(!Terrain.ContainsKey(p) || faction<0) throw new ArgumentOutOfRangeException();
            if(Owner(p)==faction) return;
            if(sites.TryGetValue(p,out var old))
            {
                if(faction==0) throw new InvalidOperationException("Remove the building before releasing land.");
                Sight(old.Faction).RemoveSource(old.Id);
                sites[p]=new Site(old.Id,faction,old.Kind,old.Range);
                Sight(faction).SetSource(old.Id,p,old.Range);
            }
            owners[p]=faction;
            CellChanged?.Invoke(p);
        }

        public bool Passable(Vector2Int p) => Terrain.TryGetValue(p,out var t) &&
            !t.IsWater && t.Kind!=Landform.Mountain;
        public bool CanBuild(Vector2Int p,int faction) =>
            faction>0 && Owner(p)==faction && Passable(p) && !sites.ContainsKey(p);
        public bool Build(Vector2Int p,int faction,SiteKind kind,int range)
        {
            if(range<0 || !CanBuild(p,faction)) return false;
            var site=new Site(AllocateId(),faction,kind,range);
            sites.Add(p,site);
            Sight(faction).SetSource(site.Id,p,range);
            CellChanged?.Invoke(p);
            return true;
        }
        public bool Demolish(Vector2Int p,int faction)
        {
            if(!sites.TryGetValue(p,out var site) || site.Faction!=faction) return false;
            sites.Remove(p);
            Sight(faction).RemoveSource(site.Id);
            CellChanged?.Invoke(p);
            return true;
        }
    }

    public sealed class Scout
    {
        readonly MapWorld world;
        readonly Vision vision;
        readonly int id;
        public Vector2Int Cell { get; private set; }
        public int Range { get; private set; }
        public Scout(MapWorld world,int faction,Vector2Int cell,int range)
        {
            this.world=world;
            id=world.AllocateId();
            vision=world.Sight(faction);
            Cell=cell;
            SetRange(range);
        }
        public void SetRange(int range)
        {
            vision.SetSource(id,Cell,range);
            Range=range;
        }
        public void Remove() => vision.RemoveSource(id);

        public bool Step(Vector2Int next)
        {
            if(HexGrid.Distance(next-Cell)!=1 || !world.Passable(next)) return false;
            Cell=next;
            vision.SetSource(id,Cell,Range);
            return true;
        }

        // Plan through unknown ground optimistically. Replan when an obstacle
        // becomes visible, never reveal distant terrain through the chosen route.
        public bool Plan(Vector2Int goal,Queue<Vector2Int> route)
        {
            route.Clear();
            if(!world.Terrain.ContainsKey(goal) || goal==Cell) return false;
            var parent=new Dictionary<Vector2Int,Vector2Int> { [Cell]=Cell };
            var open=new Queue<Vector2Int>();
            open.Enqueue(Cell);
            while(open.Count>0)
            {
                var p=open.Dequeue();
                if(p==goal)
                {
                    var path=new Stack<Vector2Int>();
                    while(p!=Cell) { path.Push(p); p=parent[p]; }
                    foreach(var step in path) route.Enqueue(step);
                    return true;
                }
                foreach(var n in HexGrid.Neighbors(p,world.Radius))
                {
                    if(parent.ContainsKey(n)) continue;
                    if(vision.At(n)!=Visibility.Unseen && !world.Passable(n)) continue;
                    parent.Add(n,p);
                    open.Enqueue(n);
                }
            }
            return false;
        }
    }
}


