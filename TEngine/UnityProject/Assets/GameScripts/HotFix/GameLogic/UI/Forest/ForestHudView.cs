using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ForestMap
{
    [RequireComponent(typeof(GraphicRaycaster))]
    public sealed class ForestHudView : MonoBehaviour
    {
        public RectTransform m_toolsRoot, m_safeRoot, m_buildRoot, m_tipRoot, m_arrow, m_detailRoot;
        public GameObject m_menuRoot, m_layersRoot, m_settingsRoot, m_miniRoot, m_resourceRoot, m_timeRoot;
        public Button m_build, m_scout, m_center, m_settings, m_showLayers, m_home, m_collapse,
            m_full, m_grid, m_territory, m_resources, m_restart, m_exit, m_closeBuild, m_closeTip,
            m_choose, m_closeDetail, m_action, m_bell;
        public Text m_civName, m_status, m_title, m_body, m_actionLabel, m_tipTitle, m_tipBody, m_tipKeys, m_tipValues, m_chooseLabel, m_day;
        public Image m_progress, m_icon, m_tipIcon;
        public Sprite m_normal, m_selected, m_green;
        public Button[] m_cards, m_tabs;
        public ForestMiniMap m_miniMap;
#if UNITY_EDITOR
        [Tooltip("仅供编辑器检查资源栏、时间及卡片布局。")]
        public bool m_preview;
        [ContextMenu("切换预览数据")]
        void TogglePreview()
        {
            if (!m_level) return;
            m_preview=!m_preview;
            ApplyPreview();
        }
#else
        const bool m_preview=false;
#endif
        ForestLevel m_level;
        GraphicRaycaster m_raycaster;
        readonly List<RaycastResult> m_hits = new();
        PointerEventData m_pointer;
        int m_card = -1;
        bool m_catalog;
        const int Tower = 4;
        static readonly string[] Names = { "民居","农场","伐木场","采石场","瞭望塔","仓库" };
        static readonly int[] Categories = { 1,2,2,2,4,1 };
        static readonly string[] Descriptions = {
            "提供居民住所","为居民提供稳定的食物","采集森林中的木材","开采地块中的石料","扩大周围的视野","增加资源储存空间"
        };

        void Awake()
        {
            m_raycaster = GetComponent<GraphicRaycaster>();
            m_build.onClick.AddListener(()=>Catalog(!m_catalog));
            m_closeBuild.onClick.AddListener(()=>Catalog(false));
            m_closeTip.onClick.AddListener(CloseTip);
            m_choose.onClick.AddListener(Place);
            m_scout.onClick.AddListener(()=>{ Catalog(false); m_level.ScoutAction(); });
            m_center.onClick.AddListener(()=>{ Catalog(false); m_level.Locate(false); m_level.SelectCell(Vector2Int.zero); });
            m_settings.onClick.AddListener(()=>Toggle(m_settingsRoot));
            m_showLayers.onClick.AddListener(()=>Toggle(m_layersRoot));
            m_home.onClick.AddListener(()=>m_level.Locate(false));
            m_collapse.onClick.AddListener(()=>{
                Toggle(m_miniRoot);
                m_toolsRoot.anchoredPosition=new Vector2(154,m_miniRoot.activeSelf?270:55);
                ((RectTransform)m_layersRoot.transform).anchoredPosition=new Vector2(16,m_miniRoot.activeSelf?316:101);
                m_collapse.GetComponentInChildren<Text>().text = m_miniRoot.activeSelf ? "−" : "+";
            });
            m_full.onClick.AddListener(()=>m_level.Locate(true));
            m_grid.onClick.AddListener(()=>m_level.ToggleGrid());
            m_territory.onClick.AddListener(()=>m_level.ToggleTerritory());
            m_resources.onClick.AddListener(()=>m_level.ToggleResources());
            m_restart.onClick.AddListener(()=>{
                Catalog(false); m_settingsRoot.SetActive(false);
                m_level.seed++; m_level.NewGame();
            });
            m_exit.onClick.AddListener(()=>m_level.Exit());
            m_closeDetail.onClick.AddListener(()=>m_level.ClearSelection());
            m_action.onClick.AddListener(Act);
            m_bell.onClick.AddListener(()=>Toggle(m_status.gameObject));
            for (int i=0;i<m_cards.Length;i++)
            {
                int index=i;
                m_cards[i].onClick.AddListener(()=>Inspect(index));
            }
            for (int i=0;i<m_tabs.Length;i++)
            {
                int index=i;
                m_tabs[i].onClick.AddListener(()=>Filter(index));
            }
        }

        static void Toggle(GameObject obj) => obj.SetActive(!obj.activeSelf);

        public void Bind(ForestLevel level)
        {
            m_level = level;
            level.BlocksPointer = Blocks;
            m_miniMap.Bind(level);
            m_exit.gameObject.SetActive(level.HasReturn);
            m_layersRoot.SetActive(false);
            m_settingsRoot.SetActive(false);
            m_status.gameObject.SetActive(false);
            m_lastFlags=-1;
            ApplyPreview();
            Catalog(false);
            Layout();
        }

        void ApplyPreview()
        {
            m_civName.text=m_preview ? "森林文明 Lv.2" : "森林开拓者";
            m_progress.enabled=m_preview;
            m_civName.rectTransform.anchoredPosition=new Vector2(34,m_preview?10:0);
            m_day.text=m_preview ? "春季 · 第12天" : "地图 "+m_level.seed;
            m_resourceRoot.SetActive(m_preview);
            m_timeRoot.SetActive(m_preview);
            string[] costs={"20","15","25","30","20","40"};
            for(int i=0;i<m_cards.Length;i++)
            {
                var root=m_cards[i].transform.Find("m_costRoot");
                root.Find("m_wood").gameObject.SetActive(m_preview);
                var cost=root.Find("m_cost").GetComponent<Text>();
                cost.text=m_preview ? costs[i] : i==Tower ? "免费" : "未开放";
                cost.rectTransform.anchoredPosition=new Vector2(m_preview?14:0,0);
            }
        }

        public void Unbind()
        {
            if (m_level) m_level.BlocksPointer = null;
            m_level = null;
            m_miniMap.Unbind();
        }

        void OnDestroy() => Unbind();

        bool Blocks(Vector2 p)
        {
            if (m_pointer == null) m_pointer = new PointerEventData(EventSystem.current);
            m_pointer.position = p;
            m_hits.Clear();
            m_raycaster.Raycast(m_pointer,m_hits);
            bool hit = m_hits.Count > 0;
            if (!hit && m_catalog)
            {
                if (m_card>=0) CloseTip(); else Catalog(false);
                return true;
            }
            return hit;
        }

        void Layout()
        {
            var parent = (RectTransform)m_safeRoot.parent;
            var area = Screen.safeArea;
            var size = parent.rect.size;
            if (size.x<=0 || size.y<=0 || area.width<=0 || area.height<=0) return;
            var screen = new Vector2(Screen.width, Screen.height);
            var span = Vector2.Scale(size, area.size / screen);
            float scale = Mathf.Min(span.x/1600,span.y/900);
            m_safeRoot.sizeDelta = span / scale;
            m_safeRoot.anchoredPosition = Vector2.Scale(size, area.center / screen - Vector2.one*.5f);
            m_safeRoot.localScale = Vector3.one * scale;
            if (m_card>=0) AlignTip();
#if UNITY_WEBGL && !UNITY_EDITOR
            // Keep the top-right WeChat capsule clear on landscape phones.
            ((RectTransform)m_settings.transform).anchoredPosition = new Vector2(-53,-154);
            ((RectTransform)m_settingsRoot.transform).anchoredPosition = new Vector2(-22,-201);
#endif
        }

        void Catalog(bool open)
        {
            m_catalog = open;
            m_menuRoot.SetActive(!open);
            m_buildRoot.gameObject.SetActive(open);
            CloseTip();
            if (!open) return;
            m_level.ClearSelection();
            m_layersRoot.SetActive(false);
            m_settingsRoot.SetActive(false);
            Filter(0);
        }

        void Filter(int tab)
        {
            CloseTip();
            for (int i=0;i<m_tabs.Length;i++)
            {
                m_tabs[i].image.sprite = i==tab ? m_green : m_normal;
                m_tabs[i].GetComponentInChildren<Text>().color = i==tab ? Color.white : new Color(.29f,.16f,.08f);
            }
            int shown=0;
            for (int i=0;i<m_cards.Length;i++)
            {
                bool visible = tab==0 || Categories[i]==tab;
                var card = m_cards[i];
                card.gameObject.SetActive(visible);
                if (!visible) continue;
                var slot=(RectTransform)card.transform;
                slot.anchorMin=new Vector2(shown/6f,0);
                slot.anchorMax=new Vector2((shown+1)/6f,0);
                slot.offsetMin=new Vector2(9,12);
                slot.offsetMax=new Vector2(-9,208);
                shown++;
            }
        }

        void CloseTip()
        {
            if (m_card>=0) m_cards[m_card].image.sprite=m_normal;
            m_card=-1;
            m_tipRoot.gameObject.SetActive(false);
        }

        void Inspect(int index)
        {
            if (m_card==index && index==Tower) { Place(); return; }
            CloseTip();
            m_card=index;
            var card=m_cards[index];
            card.image.sprite=m_selected;
            m_tipRoot.gameObject.SetActive(true);
            AlignTip();
            m_tipTitle.text=Names[index];
            m_tipIcon.sprite=card.transform.Find("m_icon").GetComponent<Image>().sprite;
            m_tipBody.text=Descriptions[index];
            m_tipKeys.text=index switch
            {
                Tower => "视野范围\n建造地形\n建造消耗",
                1 => "基础产量\n工作岗位\n建造地形\n临河加成\n建造消耗",
                _ => ""
            };
            m_tipValues.text=index switch
            {
                Tower => $"{m_level.towerSight} 格\n己方空地\n免费",
                1 => "8食物/人/天\n2 个\n草地\n+20%\n15 木材",
                _ => ""
            };
            m_choose.interactable=index==Tower;
            m_chooseLabel.text=index==Tower ? "选择位置" : "尚未开放";
        }

        void AlignTip()
        {
            var slot=(RectTransform)m_cards[m_card].transform;
            float x=(slot.anchorMin.x+slot.anchorMax.x)*.5f*m_buildRoot.rect.width;
            float inset=m_tipRoot.rect.width*.5f;
            float center=Mathf.Clamp(x,inset,m_buildRoot.rect.width-inset);
            m_tipRoot.anchoredPosition=new Vector2(center,310);
            m_arrow.anchoredPosition=new Vector2(x-center,1);
        }

        void Place()
        {
            if (m_card!=Tower) return;
            Catalog(false);
            m_level.BeginPlacement();
        }

        void Act()
        {
            if (m_level.Placing || (!m_level.Session.Moving && !m_level.Commanding &&
                m_level.Session.GetTowerAction(m_level.Selection)!=TowerAction.None)) m_level.Tower();
            else m_level.ScoutAction();
        }

        Rect m_area;
        Vector2 m_size;
        string m_lastInfo;
        ForestSession m_lastSession;
        Vector2Int m_lastCell;
        int m_lastFlags=-1;
        void LateUpdate()
        {
            if (!m_level) return;
            var size=((RectTransform)m_safeRoot.parent).rect.size;
            if (m_area!=Screen.safeArea || size!=m_size)
            {
                Layout(); m_area=Screen.safeArea; m_size=size;
            }
            var run=m_level.Session;
            bool busy=run.Moving || m_level.Commanding;

            m_grid.image.color=m_level.showGrid ? Color.white : Color.gray;
            m_resources.image.color=m_level.ResourcesVisible ? Color.white : Color.gray;
            m_territory.image.color=m_level.TerritoryVisible ? Color.white : Color.gray;
            int flags=(m_catalog?1:0)|(run.Moving?2:0)|(m_level.Commanding?4:0)|(m_level.Placing?8:0)|(m_status.gameObject.activeSelf?16:0);
            var cell=m_level.Selection;
            if (m_lastFlags==flags && m_lastSession==run && m_lastCell==cell && m_lastInfo==m_level.Info) return;
            m_build.interactable=!run.Moving;
            m_lastSession=run; m_lastCell=cell; m_lastInfo=m_level.Info; m_lastFlags=flags;
            if (!m_preview) m_day.text="地图 "+m_level.seed;
            m_status.text=$"已探索 {run.World.Sight(MapWorld.Player).Explored} / {run.World.Terrain.Count}";
            bool placing=m_level.Placing;
            bool scout=busy || cell==run.Explorer.Cell;
            bool site=run.World.Memory(MapWorld.Player).Sites.TryGetValue(cell,out var building);
            var action=run.GetTowerAction(cell);
            m_menuRoot.SetActive(!m_catalog && !placing);
            m_detailRoot.gameObject.SetActive(!m_catalog && (placing || busy || m_lastInfo!=null));
            m_title.text=placing ? "建造瞭望塔" : scout ? "探索者" : site ? building.Kind==SiteKind.Village?"村庄":"瞭望塔" : "地块";
            m_icon.sprite=placing ? m_level.watchtower : scout ? m_level.baiLu : site ?
                (building.Kind==SiteKind.Village?m_level.house:m_level.watchtower) : null;
            m_icon.enabled=placing || scout || site;
            m_body.text=placing ? (action==TowerAction.Build ? "己方空地，可以建造" : "请选择己方可建造的空地") :
                m_level.Commanding ? "点击目的地，沿途探索" : m_lastInfo?.Replace("   ","\n");
            m_action.gameObject.SetActive(placing || busy || scout || action!=TowerAction.None);
            m_action.interactable=!placing || action==TowerAction.Build;
            m_actionLabel.text=placing?"确认建造":run.Moving?"停止移动":m_level.Commanding?"取消":
                action==TowerAction.Remove?"拆除瞭望塔":action==TowerAction.Build?"建瞭望塔":"移动";
        }
    }
}
