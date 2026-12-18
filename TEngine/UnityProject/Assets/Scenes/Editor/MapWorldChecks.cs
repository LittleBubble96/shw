using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForestMap.Editor
{
    public static class MapWorldChecks
    {
        static void Check(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException(message);
        }

        [MenuItem("Tools/Forest Map/Check vision and movement")]
        public static void Run()
        {
            var origin=Vector2Int.zero;
            var sight=new Vision(10);
            sight.SetSource(1,origin,3);
            Check(sight.Explored==37,"Vision radius");
            sight.SetSource(2,origin,2);
            Check(sight.CountAt(origin)==2,"Overlap");
            sight.SetSource(2,new Vector2Int(8,0),2);
            Check(sight.CountAt(origin)==1 && sight.CountAt(new Vector2Int(10,0))==1,"Moved source");
            sight.RemoveSource(2);
            Check(sight.At(new Vector2Int(10,0))==Visibility.Remembered,"Memory lost");
            sight.RemoveSource(1);
            Check(sight.At(origin)==Visibility.Remembered && sight.At(new Vector2Int(-8,0))==Visibility.Unseen,"Three states");

            var demo=new MapWorld(10,42,0);
            var memory=demo.Memory(1);
            var target=new Vector2Int(1,0);
            demo.SetOwner(target,2);
            demo.Build(target,2,SiteKind.Watchtower,2);
            Check(!memory.Sites.ContainsKey(target),"Hidden construction");
            int observer=demo.AllocateId();
            demo.Sight(1).SetSource(observer,target,1);
            Check(memory.Sites.ContainsKey(target) && memory.Owner(target)==2,"Survey site");
            demo.Sight(1).RemoveSource(observer);
            demo.Demolish(target,2);
            demo.SetOwner(target,3);
            Check(memory.Sites.ContainsKey(target) && memory.Owner(target)==2,"Lost last sighting");
            demo.Sight(1).SetSource(observer,target,1);
            Check(!memory.Sites.ContainsKey(target) && memory.Owner(target)==3,"Stale sighting");

            var session = new ForestSession(10,42,3,2,4);
            var tower = new Vector2Int(-1,0);
            Check(session.World.Terrain.Count == 331, "Default map size");
            Check(!session.ToggleTower(origin) && !session.ToggleTower(session.Explorer.Cell), "Occupied");
            Check(session.MoveTo(tower), "Start walk");
            session.Advance(.1f);
            Check(session.Explorer.Cell == Vector2Int.right && !session.ToggleTower(tower), "Mid-edge");
            Check(session.StopAfterStep() == origin, "Stop target");
            session.Advance(10);
            Check(!session.Moving && session.Explorer.Cell == origin, "Finish current edge");
            Check(session.ToggleTower(tower) && session.GetTowerAction(tower) == TowerAction.Remove, "Build");
            Check(session.ToggleTower(tower) && session.GetTowerAction(tower) == TowerAction.Build, "Remove");

            for(int seed=0;seed<50;seed++)
            {
                var game=new MapWorld(10,seed,3);
                var player=game.Sight(1);
                var start=new Vector2Int(1,0);
                var unit=new Scout(game,1,start,2);
                Check(player.Explored==37 && game.Terrain.Keys.Count(p=>game.Owner(p)==1)==7,"Start");
                Check(game.BorderMask(origin)==0 && game.BorderMask(start)==35,"Seven-cell outline");
                var east=new Vector2Int(2,0);
                Check(game.BorderMask(east)==0,"Neutral land");
                game.SetOwner(east,2);
                Check(game.BorderMask(east)==63 && (game.BorderMask(start)&1)!=0,"Shared frontier");
                game.SetOwner(east,1);
                Check((game.BorderMask(east)&8)==0 && (game.BorderMask(start)&1)==0,"Internal border");
                game.SetOwner(east,0);
                Check(game.Sight(2).Explored==0,"Faction leak");
                var slot=new Vector2Int(-1,0);
                Check(game.Build(slot,1,SiteKind.Watchtower,4),"Tower placement");
                Check(!game.Build(slot,1,SiteKind.Watchtower,4) && !game.Demolish(slot,2),"Invalid site command");
                Check(player.CountAt(origin)==3 && player.CountAt(new Vector2Int(-5,0))==1,"Tower sight");
                game.SetOwner(slot,2);
                Check(player.CountAt(origin)==2 && game.Sight(2).CountAt(slot)==1,"Transfer");
                Check(game.Demolish(slot,2) && game.Sight(2).CountAt(slot)==0,"Demolition");
                var route=new Queue<Vector2Int>();
                Check(!unit.Step(new Vector2Int(3,0)),"Teleport");
                foreach(var goal in game.Terrain.Keys.Where(p=>HexGrid.Distance(p)==5))
                {
                    if(!unit.Plan(goal,route)) continue;
                    while(route.Count>0 && game.Passable(route.Peek()))
                    {
                        var next=route.Dequeue();
                        Check(unit.Step(next) && player.CountAt(next)>0,"Unit movement");
                        Check(game.Owner(next)==(next==slot?2:HexGrid.Distance(next)<=1?1:0),"Sight changed ownership");
                    }
                }
                unit.Remove();
                Check(player.CountAt(origin)==1,"Village should remain lit");
            }
            Debug.Log("VISION RULES PASS");
        }
    }
}


