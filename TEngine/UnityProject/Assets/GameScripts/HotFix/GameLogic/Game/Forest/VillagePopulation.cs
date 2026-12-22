using System;
using System.Collections.Generic;
using GameConfig.forest;
using UnityEngine;

namespace ForestMap
{
    public enum VillageJob { Farmer, Woodcutter, Quarrier, Builder }

    public static class ProductionJobs
    {
        public static bool IsProduction(this SiteKind kind) =>
            kind is SiteKind.Farm or SiteKind.LumberMill or SiteKind.Quarry;
        public static VillageJob Job(this SiteKind kind) => kind switch
        {
            SiteKind.Farm => VillageJob.Farmer,
            SiteKind.LumberMill => VillageJob.Woodcutter,
            SiteKind.Quarry => VillageJob.Quarrier,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    // Village stock is independent of surveyed deposits. The single explorer is always on duty.
    public sealed class VillagePopulation
    {
        public const int DaySeconds = 60, RecruitFood = 5;
        readonly int[] basic = new int[4];
        readonly int[] employed = new int[3];
        readonly Dictionary<Vector2Int,int> crews = new();
        readonly ConfForestBuilding home;
        Vector2Int? construction;
        readonly int[] slots = new int[3];
        readonly ConfForestBuilding[] rules = new ConfForestBuilding[3];
        readonly MapWorld world;

        internal VillagePopulation(MapWorld world, Dictionary<SiteKind,ConfForestBuilding> buildings)
        {
            this.world = world;
            home = buildings[SiteKind.Home];
            foreach (var pair in buildings)
            {
                if (!pair.Key.IsProduction()) continue;
                int i = (int)pair.Key.Job();
                rules[i] = pair.Value;
            }
            // Reserve one free worker for housing, even when the table offers extra jobs.
            for (int i=0; i<rules.Length; i++)
                basic[i] = Math.Min(Idle-1,rules[i].VillageJobs);
            world.CellChanged += Recount;
        }

        void Recount(Vector2Int cell)
        {
            if (!world.Sites.TryGetValue(cell,out var changed) || changed.Faction!=MapWorld.Player)
            {
                crews.Remove(cell);
                if (construction==cell) { construction=null; work=0; }
            }
            Housing=8;
            Array.Clear(slots,0,slots.Length);
            Array.Clear(employed,0,employed.Length);
            foreach (var pair in world.Sites)
            {
                var site=pair.Value;
                if (site.Faction!=MapWorld.Player) continue;
                if (site.Kind==SiteKind.Home && construction!=pair.Key) Housing+=home.Housing;
                if (site.Kind.IsProduction())
                {
                    int i = (int)site.Kind.Job();
                    slots[i] += rules[i].Jobs;
                    employed[i] += Staff(pair.Key);
                }
            }
        }

        public int Capacity(VillageJob job) => job == VillageJob.Builder ? Population-1 :
            slots[(int)job]+rules[(int)job].VillageJobs;

        public int Staff(Vector2Int cell) => crews.TryGetValue(cell,out int n) ? n : 0;
        public bool AssignSite(Vector2Int cell,int delta)
        {
            if (!world.Sites.TryGetValue(cell,out var site) || site.Faction!=MapWorld.Player ||
                !site.Kind.IsProduction()) return false;
            int current=Staff(cell);
            if (!CanChange(current,rules[(int)site.Kind.Job()].Jobs,delta)) return false;
            crews[cell]=current+delta;
            Recount(cell);
            return true;
        }

        public bool CanAfford(ConfForestBuilding row) => Wood>=row.Wood && Stone>=row.Stone;
        internal void StartSite(Vector2Int cell,SiteKind kind,ConfForestBuilding row)
        {
            Wood-=row.Wood;
            Stone-=row.Stone;
            if (kind!=SiteKind.Home) return;
            construction=cell;
            Recount(cell);
        }
        double elapsed, work;
        public int Population { get; private set; } = 6;
        public int Housing { get; private set; } = 8;
        public int Idle => Population - 1 - Workers(VillageJob.Farmer) - Workers(VillageJob.Woodcutter)
                           - Workers(VillageJob.Quarrier) - Workers(VillageJob.Builder);
        public int Food { get; private set; } = 20;
        public int Wood { get; private set; } = 12;
        public int Stone { get; private set; } = 8;
        public int Day { get; private set; } = 1;
        public bool Building => construction.HasValue;
        public bool UnderConstruction(Vector2Int cell) => construction==cell;
        public int Progress => (int)(100 * work / home.Work);
        int Harvest => Gross(VillageJob.Farmer);
        public bool Shortage => Food + Harvest < Population;
        public bool CanRecruit => Population < Housing && Food >= RecruitFood;
        public int BasicWorkers(VillageJob job) => basic[(int)job];
        public int BasicCapacity(VillageJob job) => job==VillageJob.Builder ? Population-1 : rules[(int)job].VillageJobs;
        public int Workers(VillageJob job) => BasicWorkers(job)+(job==VillageJob.Builder ? 0 : employed[(int)job]);
        int Divisor(VillageJob job) => job!=VillageJob.Farmer && Shortage ? 2 : 1;
        public int BasicOutput(VillageJob job) => BasicWorkers(job)*rules[(int)job].VillageYield/Divisor(job);
        public int SiteOutput(Vector2Int cell, VillageJob job) => Staff(cell)*rules[(int)job].YieldPerWorker/Divisor(job);
        int Gross(VillageJob job)
        {
            var row = rules[(int)job];
            return employed[(int)job]*row.YieldPerWorker + BasicWorkers(job)*row.VillageYield;
        }
        public int Output(VillageJob job) => job switch
        {
            VillageJob.Farmer => Harvest,
            VillageJob.Builder => 0,
            _ => Gross(job)/Divisor(job)
        };

        bool CanChange(int current,int capacity,int delta) =>
            delta==1 ? Idle>0 && current<capacity : delta==-1 && current>0;

        public bool AssignBasic(VillageJob job, int delta)
        {
            if ((uint)job >= basic.Length || !CanChange(BasicWorkers(job),BasicCapacity(job),delta)) return false;
            basic[(int)job] += delta;
            return true;
        }

        public bool Recruit()
        {
            if (!CanRecruit) return false;
            Food -= RecruitFood;
            Population++;
            return true;
        }

        public void Tick(float seconds)
        {
            if (seconds <= 0 || float.IsInfinity(seconds) || float.IsNaN(seconds)) return;
            if (Building)
            {
                work += seconds * Workers(VillageJob.Builder);
                if (work >= home.Work)
                {
                    Housing += home.Housing;
                    construction = null;
                    work = 0;
                }
            }
            elapsed += seconds;
            while (elapsed >= DaySeconds)
            {
                elapsed -= DaySeconds;
                Day++;
                Wood += Output(VillageJob.Woodcutter);
                Stone += Output(VillageJob.Quarrier);
                Food = Math.Max(0, Food + Output(VillageJob.Farmer) - Population);
            }
        }
    }
}
