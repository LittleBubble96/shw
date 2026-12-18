using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    public enum TowerAction { None, Build, Remove }

    // One run. The renderer never supplies position or decides when sight changes.
    public sealed class ForestSession
    {
        readonly Queue<Vector2Int> route = new();
        readonly int towerSight;
        Vector2Int destination;
        public MapWorld World { get; }
        public Scout Explorer { get; }
        public bool Moving => route.Count > 0;
        public Vector2 Position { get; private set; }
        public Vector2 Heading { get; private set; }

        public ForestSession(int radius, int seed, int villageSight, int scoutSight, int towerSight)
        {
            this.towerSight = towerSight;
            World = new MapWorld(radius, seed, villageSight);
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

        public TowerAction GetTowerAction(Vector2Int cell)
        {
            if (Moving) return TowerAction.None;
            if (World.Sites.TryGetValue(cell, out var site))
                return site.Kind == SiteKind.Watchtower && site.Faction == MapWorld.Player
                    ? TowerAction.Remove : TowerAction.None;
            return cell != Explorer.Cell && World.CanBuild(cell, MapWorld.Player)
                ? TowerAction.Build : TowerAction.None;
        }

        public bool ToggleTower(Vector2Int cell) => GetTowerAction(cell) switch
        {
            TowerAction.Build => World.Build(cell, MapWorld.Player, SiteKind.Watchtower, towerSight),
            TowerAction.Remove => World.Demolish(cell, MapWorld.Player),
            _ => false
        };
    }
}
