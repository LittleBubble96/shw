using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    // Each observer retains immutable values, never live references to hidden sites.
    public sealed class MapMemory
    {
        readonly Dictionary<Vector2Int,int> owners=new();
        readonly Dictionary<Vector2Int,Site> sites=new();
        readonly Vision sight;
        readonly MapWorld world;
        public IReadOnlyDictionary<Vector2Int,Site> Sites => sites;
        public int Owner(Vector2Int p) => owners.TryGetValue(p,out var id) ? id : 0;

        internal MapMemory(MapWorld world,Vision sight)
        {
            this.world=world;
            this.sight=sight;
            sight.Changed+=ObserveVisible;
            world.CellChanged+=Observe;
            ObserveVisible();
        }

        void ObserveVisible()
        {
            foreach(var cell in world.Terrain.Keys) Observe(cell);
        }

        void Observe(Vector2Int p)
        {
            if(sight.At(p)!=Visibility.Visible) return;
            owners[p]=world.Owner(p);
            if(world.Sites.TryGetValue(p,out var site)) sites[p]=site;
            else sites.Remove(p);
        }
    }
}
