using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ForestMap
{
    public sealed class ForestMiniMap : MonoBehaviour, IPointerClickHandler, IDragHandler
    {
        public RawImage m_surface;
        public RectTransform m_viewport, m_unit;
        ForestLevel m_level;
        MapWorld m_world;
        Texture2D m_texture;
        bool m_dirty;
        const int Size = 160;
        readonly Color32[] m_colors = new Color32[Size * Size];
        static readonly Color32[] Palette = {
            new(170,191,99,255),new(93,143,64,255),new(187,155,101,255),
            new(133,117,95,255),new(88,181,193,255),new(56,158,181,255)
        };
        float Span => (m_world.Radius+1)*HexGrid.Width*2;
        Vector2 UV(Vector2 point) => point/Span+Vector2.one*.5f;
        public void Bind(ForestLevel level)
        {
            m_level=level;
            if (!m_texture)
                m_surface.texture=m_texture=new Texture2D(Size,Size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            Observe();
        }
        void Observe()
        {
            Detach();
            m_world=m_level.Game;
            m_world.Sight(MapWorld.Player).Changed+=Dirty;
            m_world.CellChanged+=DirtyCell;
            Dirty();
        }
        void Detach()
        {
            if (m_world==null) return;
            m_world.Sight(MapWorld.Player).Changed-=Dirty;
            m_world.CellChanged-=DirtyCell;
            m_world=null;
        }
        void Dirty()=>m_dirty=true;
        void DirtyCell(Vector2Int _) => Dirty();
        public void Unbind()
        {
            Detach();
            m_level=null;
            if (m_texture) Destroy(m_texture);
            m_texture=null;
        }

        void Draw()
        {
            var sight=m_world.Sight(MapWorld.Player);
            var memory=m_world.Memory(MapWorld.Player);
            float span=Span;
            for(int i=0;i<m_colors.Length;i++)
            {
                var p=new Vector2(i%Size+.5f,i/Size+.5f)*(span/Size)-Vector2.one*(span*.5f);
                var cell=HexGrid.Pick(p);
                var status=sight.At(cell);
                m_colors[i]=default;
                if(status==Visibility.Unseen || !m_world.Terrain.TryGetValue(cell,out var terrain)) continue;
                Color color=Palette[(int)terrain.Kind];
                int mask=m_world.BorderMask(cell,memory);
                var delta=p-HexGrid.Center(cell);
                for(int edge=0;edge<6;edge++)
                {
                    var n=HexGrid.Neighbor(cell,edge);
                    if(Vector2.Dot(delta,HexGrid.Center(n-cell))<1.5f-span/Size*1.4f)continue;
                    if(m_world.Rivers.Crosses(cell,n))color=Palette[5];
                    else if((mask&(1<<edge))!=0)color=new Color(.38f,.94f,.78f);
                }
                if(status==Visibility.Remembered)color=Color.Lerp(color,new Color(.64f,.49f,.31f),.52f);
                if(memory.Sites.ContainsKey(cell) && delta.sqrMagnitude<.33f) color=new Color(.75f,.31f,.07f);
                m_colors[i]=color;
            }
            m_texture.SetPixels32(m_colors);m_texture.Apply(false);
            m_dirty=false;
        }

        void LateUpdate()
        {
            if(!m_level) return;
            if(m_world!=m_level.Game)Observe();
            if(m_dirty)Draw();
            var camera=m_level.View;
            var center=UV(camera.transform.position);
            var half=new Vector2(camera.aspect,1)*(camera.orthographicSize/Span);
            m_viewport.anchorMin=Vector2.Max(Vector2.zero,center-half);
            m_viewport.anchorMax=Vector2.Min(Vector2.one,center+half);
            m_unit.anchorMin=m_unit.anchorMax=UV(m_level.Session.Position);
        }

        public void OnPointerClick(PointerEventData e)=>OnDrag(e);
        public void OnDrag(PointerEventData e)
        {
            if(!m_level)return;
            var rect=m_surface.rectTransform;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out var p))
                m_level.Focus((Vector2.Max(Vector2.one*-.5f,Vector2.Min(Vector2.one*.5f,p/rect.rect.size)))*Span);
        }
    }
}
