using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    public enum Visibility { Unseen, Remembered, Visible }

    // One ledger per faction. Sources have stable IDs independent of their position.
    public sealed class Vision
    {
        readonly int radius;
        readonly Dictionary<int,(Vector2Int center,int range)> sources = new();
        readonly Dictionary<Vector2Int,int> coverage = new();
        public event Action Changed;
        public int Explored => coverage.Count;
        public Vision(int radius) => this.radius=radius;
        public int CountAt(Vector2Int p) => coverage.TryGetValue(p,out int n) ? n : 0;
        public Visibility At(Vector2Int p) => !coverage.TryGetValue(p,out int n) ?
            Visibility.Unseen : n>0 ? Visibility.Visible : Visibility.Remembered;

        public void SetSource(int id,Vector2Int center,int range)
        {
            if (HexGrid.Distance(center)>radius || range<0) throw new ArgumentOutOfRangeException();
            if (sources.TryGetValue(id,out var old))
            {
                if (old.center==center && old.range==range) return;
                Apply(old.center,old.range,-1);
            }
            sources[id]=(center,range);
            Apply(center,range,1);
            Changed?.Invoke();
        }

        public void RemoveSource(int id)
        {
            if (!sources.TryGetValue(id,out var old)) return;
            sources.Remove(id);
            Apply(old.center,old.range,-1);
            Changed?.Invoke();
        }

        void Apply(Vector2Int center,int range,int delta)
        {
            range=Math.Min(range,2*radius);
            for(int r=-range;r<=range;r++)
            for(int q=Math.Max(-range,-range-r);q<=Math.Min(range,range-r);q++)
            {
                var p=center+new Vector2Int(q,r);
                if(HexGrid.Distance(p)<=radius) coverage[p]=CountAt(p)+delta;
            }
        }
    }
}
