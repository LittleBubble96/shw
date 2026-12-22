using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class ForestLevel : MonoBehaviour
    {
        [Range(1, 40)] public int radius = 10;
        public Material grass;
        public Shader overlayShader;
        public Shader paperShader;
        public Texture2D paperTexture;
        Material paper;
        MapMemory memory;
        public Shader riverShader;
        public RiverNetwork Rivers => Game.Rivers;
        ForestSession session;
        public MapWorld Game => session?.World;
        public Scout Explorer => session.Explorer;
        Vision Sight => Game.Sight(MapWorld.Player);
        public Sprite farm, lumberMill, quarry, homeSprite;
        internal Sprite SiteSprite(SiteKind kind) => kind switch
        {
            SiteKind.Village => house, SiteKind.Watchtower => watchtower,
            SiteKind.Farm => farm, SiteKind.LumberMill => lumberMill, SiteKind.Quarry => quarry,
            SiteKind.Home => homeSprite,
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
        };
        [Range(1,12)] public int scoutSight=2;
        [Range(1,10)] public float speed=4.2f;
        static Color BorderColor(int id)
        {
            if(id==MapWorld.Player) return new Color(.54f,.87f,.73f);
            return Color.HSVToRGB(Mathf.Repeat(.61f+(id-2)*.618034f,1),.82f,1);
        }
        readonly List<Color32> borderColors=new();
        public Sprite house, watchtower, baiLu;
        public Sprite[] walkFrames;

        FogView fog;
        MapActors actors;
        Material territory;
        bool commanding, showTerritory=true;
        static readonly string[] ResourceNames={"","木材","食物","石材","铁矿","鱼群"};
        static readonly string[] LandNames={"草地","森林","丘陵","高山","湖泊","海洋"};
        Material water, coast;
        Texture2D mask;
        Mesh riverMesh;
        public bool showGrid;
        Camera view;
        ForestCamera mapCamera;
        ForestMapInput input;
        Mesh mesh;
        Material ground, overlay;
        GameObject surface;
        string info;
        Vector2Int selection;
        bool resources;
        readonly List<Vector2Int> meshCells = new();
        readonly List<Vector3> visibility = new();
        readonly Dictionary<Vector2Int,GameObject> props = new();
        float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 440f, Screen.height / 360f), .75f, 3f);
        public int seed = 42;
        public Sprite peak, tree, sapling, rock, flowers, tuft;
        public IReadOnlyDictionary<Vector2Int,TerrainCell> Terrain => Game.Terrain;
        GameObject scenery;
        Sprite shadow;
        Texture2D falloff;

        public bool Ready { get; private set; }
        internal System.Action ReturnHome, RestoreCamera;
        internal System.Func<Vector2,bool> BlocksPointer;
        internal System.Action VillageSelected;
        internal int LanguageIndex
        {
            get
            {
#if UNITY_EDITOR
                if (Standalone) return previewLanguage;
#endif
                return GameLogic.Localization.GameLocalizationManager.Instance.CurrentLanguageIndex;
            }
        }

#if UNITY_EDITOR
        [Range(0,1)] public int previewLanguage;
        internal bool Standalone { get; private set; }
        // Direct scene play shares the shipped window without starting the launcher.
        void Start()
        {
            if (!Standalone) return;
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetRaw/UI/Forest/UIForestMain.prefab");
            var hud = Instantiate(prefab);
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            if (!UnityEngine.EventSystems.EventSystem.current)
                new GameObject("EventSystem",typeof(UnityEngine.EventSystems.EventSystem),typeof(UnityEngine.EventSystems.StandaloneInputModule));
            hud.GetComponent<ForestHudView>().Bind(this);
        }
