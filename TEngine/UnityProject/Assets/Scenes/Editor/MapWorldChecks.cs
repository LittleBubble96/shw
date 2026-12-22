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

            ConfigSystem.Instance.LoadEditor();
            CheckProduction();
            var session = new ForestSession(10,42,2,ConfigSystem.Instance.Tables.TbForestBuilding);
            CheckResidents(new ForestSession(10,42,2,ConfigSystem.Instance.Tables.TbForestBuilding));
            var tower = new Vector2Int(-1,0);
            Check(session.World.Terrain.Count == 331, "Default map size");
            Check(!session.ApplySite(origin) && !session.ApplySite(session.Explorer.Cell), "Occupied");
            Check(session.MoveTo(tower), "Start walk");
            session.Advance(.1f);
            Check(session.Explorer.Cell == Vector2Int.right && !session.ApplySite(tower), "Mid-edge");
            Check(session.StopAfterStep() == origin, "Stop target");
            session.Advance(10);
            Check(!session.Moving && session.Explorer.Cell == origin, "Finish current edge");
            Check(session.ApplySite(tower) && session.ActionAt(tower) == SiteAction.Remove, "Build");
            Check(session.ApplySite(tower) && session.ActionAt(tower) == SiteAction.Build, "Remove");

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

        static void CheckProduction()
        {
            var run=new ForestSession(10,42,2,ConfigSystem.Instance.Tables.TbForestBuilding);
            var v=run.Village;
            var plots=run.World.Terrain.Keys.Where(p=>run.ActionAt(p)==SiteAction.Build).ToArray();
            Check(plots.Length>=4,"Starting plots");
            Check(!run.ApplySite(Vector2Int.zero,SiteKind.Farm) &&
                !run.ApplySite(run.Explorer.Cell,SiteKind.Farm) &&
                !run.ApplySite(new Vector2Int(2,0),SiteKind.Farm),"Protected land");
            var types=new[]{SiteKind.Farm,SiteKind.LumberMill,SiteKind.Quarry};
            int wood=v.Wood,stone=v.Stone;
            for(int i=0;i<types.Length;i++)
            {
                var kind=types[i];
                var job=kind.Job();
                var row=run.Rule(kind);
                int before=v.Output(job);
                Check(run.ApplySite(plots[i],kind),"Build "+kind);
                Check(!run.ApplySite(plots[i],kind),"Duplicate "+kind);
                wood-=row.Wood;
                stone-=row.Stone;
                var site=run.World.Sites[plots[i]];
                Check(site.Kind==kind && site.Range==row.Sight && v.Wood==wood && v.Stone==stone,"Cost and sight");
                Check(v.Capacity(job)==row.VillageJobs+row.Jobs && v.Staff(plots[i])==0,"New site starts empty");
                Check(v.AssignBasic(job,-1) && v.AssignSite(plots[i],1),"Transfer from village");
                Check(v.Output(job)==before+row.YieldPerWorker-row.VillageYield,"Production bonus");
            }
            Check(run.ActionAt(plots[3],SiteKind.Farm)==SiteAction.Unaffordable &&
                !run.ApplySite(plots[3],SiteKind.Farm) && !run.World.Sites.ContainsKey(plots[3]),"Insufficient stock");
            Check(v.AssignSite(plots[0],1) && v.Idle==0 && !v.AssignSite(plots[1],1),"Extra job");
            int food=v.Food+v.Output(VillageJob.Farmer)-v.Population;
            wood+=v.Output(VillageJob.Woodcutter);
            stone+=v.Output(VillageJob.Quarrier);
            v.Tick(VillagePopulation.DaySeconds);
            Check(v.Food==food && v.Wood==wood && v.Stone==stone,"Daily yield");
            Check(run.ApplySite(plots[0]) && v.Idle==2 && !v.AssignSite(plots[0],1),"Release exact crew");
            Check(v.Wood==wood && v.Stone==stone,"No demolition refund");
            run.World.SetOwner(plots[1],2);
            Check(v.Idle==3 && v.Capacity(VillageJob.Woodcutter)==run.Rule(SiteKind.LumberMill).VillageJobs &&
                !run.ApplySite(plots[1]),"Foreign production");
            Check(run.ApplySite(plots[0],SiteKind.Quarry) && v.Staff(plots[0])==0 &&
                v.Staff(plots[2])==1 && v.AssignSite(plots[0],1) && v.AssignSite(plots[2],-1) &&
                v.Staff(plots[0])==1 && v.Staff(plots[2])==0,"Independent crews");
            Debug.Log("FOREST PRODUCTION PASS");
        }

        static void CheckResidents(ForestSession run)
        {
            var v=run.Village;
            var plot=Vector2Int.left;
            Check(v.Idle==1 && !run.ApplySite(plot,SiteKind.Home), "Initial workforce");
            Check(v.AssignBasic(VillageJob.Builder,1) && !v.AssignBasic(VillageJob.Farmer,1), "No spare worker");
            Check(run.ApplySite(plot,SiteKind.Home) && !run.ApplySite(plot,SiteKind.Home) &&
                v.Housing==8 && v.Wood==0 && v.Stone==0, "Pay once");
            v.Tick(6);
            Check(v.Progress==50 && v.AssignBasic(VillageJob.Builder,-1), "Half built");
            v.Tick(48);
            Check(v.Progress==50 && !v.AssignBasic(VillageJob.Builder,-1), "Paused construction");
            v.AssignBasic(VillageJob.Builder,1);
            v.Tick(6);
            Check(!v.Building && v.Housing==10 && v.Day==2, "Finish home");
            Check(v.Food==24 && v.Wood==4 && v.Stone==2, "Production and upkeep");
            for (int i=0;i<4;i++) Check(v.Recruit(), "Recruit");
            Check(!v.Recruit() && v.Population==10 && v.Idle==4 && v.Food==4, "Housing cap");
            Check(!run.ApplySite(plot) && v.Housing==10,"Protect occupied housing");
            v.AssignBasic(VillageJob.Farmer,-1);
            v.AssignBasic(VillageJob.Farmer,-1);
            Check(v.Shortage && v.Output(VillageJob.Woodcutter)==2, "Food shortage");
            v.Tick(120);
            Check(v.Day==4 && v.Food==0 && v.Wood==8 && v.Stone==4, "Multiple days");
            var fresh = new ForestSession(10,43,2,ConfigSystem.Instance.Tables.TbForestBuilding).Village;
            Check(fresh.Day==1 && fresh.Idle==1 && fresh.Population==6, "New map resets population");
        }
    }
}


