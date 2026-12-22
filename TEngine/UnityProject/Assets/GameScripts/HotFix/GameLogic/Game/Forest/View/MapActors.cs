using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    internal sealed class MapActors
    {
        readonly Transform parent;
        readonly Sprite idle,shadow;
        readonly System.Func<SiteKind,Sprite> siteSprite;
        readonly Sprite[] walk;
        readonly SpriteRenderer scout,foot;
        readonly Dictionary<Vector2Int,SpriteRenderer> buildings=new();
        readonly MapMemory memory;
        readonly Dictionary<Vector2Int,int> shown=new();

        public MapActors(MapWorld world,Transform parent,System.Func<SiteKind,Sprite> siteSprite,Sprite idle,Sprite[] walk,Sprite shadow)
        {
            memory=world.Memory(MapWorld.Player);
            this.parent=parent;
            this.siteSprite=siteSprite;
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
            var sr=New(site.Kind.ToString(),-500);
            sr.sprite=siteSprite(site.Kind);
            sr.transform.position=HexGrid.Center(cell)+Vector2.down*.54f;
            float height=site.Kind switch
            {
                SiteKind.Village => 1.36f, SiteKind.Watchtower => 1.48f,
                SiteKind.Home => .97f, _ => 1.13f
            };
            sr.transform.localScale=Vector3.one*(height/sr.sprite.bounds.size.y);
            // Place shadows in map units before parenting so sprite import scale cannot shrink them.
            void AddShadow(float x,float y,float width,float depth,float angle,float opacity)
            {
                var shade=New("Foundation",-501);
                shade.sprite=shadow;
                shade.color=new Color(1,1,1,opacity);
                shade.transform.position=sr.transform.position+new Vector3(x,y,0);
                shade.transform.rotation=Quaternion.Euler(0,0,angle);
                shade.transform.localScale=new Vector3(width,depth,1);
                shade.transform.SetParent(sr.transform,true);
            }

            if(site.Kind==SiteKind.Farm)
            {
                // Follow the front doors and the receding right wall separately.
                AddShadow(-.17f,.012f,1.04f,.155f,-4f,1f);
                AddShadow(.30f,.047f,.72f,.15f,17f,1f);
                AddShadow(.14f,.005f,1.78f,.40f,3f,.50f);
            }
            else if(site.Kind==SiteKind.Watchtower)
            {
                AddShadow(-.23f,.01f,.32f,.12f,0,1);
                AddShadow(.05f,-.025f,.45f,.12f,0,1);
                AddShadow(.27f,.045f,.3f,.12f,0,1);
                AddShadow(.08f,0,1.2f,.32f,0,.5f);
            }
            else
            {
                float width=site.Kind switch
                {
                    SiteKind.Village => 1.25f, SiteKind.Home => .96f,
                    SiteKind.LumberMill => 1.19f, _ => 1.11f
                };
                AddShadow(0,.01f,width*1.45f,.17f,site.Kind==SiteKind.Village ? -3f : 0,1);
                AddShadow(.09f,0,width*1.68f,.4f,0,.5f);
            }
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

