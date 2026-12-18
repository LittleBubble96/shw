using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    public enum ResourceKind { None, Wood, Food, Stone, Iron, Fish }

    public readonly struct Deposit
    {
        public readonly ResourceKind Kind;
        public readonly int Amount;
        public Deposit(ResourceKind kind,int amount)
        {
            Kind=kind;
            Amount=amount;
        }
    }

    internal sealed class Deposits
    {
        readonly Dictionary<Vector2Int,Deposit> deposits = new();
        public Deposit At(Vector2Int p) => deposits[p];

        public Deposits(IReadOnlyDictionary<Vector2Int,TerrainCell> land, RiverNetwork rivers, int radius, int seed)
        {
            var rng = new System.Random(seed ^ 0x132fd5);
            foreach (var pair in land)
            {
                var p=pair.Key;
                int roll=rng.Next(100);
                var kind = pair.Value.Kind switch
                {
                    Landform.Forest => ResourceKind.Wood,
                    Landform.Mountain => roll<60 ? ResourceKind.Iron : ResourceKind.Stone,
                    Landform.Hill => roll<22 ? ResourceKind.Iron : ResourceKind.Stone,
                    Landform.Sea => roll<20 ? ResourceKind.Fish : ResourceKind.None,
                    Landform.Lake => ResourceKind.Fish,
                    _ => roll<(rivers.IsRiparian(p) ? 80 : 38) ? ResourceKind.Food : ResourceKind.None
                };
                int amount=kind switch
                {
                    ResourceKind.Wood => rng.Next(35,71),
                    ResourceKind.Food => rng.Next(14,32)+(rivers.IsRiparian(p)?10:0),
                    ResourceKind.Stone => rng.Next(24,51),
                    ResourceKind.Iron => rng.Next(12,26),
                    ResourceKind.Fish => rng.Next(16,41),
                    _ => 0
                };
                deposits[p]=p==Vector2Int.zero ? default : new Deposit(kind,amount);
            }

            var ring=new List<Vector2Int>(HexGrid.Neighbors(Vector2Int.zero,radius));
            // Reserve natural deposits first, then use empty meadows or duplicates
            // for small starter caches. Never replace the central settlement site.
            var required=new[] { ResourceKind.Wood, ResourceKind.Food, ResourceKind.Stone };
            var missing=new List<ResourceKind>();
            foreach (var kind in required)
            {
                int index=ring.FindIndex(p=>deposits[p].Kind==kind);
                if (index<0) missing.Add(kind);
                else ring.RemoveAt(index);
            }
            foreach (var kind in missing)
            {
                int index=ring.FindIndex(p=>deposits[p].Kind==ResourceKind.None);
                if(index<0) index=ring.FindIndex(p=>land[p].Kind==Landform.Meadow);
                if(index<0) index=rng.Next(ring.Count);
                deposits[ring[index]]=new Deposit(kind,rng.Next(12,21));
                ring.RemoveAt(index);
            }
        }
    }
}
