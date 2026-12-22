using System.Collections.Generic;
using GameLogic.Localization;
using static GameLogic.Localization.LanguageKey;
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
        public TMPro.TextMeshProUGUI m_civName, m_status, m_title, m_body, m_actionLabel, m_tipTitle, m_tipBody, m_tipValues, m_chooseLabel, m_day;
        public Image m_progress, m_icon, m_tipIcon;
        public GameObject m_crewRoot;
        public Button m_crewMinus,m_crewPlus;
        public TMPro.TextMeshProUGUI m_crewCount,m_crewIdle,m_siteOutput;
        public Sprite m_normal, m_selected, m_green;
        public Button[] m_cards, m_tabs;
        public ForestMiniMap m_miniMap;
        public TMPro.TMP_FontAsset m_residentFont;
        ResidentPanel m_residents;
        readonly TMPro.TextMeshProUGUI[] m_amounts = new TMPro.TextMeshProUGUI[5];
        readonly int[] m_lastAmounts = new int[5];
        int m_lastHousing;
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
        static readonly SiteKind?[] Cards = { SiteKind.Home, SiteKind.Farm, SiteKind.LumberMill, SiteKind.Quarry, SiteKind.Watchtower, null };
        string Local(string key) => GameLocalizationManager.GetTextAtIndex(key,m_level.LanguageIndex);
        string Format(string key, params object[] args) => string.Format(Local(key),args);
        string NameOf(SiteKind kind) => Local(m_level.Session.Rule(kind).NameKey);
        string Cost(SiteKind kind)
        {
            var row = m_level.Session.Rule(kind);
            return row.Wood==0 && row.Stone==0 ? Local(forest_site_free) : Format(forest_site_cost,row.Wood,row.Stone);
        }
        string ResourceName(SiteKind kind) => Local(kind switch
            {
                SiteKind.Farm => forest_food, SiteKind.LumberMill => forest_wood, _ => forest_stone
            });
        string Rate(SiteKind kind) => Format(forest_site_yield,m_level.Session.Rule(kind).YieldPerWorker,ResourceName(kind));
        static readonly int[] Categories = { 1,2,2,2,4,1 };

        void Awake()
        {
            m_raycaster = GetComponent<GraphicRaycaster>();
            string[] resources = { "FoodRoot","WoodRoot","StoneRoot","IronRoot","PeopleRoot" };
            for (int i=0; i<resources.Length; i++)
                m_amounts[i]=m_resourceRoot.transform.Find(resources[i]+"/m_amount").GetComponent<TMPro.TextMeshProUGUI>();
            m_build.onClick.AddListener(()=>Catalog(!m_catalog));
            m_closeBuild.onClick.AddListener(()=>Catalog(false));
            m_closeTip.onClick.AddListener(CloseTip);
            m_choose.onClick.AddListener(Place);
            m_scout.onClick.AddListener(()=>OpenResidents(false));
            m_center.onClick.AddListener(()=>{ m_level.Locate(false); OpenVillage(); });
            m_crewMinus.onClick.AddListener(()=>AdjustCrew(-1));
            m_crewPlus.onClick.AddListener(()=>AdjustCrew(1));
            m_settings.onClick.AddListener(()=>Toggle(m_settingsRoot));
            m_showLayers.onClick.AddListener(()=>Toggle(m_layersRoot));
            m_home.onClick.AddListener(()=>m_level.Locate(false));
            m_collapse.onClick.AddListener(()=>{
                Toggle(m_miniRoot);
                m_toolsRoot.anchoredPosition=new Vector2(154,m_miniRoot.activeSelf?270:55);
                ((RectTransform)m_layersRoot.transform).anchoredPosition=new Vector2(16,m_miniRoot.activeSelf?316:101);
                m_collapse.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = m_miniRoot.activeSelf ? "−" : "+";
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

        void AdjustCrew(int delta)
        {
            if (m_level.Session.Village.AssignSite(m_level.Selection,delta)) m_lastFlags=-1;
        }

        void OpenVillage() => OpenResidents(true);
        void OpenResidents(bool village)
        {
            m_level.ClearSelection();
            m_settingsRoot.SetActive(false);
            m_layersRoot.SetActive(false);
            m_residents ??= new ResidentPanel(this);
            m_residents.Open(m_level,village);
        }

        public void Bind(ForestLevel level)
        {
            m_level = level;
            level.BlocksPointer = Blocks;
            level.VillageSelected = OpenVillage;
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
            m_resourceRoot.SetActive(true);
            m_amounts[3].transform.parent.gameObject.SetActive(m_preview);
            var bar = (RectTransform)m_resourceRoot.transform;
            bar.sizeDelta = new Vector2(m_preview ? 640 : 520,bar.sizeDelta.y);
            for (int i=0; i<m_amounts.Length; i++)
            {
                var slot = (RectTransform)m_amounts[i].transform.parent;
                slot.anchoredPosition = new Vector2(124*(m_preview ? i-2 : Mathf.Min(i,3)-1.5f),0);
                m_lastAmounts[i]=-1;
            }
#if UNITY_EDITOR
            if (m_preview)
            {
                string[] sample = { "120","85","42","12","8/12" };
                for (int i=0; i<sample.Length; i++) m_amounts[i].text=sample[i];
            }
#endif
            m_timeRoot.SetActive(m_preview);
            string[] costs={"20","15","25","30","20","40"};
            for(int i=0;i<m_cards.Length;i++)
            {
                var root=m_cards[i].transform.Find("m_costRoot");
                root.Find("m_wood").gameObject.SetActive(m_preview);
                var cost=root.Find("m_cost").GetComponent<TMPro.TextMeshProUGUI>();
                cost.text=m_preview ? costs[i] : Cards[i] is SiteKind kind ? Cost(kind) : "未开放";
                if (Cards[i] is SiteKind type)
                    m_cards[i].transform.Find("m_name").GetComponent<TMPro.TMP_Text>().text=NameOf(type);
                cost.rectTransform.anchoredPosition=new Vector2(m_preview?14:0,0);
            }
        }

        public void Unbind()
        {
            if (ReferenceEquals(m_level,null)) return;
            m_residents?.Close();
            if (m_level) { m_level.BlocksPointer = null; m_level.VillageSelected=null; }
            m_level = null;
            if (m_miniMap) m_miniMap.Unbind();
        }

        void UpdateStock(VillagePopulation village)
        {
            void Amount(int i, int value)
            {
                if (m_lastAmounts[i]==value) return;
                m_lastAmounts[i]=value;
                m_amounts[i].text=value.ToString();
            }
            Amount(0,village.Food);
            Amount(1,village.Wood);
            Amount(2,village.Stone);
            if (m_lastAmounts[4]==village.Population && m_lastHousing==village.Housing) return;
            m_lastAmounts[4]=village.Population;
            m_lastHousing=village.Housing;
            m_amounts[4].text=$"{village.Population}/{village.Housing}";
        }

        void OnDestroy() => Unbind();

        bool Blocks(Vector2 p)
        {
            if (m_residents?.Visible == true) return true;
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
                m_tabs[i].GetComponentInChildren<TMPro.TextMeshProUGUI>().color = i==tab ? Color.white : new Color(.29f,.16f,.08f);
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
            if (m_card==index && Cards[index].HasValue) { Place(); return; }
            CloseTip();
            m_card=index;
            var card=m_cards[index];
            card.image.sprite=m_selected;
            m_tipRoot.gameObject.SetActive(true);
            AlignTip();
            m_tipTitle.text=card.transform.Find("m_name").GetComponent<TMPro.TMP_Text>().text;
            m_tipIcon.sprite=card.transform.Find("m_icon").GetComponent<Image>().sprite;
            m_choose.interactable=Cards[index].HasValue;
            if (Cards[index] is not SiteKind kind)
            {
                m_tipBody.text="增加资源储存空间";
                m_tipValues.text="";
                m_chooseLabel.text="尚未开放";
                return;
            }
            var row=m_level.Session.Rule(kind);
            m_tipBody.text=kind.IsProduction() ? Rate(kind) : kind==SiteKind.Home ?
                Format(forest_home_add,row.Housing) : Local(forest_site_land);
            m_tipValues.text=(kind.IsProduction() ?
                Format(forest_site_slots,row.Jobs)+"\n"+Local(forest_site_priority)+"\n" : kind==SiteKind.Home ?
                Format(forest_home_time,row.Work)+"\n"+Local(forest_home_builder)+"\n" : "")+
                Format(forest_site_sight,row.Sight)+"\n"+Local(forest_site_cost_title)+"\n"+Cost(kind);
            m_chooseLabel.text=Local(forest_site_place);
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
            if (m_card<0 || Cards[m_card] is not SiteKind kind) return;
            Catalog(false);
            m_level.BeginPlacement(kind);
        }

        void Act()
        {
            if (m_level.Placing || (!m_level.Session.Moving && !m_level.Commanding &&
                m_level.Session.ActionAt(m_level.Selection)!=SiteAction.None)) m_level.ApplySite();
            else m_level.ScoutAction();
        }

        Rect m_area;
        Vector2 m_size;
        string m_lastInfo;
        ForestSession m_lastSession;
        Vector2Int m_lastCell;
        int m_lastFlags=-1;
        int m_language=-1;
        SiteAction m_lastAction;
        int m_lastProgress, m_lastDay;
        void LateUpdate()
        {
            if (!m_level) return;
            var size=((RectTransform)m_safeRoot.parent).rect.size;
            if (m_area!=Screen.safeArea || size!=m_size)
            {
                Layout(); m_area=Screen.safeArea; m_size=size;
            }
            var run=m_level.Session;
            if (m_language!=m_level.LanguageIndex)
            {
                m_language=m_level.LanguageIndex;
                ApplyPreview();
                if (m_card>=0) { int index=m_card; CloseTip(); Inspect(index); }
                m_lastFlags=-1;
            }
            if (!m_preview) UpdateStock(run.Village);
            if (m_residents?.Visible == true)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || run!=m_lastSession) m_residents.Close();
                else m_residents.Refresh();
            }
            bool busy=run.Moving || m_level.Commanding;

            m_grid.image.color=m_level.showGrid ? Color.white : Color.gray;
            m_resources.image.color=m_level.ResourcesVisible ? Color.white : Color.gray;
            m_territory.image.color=m_level.TerritoryVisible ? Color.white : Color.gray;
            int flags=(m_catalog?1:0)|(run.Moving?2:0)|(m_level.Commanding?4:0)|(m_level.Placing?8:0)|(m_status.gameObject.activeSelf?16:0);
            var cell=m_level.Selection;
            var action=run.ActionAt(cell,m_level.Placement);
            var village=run.Village;
            int progress=village.UnderConstruction(cell) ? village.Progress : -1;
            if (m_lastFlags==flags && m_lastSession==run && m_lastCell==cell && m_lastInfo==m_level.Info &&
                m_lastAction==action && m_lastDay==village.Day && m_lastProgress==progress) return;
            m_lastDay=village.Day;
            m_lastProgress=progress;
            m_lastAction=action;
            m_build.interactable=!run.Moving;
            m_lastSession=run; m_lastCell=cell; m_lastInfo=m_level.Info; m_lastFlags=flags;
            if (!m_preview) m_day.text="地图 "+m_level.seed;
            m_status.text=$"已探索 {run.World.Sight(MapWorld.Player).Explored} / {run.World.Terrain.Count}";
            bool placing=m_level.Placing;
            bool scout=busy || cell==run.Explorer.Cell;
            bool site=run.World.Memory(MapWorld.Player).Sites.TryGetValue(cell,out var building);
            m_menuRoot.SetActive(!m_catalog && !placing);
            m_detailRoot.gameObject.SetActive(!m_catalog && (placing || busy || m_lastInfo!=null));
            var kind=m_level.Placement ?? (site ? building.Kind : SiteKind.Watchtower);
            m_title.text=placing ? Format(forest_site_build,NameOf(kind)) : scout ? Local(forest_explorer) : site ? NameOf(kind) : "地块";
            m_icon.sprite=placing ? m_level.SiteSprite(kind) : scout ? m_level.baiLu : site ? m_level.SiteSprite(kind) : null;
            m_icon.enabled=placing || scout || site;
            bool crew=!placing && !scout && site && kind.IsProduction() && action==SiteAction.Remove;
            m_crewRoot.SetActive(crew);
            m_body.gameObject.SetActive(!crew);
            if (placing)
                m_body.text=Cost(kind)+"\n"+Local(action switch
                {
                    SiteAction.Build => forest_site_ready,
                    SiteAction.Unaffordable => forest_site_short,
                    SiteAction.NeedBuilder => forest_home_builder,
                    SiteAction.Busy => forest_home_busy,
                    _ => forest_site_land
                });
            else if (crew)
            {
                int n=village.Staff(cell), max=run.Rule(kind).Jobs;
                m_crewCount.text=Format(forest_site_staff,n,max);
                m_crewMinus.interactable=n>0;
                m_crewPlus.interactable=n<max && village.Idle>0;
                m_crewIdle.text=village.Idle==0 && n<max ? Local(forest_idle_hint) : Format(forest_idle,village.Idle);
                m_siteOutput.text=Format(forest_site_total,village.SiteOutput(cell,kind.Job()),ResourceName(kind));
            }
            else if (!scout && site && kind==SiteKind.Home)
                m_body.text=progress<0 ? Format(forest_home_add,run.Rule(kind).Housing) :
                    Format(forest_progress,progress)+(village.Workers(VillageJob.Builder)==0 ? "\n"+Local(forest_home_builder) : "");
            else m_body.text=m_level.Commanding ? "点击目的地，沿途探索" : m_lastInfo?.Replace("   ","\n");
            m_action.gameObject.SetActive(placing || busy || scout || action!=SiteAction.None);
            m_action.interactable=placing ? action==SiteAction.Build : busy || (action!=SiteAction.Unaffordable && action!=SiteAction.HousingRequired);
            m_actionLabel.text=placing?Local(forest_site_confirm):run.Moving?Local(forest_stop):m_level.Commanding?"取消":
                action==SiteAction.Remove?Format(forest_site_remove,NameOf(kind)):
                action==SiteAction.HousingRequired?Local(forest_home_full):
                action==SiteAction.Build?Format(forest_site_build,NameOf(kind)):action==SiteAction.Unaffordable?Local(forest_site_short):"移动";
        }
    }
}
