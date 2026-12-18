using UnityEngine;

namespace ForestMap
{
    public sealed partial class ForestLevel
    {
        public void SelectCell(Vector2Int cell)
        {
            selection=cell;
            var center=HexGrid.Center(cell);
            paper.SetVector("_Focus",new Vector4(center.x,center.y,Terrain.ContainsKey(cell)?1:0,0));
            info=null;
            if(!Terrain.ContainsKey(cell)) return;
            if(Sight.At(cell)==Visibility.Unseen) { info="尚未探索"; return; }
            var land=Terrain[cell];
            var stock=Game.Survey(cell,MapWorld.Player);
            string owner=memory.Owner(cell) switch { 0=>"无主", MapWorld.Player=>"我方", var id=>$"文明 {id}" };
            if(Sight.At(cell)==Visibility.Remembered) owner="上次所见 · "+owner;
            string resource=stock.Amount>0 ? $"   {ResourceNames[(int)stock.Kind]} {stock.Amount}" : "";
            info=$"{owner}   {LandNames[(int)land.Kind]}{(Rivers.IsRiparian(cell)?"·临河":"")}  {land.Elevation}m   {cell}{resource}";
            if(memory.Sites.TryGetValue(cell,out var site))
                info+=(site.Kind==SiteKind.Village ? "  村庄" : "  瞭望塔")+$"  视野 {site.Range}";
        }

        internal bool Placing { get; private set; }
        internal string Info => info;
        internal Vector2Int Selection => selection;
        internal bool Commanding => commanding;
        internal ForestSession Session => session;
        internal Camera View => view;
        internal bool TerritoryVisible => showTerritory;
        internal bool ResourcesVisible => resources;
        internal bool HasReturn => ReturnHome != null;
        internal void Exit() => ReturnHome?.Invoke();
        internal void ToggleGrid() => Grid(!showGrid);
        internal void ToggleTerritory()
        {
            showTerritory = !showTerritory;
            territory.SetFloat("_Territory", showTerritory ? 1 : 0);
        }
        internal void ToggleResources()
        {
            resources = !resources;
            overlay.SetFloat("_Resources", resources ? 1 : 0);
        }
        internal void Locate(bool all)
        {
            Home();
            if (all) view.orthographicSize = mapCamera.Fit;
        }
        internal void Focus(Vector2 point) => transform.position = new Vector3(point.x, point.y, -10);
        internal void ClearSelection()
        {
            commanding = Placing = false;
            if (!session.Moving) SelectCell(new Vector2Int(100,100));
        }
        internal void BeginPlacement()
        {
            ClearSelection();
            Placing = true;
        }
        internal void Tower()
        {
            if (!session.ToggleTower(selection)) return;
            Placing = false;
            SelectCell(selection);
        }
        internal void ScoutAction()
        {
            Placing = false;
            if (session.Moving) selection = session.StopAfterStep();
            else if (commanding) commanding = false;
            else
            {
                Focus(HexGrid.Center(Explorer.Cell));
                SelectCell(Explorer.Cell);
                commanding = true;
            }
        }
    }
}
