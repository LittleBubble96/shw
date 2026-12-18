using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    internal sealed class MapActors
    {
        readonly Transform parent;
        readonly Sprite house,tower,idle,shadow;
        readonly Sprite[] walk;
        readonly SpriteRenderer scout,foot;
        readonly Dictionary<Vector2Int,SpriteRenderer> buildings=new();
        readonly MapMemory memory;
        readonly Dictionary<Vector2Int,int> shown=new();

        public MapActors(MapWorld world,Transform parent,Sprite house,Sprite tower,Sprite idle,Sprite[] walk,Sprite shadow)
        {
            memory=world.Memory(MapWorld.Player);
            this.parent=parent;
            this.house=house;
            this.tower=tower;
            this.idle=idle;
            this.walk=walk;
            this.shadow=shadow;
            scout=New("BaiLu",-100);
            foot=New("Foot",-101);
            foot.sprite=shadow;
            foot.transform.localScale=new Vector3(.63f,.203f,1);

        }

        SpriteRenderer New(string name,int order)
        {
            var obj=new GameObject(name,typeof(SpriteRenderer));
            obj.transform.SetParent(parent,false);
            var sr=obj.GetComponent<SpriteRenderer>();
            sr.sortingOrder=order;
            return sr;
        }

        public void RefreshSite(Vector2Int cell)
        {
            bool present=memory.Sites.TryGetValue(cell,out var site);
            if(present && shown.TryGetValue(cell,out int id) && id==site.Id) return;
            if(buildings.TryGetValue(cell,out var previous))
            {
                buildings.Remove(cell);
                shown.Remove(cell);
                previous.gameObject.SetActive(false);
                Object.Destroy(previous.gameObject);
            }
            if(!present) return;
            shown[cell]=site.Id;
            var village=site.Kind==SiteKind.Village;
            var sr=New(site.Kind.ToString(),-500);
            sr.sprite=village ? house : tower;
            sr.transform.position=HexGrid.Center(cell)+Vector2.down*.54f;
            sr.transform.localScale=Vector3.one*((village?1.36f:1.48f)/sr.sprite.bounds.size.y);
            var shade=New("Foundation",-501);
            shade.sprite=shadow;
            shade.transform.position=sr.transform.position;
            shade.transform.localScale=new Vector3(village?1.95f:1.28f,.42f,1);
            shade.transform.SetParent(sr.transform,true);
            buildings[cell]=sr;
        }

        public void Pose(Vector2 center,Vector2 heading)
        {
            bool moving=heading.sqrMagnitude>.01f;
            int direction=heading.y>.2f ? 2 : heading.y<-.2f ? 1 : 0;
            var sprite=moving ? walk[direction*6+(int)(Time.time*14)%6] : idle;
            scout.sprite=sprite;
            scout.flipX=moving && heading.x<0;
            scout.transform.localScale=Vector3.one*(.714f/sprite.bounds.size.y);
            scout.transform.position=center+Vector2.down*.329f;
            foot.transform.position=scout.transform.position;
        }
    }
}

