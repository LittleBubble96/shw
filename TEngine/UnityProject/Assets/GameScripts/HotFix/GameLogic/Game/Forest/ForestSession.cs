using System.Collections.Generic;
using GameConfig.forest;
using UnityEngine;

namespace ForestMap
{
    public enum SiteAction { None, Build, Remove, Unaffordable, NeedBuilder, Busy, HousingRequired }

    // One run. The renderer never supplies position or decides when sight changes.
    public sealed class ForestSession
    {
        readonly Queue<Vector2Int> route = new();
        readonly Dictionary<SiteKind,ConfForestBuilding> buildings = new();
        public ConfForestBuilding Rule(SiteKind kind) => buildings[kind];
        Vector2Int destination;
        public MapWorld World { get; }
        public Scout Explorer { get; }
        public VillagePopulation Village { get; }
        public bool Moving => route.Count > 0;
        public Vector2 Position { get; private set; }
        public Vector2 Heading { get; private set; }

        public ForestSession(int radius, int seed, int scoutSight, TbForestBuilding table)
        {
            foreach (SiteKind kind in System.Enum.GetValues(typeof(SiteKind)))
            {
                var row = table.Get(kind.ToString());
                if (row.Sight < 0 || row.Wood < 0 || row.Stone < 0 || row.VillageJobs < 0 ||
                    row.VillageYield < 0 || row.Jobs < 0 || row.YieldPerWorker < 0 ||
                    (kind.IsProduction() && row.Jobs == 0) ||
                    (kind==SiteKind.Home && (row.Housing<=0 || row.Work<=0)))
                    throw new System.InvalidOperationException($"Invalid ForestBuilding row: {kind}");
                buildings.Add(kind,row);
            }
            World = new MapWorld(radius, seed, Rule(SiteKind.Village).Sight);
            Village = new VillagePopulation(World, buildings);
            Explorer = new Scout(World, MapWorld.Player, new Vector2Int(1, 0), scoutSight);
            Position = HexGrid.Center(Explorer.Cell);
        }

        public bool MoveTo(Vector2Int target)
        {
            if (Moving || !Explorer.Plan(target, route)) return false;
            destination = target;
            return true;
        }

        // Finish the current edge, including its normal arrival and vision update.
        public Vector2Int StopAfterStep()
        {
            if (!Moving) return Explorer.Cell;
            destination = route.Peek();
            route.Clear();
            route.Enqueue(destination);
            return destination;
        }

        public bool Advance(float distance)
        {
            while (Moving && distance > 0)
            {
                if (!World.Passable(route.Peek()) && !Explorer.Plan(destination, route))
                {
                    Heading = Vector2.zero;
                    return false;
                }
                var next = route.Peek();
                var goal = HexGrid.Center(next);
                Heading = goal - HexGrid.Center(Explorer.Cell);
                float remaining = Vector2.Distance(goal, Position);
                if (distance < remaining)
                {
                    Position = Vector2.MoveTowards(Position, goal, distance);
                    break;
                }
                distance -= remaining;
                Position = goal;
                route.Dequeue();
                Explorer.Step(next);
                if (!Moving) Heading = Vector2.zero;
            }
            return true;
        }

        public SiteAction ActionAt(Vector2Int cell, SiteKind? placement = null)
        {
            if (Moving || Explorer.Cell == cell) return SiteAction.None;
            if (World.Sites.TryGetValue(cell, out var site))
            {
                if (placement!=null || site.Kind==SiteKind.Village || site.Faction!=MapWorld.Player)
                    return SiteAction.None;
                if (site.Kind==SiteKind.Home && !Village.UnderConstruction(cell) &&
                    Village.Housing-Rule(site.Kind).Housing<Village.Population) return SiteAction.HousingRequired;
                return SiteAction.Remove;
            }
            if (!World.CanBuild(cell,MapWorld.Player) || placement == SiteKind.Village) return SiteAction.None;
            var rule = Rule(placement ?? SiteKind.Watchtower);
            if (placement==SiteKind.Home)
            {
                if (Village.Building) return SiteAction.Busy;
                if (Village.Workers(VillageJob.Builder)==0) return SiteAction.NeedBuilder;
            }
            return Village.CanAfford(rule) ? SiteAction.Build : SiteAction.Unaffordable;
        }

        public bool ApplySite(Vector2Int cell, SiteKind? placement = null)
        {
            var action = ActionAt(cell,placement);
            if (action == SiteAction.Remove) return World.Demolish(cell,MapWorld.Player);
            if (action != SiteAction.Build) return false;
            var kind = placement ?? SiteKind.Watchtower;
            var rule = Rule(kind);
            if (!World.Build(cell,MapWorld.Player,kind,rule.Sight)) return false;
            Village.StartSite(cell,kind,rule);
            return true;
        }
    }
}