#endif

        void Awake()
        {
#if UNITY_EDITOR
            Standalone = gameObject.scene.name=="MeadowMap" && UnityEngine.SceneManagement.SceneManager.sceneCount==1;
            if (Standalone) ConfigSystem.Instance.LoadEditor();
#endif
            // The main scene keeps its listener while the map loads and unloads.
            var listener = GetComponent<AudioListener>();
            foreach (var other in FindObjectsOfType<AudioListener>())
                if (other != listener && other.enabled) listener.enabled = false;
            view = GetComponent<Camera>();
            mapCamera = new ForestCamera(view, radius);
            input = new ForestMapInput(mapCamera, Choose);
            ground = new Material(grass) { mainTextureScale = Vector2.one };
            overlay = new Material(overlayShader) { renderQueue = 3100 };
            paper=new Material(paperShader);
            paper.SetTexture("_Paper",paperTexture);
            territory=new Material(overlayShader) { renderQueue=2450 };
            territory.SetFloat("_Ground",1);
            territory.SetFloat("_Territory",1f);
            view.backgroundColor=new Color(.009f,.014f,.023f,1);
            surface = new GameObject("Meadow", typeof(MeshFilter), typeof(MeshRenderer));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(surface, gameObject.scene);
            mesh = Build();
            surface.GetComponent<MeshFilter>().sharedMesh = mesh;

            water = new Material(riverShader) { mainTexture = grass.mainTexture };
            coast = new Material(water) { renderQueue = 2005 };
            coast.SetFloat("_Surface",1);
            surface.GetComponent<MeshRenderer>().sharedMaterials = new[] { ground, coast, territory, overlay };
            CreateShadow();
            Grid(showGrid);
            NewGame();
            Ready = true;
        }

        void UnbindSession()
        {
            if (session == null) return;
            Sight.Changed -= RefreshVision;
            Game.CellChanged -= RefreshSite;
            session = null;
        }

        public void NewGame()
        {
            UnbindSession();
            commanding=false;
            session = new ForestSession(radius, seed, scoutSight, ConfigSystem.Instance.Tables.TbForestBuilding);
            memory = Game.Memory(MapWorld.Player);
            Populate();
            Sight.Changed+=RefreshVision;
            Game.CellChanged+=RefreshSite;
            Home();
        }

        void Home()
        {
            Placement = null;
            mapCamera.Home();
            commanding=false;
            if(!session.Moving) SelectCell(new Vector2Int(100,100));
        }

        public bool Command(Vector2Int target)
        {
            if(session.Moving) return false;
            commanding=false;
            SelectCell(target);
            if(!session.MoveTo(target))
            {
                info="无法到达，请选择陆地";
                return false;
            }
            info="白露正在探索";
            return true;
        }

        void Choose(Vector2Int cell)
        {
            if(session.Moving) return;
            if (Placing) { SelectCell(cell); return; }
            if(commanding && Game.Terrain.ContainsKey(cell) && cell!=Explorer.Cell)
            {
                Command(cell);
                return;
            }
            if (cell!=Explorer.Cell && VillageSelected!=null && Game.Sites.TryGetValue(cell,out var site) &&
                site.Faction==MapWorld.Player && site.Kind==SiteKind.Village)
            {
                VillageSelected();
                return;
            }
            commanding=cell==Explorer.Cell && !commanding;
            SelectCell(cell);
        }

        void Update()
        {
            session.Village.Tick(Time.deltaTime);
            Walk(Time.deltaTime);
            fog.Tick();
            if (Input.GetKeyDown(KeyCode.G)) Grid(!showGrid);
            if (Input.GetKeyDown(KeyCode.Home)) Home();
            if (Input.GetKeyDown(KeyCode.Escape)) ClearSelection();
            input.ReadPointer(Scale, BlocksPointer);
        }

        void Walk(float dt)
        {
            if (!session.Moving) return;
            bool reachable = session.Advance(speed * dt);
            actors.Pose(session.Position, session.Heading);
            if (!reachable) info = "发现障碍，无法到达";
            else if (!session.Moving) SelectCell(Explorer.Cell);
        }

        void OnDestroy()
        {
            UnbindSession();
            RestoreCamera?.Invoke();
            fog?.Dispose();
            Destroy(territory);
            Destroy(mask);
            Destroy(coast);
            Destroy(water);
            Destroy(riverMesh);
            Destroy(shadow);
            Destroy(falloff);
            Destroy(surface);
            Destroy(mesh);
            Destroy(ground);
            Destroy(paper);
            Destroy(overlay);
        }
    }
}
