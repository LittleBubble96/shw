using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameConfig.interaction;
using GameConfig.weapon;
using GameLogic;
using Luban;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace JieMao.MapEditing
{
    internal sealed class MapEditorWindow : EditorWindow
    {
        private const string MenuPath = "Tools/地图编辑器/打开地图编辑器";
        private const string ConfigFolder = "Assets/AssetRaw/Configs/bytes";
        private static readonly int PanHint = "JieMaoMapEditorPan".GetHashCode();
        private static readonly int PlacementHint = "JieMaoMapEditorPlacement".GetHashCode();

        private static readonly Dictionary<string, string> DisplayNames = new Dictionary<string, string>
        {
            {"GrassPatch", "草地"}, {"PavingPatch", "地砖"}, {"RoadPatch", "路面"},
            {"ExtractionMarker", "撤离标识"}, {"WallHorizontal", "横墙"},
            {"WallVertical", "竖墙（左侧）"}, {"WallVerticalRight", "竖墙（右侧）"},
            {"WallCorner", "小墙角"}, {"WallPillar", "门柱"},
            {"WallBackCorner", "左后转角"}, {"WallBackCornerRight", "右后转角"},
            {"WallFrontCorner", "左前转角"}, {"WallFrontCornerRight", "右前转角"},
            {"Tree", "树木"}, {"Bush", "灌木"}, {"HayBale", "草垛"},
            {"Barricade", "矮掩体"}, {"ChestClosed", "宝箱 · 关闭"}, {"ChestOpen", "宝箱 · 打开"},
            {"WoodCrate", "木箱"}, {"TrainingTargetPoint", "人形靶点位"}, {"MonsterSpawnPoint", "普通怪物点位"}, {"SupplyShelf", "货架"},
            {"MedicalCabinet", "医药柜"}, {"ToolCabinet", "工具柜"}, {"SmallHouse", "小屋"},
            {"SupplyHall", "大厅 · 带内间"}, {"CornerAssembly", "直墙＋转角"}
        };

        [SerializeField] private GameObject selectedPrefab;
        [SerializeField] private string selectedInteractableId;
        [SerializeField] private bool placing;
        [SerializeField] private bool snap = true;
        [SerializeField] private float gridSize = .16f;
        [SerializeField] private float wallLength = MapWallSizing.DefaultLength;
        [SerializeField] private string combinationName = "新组合";

        private SceneView panView;
        private Vector2 panMouse;
        private int panControl;
        private Label status;
        private ScrollView catalog;
        private VisualElement wallOptions;
        private Button resizeSelectedWall;
        private readonly Dictionary<GameObject, Button> buttons = new Dictionary<GameObject, Button>();
        private readonly Dictionary<string, (ConfInteractable Config, Button Button, Sprite Sprite)> resourceEntries = new();

        [MenuItem(MenuPath)]
        private static void Open()
        {
            try
            {
                MapEditContent.EnsureStarterScene();
                if (!MapEditContent.IsMapScene(SceneManager.GetActiveScene()))
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        return;
                    EditorSceneManager.OpenScene(MapEditContent.ScenePath, OpenSceneMode.Single);
                }

                var mapWindow = GetWindow<MapEditorWindow>("地图编辑器");
                mapWindow.minSize = new Vector2(280, 390);
                mapWindow.Show();
                FrameMap();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("地图编辑器", exception.Message, "确定");
            }
        }

        private void OnEnable()
        {
            SceneView.beforeSceneGui += ReceivePan;
            SceneView.duringSceneGui += ReceivePlacement;
            EditorApplication.projectChanged += RefreshPalette;
            Selection.selectionChanged += RefreshWallOptions;
            EditorSceneManager.sceneSaving += BeforeSceneSave;
        }

        private void OnDisable()
        {
            SceneView.beforeSceneGui -= ReceivePan;
            SceneView.duringSceneGui -= ReceivePlacement;
            EditorApplication.projectChanged -= RefreshPalette;
            Selection.selectionChanged -= RefreshWallOptions;
            EditorSceneManager.sceneSaving -= BeforeSceneSave;
            ReleasePan();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.style.flexGrow = 1;
            root.style.paddingLeft = 12;
            root.style.paddingRight = 12;
            root.style.paddingTop = 10;

            var title = new Label("地图编辑器");
            title.style.fontSize = 18;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            root.Add(title);

            var help = new Label("Scene 视图内右键拖动，左键摆放。按提示退出摆放后可多选组合。");
            help.style.whiteSpace = WhiteSpace.Normal;
            help.style.marginTop = 5;
            help.style.marginBottom = 6;
            root.Add(help);

            var sceneActions = Row();
            sceneActions.Add(new Button(() => OpenMapScene(MapEditContent.ScenePath)) { text = "打开 MapEditScene" });
            sceneActions.Add(new Button(() => OpenMapScene(MapEditContent.TutorialLevelPath)) { text = "打开 Level01" });
            sceneActions.Add(new Button(FrameMap) { text = "看全图" });
            sceneActions.Add(new Button(SaveMap) { text = "保存场景" });
            root.Add(sceneActions);

            var placementActions = Row();
            var snapToggle = new Toggle("网格吸附") { value = snap };
            snapToggle.RegisterValueChangedCallback(change => snap = change.newValue);
            placementActions.Add(snapToggle);
            var spacing = new FloatField { value = gridSize, tooltip = "网格步长，单位为 Unity 世界单位" };
            spacing.style.width = 62;
            spacing.RegisterValueChangedCallback(change =>
            {
                gridSize = Mathf.Clamp(change.newValue, .01f, 10f);
                spacing.SetValueWithoutNotify(gridSize);
            });
            placementActions.Add(spacing);
            placementActions.Add(new Button(StopPlacing) { text = "退出摆放" });
            root.Add(placementActions);

            wallOptions = Row();
            wallOptions.style.marginTop = 4;
            var length = new FloatField("墙长") { value = wallLength, isDelayed = true };
            length.style.minWidth = 108;
            length.labelElement.style.minWidth = 34;
            length.RegisterValueChangedCallback(change =>
            {
                wallLength = Mathf.Max(MapWallSizing.MinimumLength, change.newValue);
                length.SetValueWithoutNotify(wallLength);
            });
            wallOptions.Add(length);
            resizeSelectedWall = new Button(ResizeSelectedWall) { text = "应用到选中墙" };
            wallOptions.Add(resizeSelectedWall);
            root.Add(wallOptions);

            status = new Label();
            status.style.whiteSpace = WhiteSpace.Normal;
            status.style.marginTop = 4;
            status.style.marginBottom = 5;
            root.Add(status);

            catalog = new ScrollView();
            catalog.style.flexGrow = 1;
            root.Add(catalog);

            var combination = Row();
            var name = new TextField { value = combinationName, tooltip = "可复用组合 Prefab 的名称" };
            name.style.flexGrow = 1;
            name.RegisterValueChangedCallback(change => combinationName = change.newValue);
            combination.Add(name);
            combination.Add(new Button(SaveSelectionAsCombination) { text = "保存选中为组合" });
            combination.style.marginTop = 8;
            combination.style.marginBottom = 8;
            root.Add(combination);

            RefreshPalette();
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            return row;
        }

        private void RefreshPalette()
        {
            if (catalog == null)
                return;

            catalog.Clear();
            buttons.Clear();
            resourceEntries.Clear();
            AddCategory("地面", "Ground");
            AddCategory("墙体", "Walls");
            AddCategory("物件", "Props");
            AddCategory("角色点位", "CharacterPoints");
            AddResourcePoints();
            AddCategory("组合", "Combinations");
            RefreshSelectionStyle();
        }

        private void AddCategory(string label, string folder)
        {
            var folderPath = $"{MapEditContent.PrefabFolder}/{folder}";
            if (!AssetDatabase.IsValidFolder(folderPath))
                return;

            var row = AddPaletteSection(label);

            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal);
            foreach (var path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                var renderer = prefab.GetComponentInChildren<SpriteRenderer>(true);
                var button = CreatePaletteButton(() => Choose(prefab), LabelFor(prefab), path,
                    renderer != null ? renderer.sprite : null, renderer != null && renderer.flipX);
                row.Add(button);
                buttons.Add(prefab, button);
            }
        }

        private void AddResourcePoints()
        {
            var row = AddPaletteSection("资源点");
            var interactableData = AssetDatabase.LoadAssetAtPath<TextAsset>($"{ConfigFolder}/interaction_tbinteractable.bytes");
            var weaponData = AssetDatabase.LoadAssetAtPath<TextAsset>($"{ConfigFolder}/weapon_tbweapon.bytes");
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{MapEditContent.PrefabFolder}/ResourcePoints/WeaponPoint_Pistol.prefab");
            if (interactableData == null || weaponData == null || template == null)
            {
                row.Add(new Label("缺少资源点配置或摆放预制体。"));
                return;
            }

            var interactables = new TbInteractable(new ByteBuf(interactableData.bytes));
            var weapons = new TbWeapon(new ByteBuf(weaponData.bytes));
            var actorPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/AssetRaw/Actor" })
                .Select(AssetDatabase.GUIDToAssetPath).ToLookup(Path.GetFileNameWithoutExtension, StringComparer.Ordinal);
            foreach (var entry in interactables.DataList)
            {
                if (entry.Type != InteractableType.PickupWeapon)
                    continue;

                var id = entry.Id;
                var weapon = weapons.GetOrDefault(entry.WeaponId);
                var path = weapon == null ? null : actorPrefabs[weapon.PrefabAddress].FirstOrDefault();
                var prefab = path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var sprite = prefab != null && prefab.TryGetComponent<SpriteRenderer>(out var renderer)
                    ? renderer.sprite : null;
                var button = CreatePaletteButton(() => Choose(template, id), entry.DisplayName, id, sprite);
                resourceEntries.Add(id, (entry, button, sprite));
                row.Add(button);
            }

            if (!string.IsNullOrEmpty(selectedInteractableId) && !resourceEntries.ContainsKey(selectedInteractableId))
                StopPlacing();
        }

        private VisualElement AddPaletteSection(string label)
        {
            var heading = new Label(label);
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginTop = 8;
            heading.style.marginBottom = 3;
            catalog.Add(heading);
            var row = Row();
            catalog.Add(row);
            return row;
        }

        private static Button CreatePaletteButton(Action select, string label, string tooltip, Sprite sprite, bool flipX = false)
        {
            var button = new Button(select) { tooltip = tooltip };
            button.style.width = 110;
            button.style.height = 72;
            button.style.alignItems = Align.Center;
            button.style.justifyContent = Justify.Center;
            button.style.marginRight = 4;
            button.style.marginBottom = 4;
            if (sprite != null)
            {
                var icon = new Image { sprite = sprite, scaleMode = ScaleMode.ScaleToFit };
                icon.style.width = 80;
                icon.style.height = 42;
                if (flipX)
                    icon.transform.scale = new Vector3(-1, 1, 1);
                button.Add(icon);
            }
            button.Add(new Label(label));
            return button;
        }

        private void Choose(GameObject prefab, string interactableId = null)
        {
            selectedPrefab = prefab;
            selectedInteractableId = interactableId;
            placing = true;
            RefreshSelectionStyle();
            SceneView.RepaintAll();
        }

        private void StopPlacing()
        {
            placing = false;
            RefreshSelectionStyle();
            SceneView.RepaintAll();
        }

        private void RefreshSelectionStyle()
        {
            if (status == null)
                return;

            var color = EditorGUIUtility.isProSkin
                ? new Color(.21f, .35f, .46f)
                : new Color(.66f, .82f, .94f);
            foreach (var item in buttons)
                item.Value.style.backgroundColor = item.Key == selectedPrefab && placing
                    ? new StyleColor(color)
                    : new StyleColor(StyleKeyword.Null);
            foreach (var item in resourceEntries)
                item.Value.Button.style.backgroundColor = placing && item.Key == selectedInteractableId
                    ? new StyleColor(color)
                    : new StyleColor(StyleKeyword.Null);

            RefreshWallOptions();
            if (placing && selectedPrefab != null)
            {
                var label = !string.IsNullOrEmpty(selectedInteractableId) &&
                            resourceEntries.TryGetValue(selectedInteractableId, out var resource)
                    ? resource.Config.DisplayName : LabelFor(selectedPrefab);
                status.text = $"正在摆放 {label} · Esc 退出";
            }
            else
            {
                status.text = "选择元素摆放，或在 Hierarchy 多选已摆放的元素。";
            }
        }

        private void RefreshWallOptions()
        {
            if (wallOptions == null)
                return;

            var selected = Selection.activeGameObject;
            var sceneWall = selected != null && MapEditContent.IsMapScene(selected.scene) &&
                            MapWallSizing.TryGetWall(selected, out _, out _, out _);
            var paletteWall = placing && MapWallSizing.TryGetWall(selectedPrefab, out _, out _, out _);
            wallOptions.style.display = sceneWall || paletteWall ? DisplayStyle.Flex : DisplayStyle.None;
            resizeSelectedWall.SetEnabled(sceneWall);
        }

        private void ResizeSelectedWall()
        {
            var selected = Selection.activeGameObject;
            if (selected == null || !MapEditContent.IsMapScene(selected.scene) ||
                !MapWallSizing.TryGetWall(selected, out var renderer, out var collider, out _))
                return;

            Undo.RecordObjects(new UnityEngine.Object[] { renderer, collider }, "调整地图墙长度");
            MapWallSizing.Resize(selected, wallLength, true);
            EditorSceneManager.MarkSceneDirty(selected.scene);
            SceneView.RepaintAll();
        }

        private static string LabelFor(GameObject prefab)
        {
            if (prefab.TryGetComponent<MapResourcePoint>(out var point))
                return point.EditorLabel;
            return DisplayNames.TryGetValue(prefab.name, out var label) ? label : prefab.name;
        }

        private void OpenMapScene(string path)
        {
            if (SceneManager.GetActiveScene().path != path)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                StopPlacing();
            }
            FrameMap();
        }

        private static void FrameMap()
        {
            var view = SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
            view.in2DMode = true;
            view.orthographic = true;
            view.LookAtDirect(Vector3.zero, Quaternion.identity, 10f);
            view.Repaint();
        }

        private static void SaveMap()
        {
            var scene = SceneManager.GetActiveScene();
            if (MapEditContent.IsMapScene(scene))
                EditorSceneManager.SaveScene(scene);
        }

        private static void BeforeSceneSave(Scene scene, string path)
        {
            var placed = MapEditContent.GetPlacedRoot(scene);
            if (placed != null)
                MapEditContent.UpdateDrawOrder(placed.gameObject, true);
            var resources = MapEditContent.GetResourcePointsRoot(scene, false);
            if (resources != null)
                MapEditContent.UpdateDrawOrder(resources.gameObject, true);
        }

        private static bool CanEdit(SceneView view)
        {
            return view.in2DMode && !EditorApplication.isPlayingOrWillChangePlaymode &&
                   MapEditContent.IsMapScene(SceneManager.GetActiveScene());
        }

        private static bool MapPoint(Vector2 mouse, out Vector3 point)
        {
            var ray = HandleUtility.GUIPointToWorldRay(mouse);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (plane.Raycast(ray, out var t))
            {
                point = ray.GetPoint(t);
                point.z = 0;
                return true;
            }
            point = default;
            return false;
        }

        private void ReceivePan(SceneView view)
        {
            var input = Event.current;
            var canEdit = CanEdit(view);
            if (panView == view && (!canEdit || input.type == EventType.Ignore ||
                                    input.type == EventType.MouseLeaveWindow))
            {
                ReleasePan();
                return;
            }
            if (!canEdit)
                return;

            var control = GUIUtility.GetControlID(PanHint, FocusType.Passive);
            if (input.type == EventType.MouseDown && input.button == 1 && !input.alt &&
                GUIUtility.hotControl == 0)
            {
                GUIUtility.hotControl = control;
                panControl = control;
                panView = view;
                panMouse = input.mousePosition;
                input.Use();
            }
            else if (panView == view && input.type == EventType.MouseDrag && input.button == 1)
            {
                MoveView(view, input.mousePosition - panMouse);
                panMouse = input.mousePosition;
                view.Repaint();
                input.Use();
            }
            else if (panView == view && input.type == EventType.MouseUp && input.button == 1)
            {
                ReleasePan();
                input.Use();
            }
        }

        private static void MoveView(SceneView view, Vector2 mouseDelta)
        {
            var camera = view.camera;
            var unitsPerPoint = 2f * camera.orthographicSize * EditorGUIUtility.pixelsPerPoint /
                                Mathf.Max(1, camera.pixelHeight);
            view.pivot += new Vector3(-mouseDelta.x, mouseDelta.y, 0) * unitsPerPoint;
        }

        private void ReleasePan()
        {
            if (panControl != 0 && GUIUtility.hotControl == panControl)
                GUIUtility.hotControl = 0;
            panView = null;
            panControl = 0;
        }

        private void ReceivePlacement(SceneView view)
        {
            if (!CanEdit(view) || !placing || selectedPrefab == null || panView != null)
                return;

            var input = Event.current;
            var control = GUIUtility.GetControlID(PlacementHint, FocusType.Passive);
            if (input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape)
            {
                StopPlacing();
                input.Use();
                return;
            }
            if (input.alt || input.control || input.command || input.shift)
                return;

            if (input.type == EventType.Layout)
                HandleUtility.AddDefaultControl(control);
            if (input.type == EventType.MouseMove)
                view.Repaint();
            if (!MapPoint(input.mousePosition, out var point))
                return;

            if (snap)
            {
                point.x = Mathf.Round(point.x / gridSize) * gridSize;
                point.y = Mathf.Round(point.y / gridSize) * gridSize;
            }

            if (input.type == EventType.Repaint)
            {
                using (new Handles.DrawingScope(new Color(.25f, .82f, 1f, .95f)))
                {
                    var size = HandleUtility.GetHandleSize(point) * .075f;
                    Handles.DrawWireDisc(point, Vector3.forward, size);
                    Handles.DrawLine(point - Vector3.right * size, point + Vector3.right * size);
                    Handles.DrawLine(point - Vector3.up * size, point + Vector3.up * size);
                }
            }

            if (input.type != EventType.MouseDown || input.button != 0 ||
                GUIUtility.hotControl != 0 || HandleUtility.nearestControl != control)
                return;

            var scene = SceneManager.GetActiveScene();
            var parent = selectedPrefab.TryGetComponent<MapResourcePoint>(out _)
                ? MapEditContent.GetResourcePointsRoot(scene, true)
                : MapEditContent.GetPlacedRoot(scene);
            if (parent == null)
            {
                status.text = "找不到当前地图的摆放容器。";
                input.Use();
                return;
            }

            PlaceAt(parent, point);
            input.Use();
            view.Repaint();
        }

        private GameObject PlaceAt(Transform parent, Vector3 point)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(selectedPrefab, parent);
            instance.transform.position = point;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            if (!string.IsNullOrEmpty(selectedInteractableId) && instance.TryGetComponent<WeaponResourcePoint>(out var weaponPoint))
            {
                var properties = new SerializedObject(weaponPoint);
                properties.FindProperty("_interactableId").stringValue = selectedInteractableId;
                properties.ApplyModifiedPropertiesWithoutUndo();
                instance.name = selectedInteractableId;
                var preview = instance.GetComponentInChildren<SpriteRenderer>(true);
                if (preview != null && resourceEntries.TryGetValue(selectedInteractableId, out var resource))
                {
                    preview.sprite = resource.Sprite;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(preview);
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }
            MapWallSizing.Resize(instance, wallLength, true);
            MapEditContent.UpdateDrawOrder(instance, true);
            Undo.RegisterCreatedObjectUndo(instance, "摆放地图元素");
            if (instance.TryGetComponent<MapResourcePoint>(out _) || instance.TryGetComponent<CharacterSpawnPoint>(out _))
                Selection.activeGameObject = instance;
            EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);
            return instance;
        }

        private void SaveSelectionAsCombination()
        {
            var scene = SceneManager.GetActiveScene();
            var placed = MapEditContent.GetPlacedRoot(scene);
            if (placed == null)
            {
                status.text = "请先打开地图场景。";
                return;
            }

            var items = new List<Transform>();
            foreach (var selected in Selection.gameObjects)
            {
                if (selected == null || selected.scene != scene || selected.transform == placed ||
                    !selected.transform.IsChildOf(placed))
                    continue;

                var item = selected.transform;
                while (item.parent != placed)
                    item = item.parent;
                if (!items.Contains(item))
                    items.Add(item);
            }

            if (items.Count < 2)
            {
                status.text = "请在 Hierarchy 选择至少两个 Placed 下的元素。";
                return;
            }

            var invalid = Path.GetInvalidFileNameChars();
            var name = string.Concat(combinationName.Where(character => Array.IndexOf(invalid, character) < 0)).Trim().Trim('.');
            if (string.IsNullOrWhiteSpace(name))
                name = "新组合";

            var path = AssetDatabase.GenerateUniqueAssetPath($"{MapEditContent.CombinationFolder}/{name}.prefab");
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("创建地图组合");
            var group = new GameObject(name);
            group.transform.SetParent(placed, false);
            group.transform.position = items[0].position;
            Undo.RegisterCreatedObjectUndo(group, "创建地图组合");
            try
            {
                foreach (var item in items)
                {
                    Undo.SetTransformParent(item, group.transform, "放入地图组合");
                    PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                }

                var asset = PrefabUtility.SaveAsPrefabAssetAndConnect(group, path, InteractionMode.UserAction, out var saved);
                if (!saved || asset == null)
                    throw new IOException("无法保存 " + path);
                Undo.CollapseUndoOperations(undoGroup);
                EditorSceneManager.MarkSceneDirty(scene);
                placing = false;
                selectedPrefab = asset;
                Selection.activeGameObject = group;
                RefreshPalette();
                status.text = $"已保存 {LabelFor(asset)}，可在组合中再次摆放。";
            }
            catch (Exception exception)
            {
                Undo.RevertAllDownToGroup(undoGroup);
                Debug.LogException(exception);
                status.text = "保存组合失败。请查看 Unity Console。";
            }
        }
    }
}
