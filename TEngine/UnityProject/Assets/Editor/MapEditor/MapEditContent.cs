using System;
using System.IO;
using GameLogic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JieMao.MapEditing
{
    internal static class MapEditContent
    {
        internal const string ScenePath = "Assets/Scenes/MapEditScene.unity";
        internal const string TutorialLevelPath = "Assets/AssetRaw/Scenes/Level01.unity";
        internal const string AssetFolder = "Assets/AssetRaw/Map/Tutorial";
        internal const string PrefabFolder = AssetFolder + "/Prefabs";
        internal const string CombinationFolder = PrefabFolder + "/Combinations";
        private const string Sprites = AssetFolder + "/Sprites/";
        private const float PixelsPerUnit = 100f;
        private const float WallLength = 1.28f;
        private const float WallDepth = 0.19f;

        private static readonly string[] Ground = { "GrassPatch", "PavingPatch", "RoadPatch", "ExtractionMarker" };
        private static readonly string[] Props =
        {
            "Tree", "Bush", "HayBale", "Barricade", "ChestClosed", "ChestOpen",
            "WoodCrate", "SupplyShelf", "MedicalCabinet", "ToolCabinet"
        };

        [InitializeOnLoadMethod]
        private static void ScheduleStarterScene()
        {
            EditorApplication.delayCall += CreateStarterSceneOnImport;
        }

        private static void CreateStarterSceneOnImport()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                return;

            try
            {
                EnsureStarterScene();
            }
            catch (Exception exception)
            {
                Debug.LogError($"地图编辑器初始化失败。{exception}");
            }
        }

        internal static void EnsureStarterScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                return;

            EnsureFolder(PrefabFolder + "/Ground");
            EnsureFolder(PrefabFolder + "/Walls");
            EnsureFolder(PrefabFolder + "/Props");
            EnsureFolder(CombinationFolder);

            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                CreatePalette();
                PopulateScene();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("无法保存 " + ScenePath);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }

        internal static bool IsMapScene(Scene scene)
        {
            return FindMapRoot(scene) != null;
        }

        internal static Transform GetPlacedRoot(Scene scene)
        {
            return FindMapRoot(scene)?.Find("Placed");
        }

        internal static Transform GetResourcePointsRoot(Scene scene, bool create)
        {
            var root = FindMapRoot(scene);
            if (root == null)
                return null;

            var points = root.Find("ResourcePoints");
            if (points != null || !create)
                return points;

            var group = new GameObject("ResourcePoints");
            SceneManager.MoveGameObjectToScene(group, scene);
            group.transform.SetParent(root, false);
            Undo.RegisterCreatedObjectUndo(group, "创建资源点容器");
            return group.transform;
        }

        private static Transform FindMapRoot(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<LevelRoot>() != null || (scene.path == ScenePath && root.name == "Map"))
                    return root.transform;
            }
            return null;
        }

        internal static void UpdateDrawOrder(GameObject root, bool recordOverrides)
        {
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.sortingOrder <= -10000)
                    continue;

                var yOrder = -Mathf.RoundToInt(renderer.transform.position.y * PixelsPerUnit);
                var order = Mathf.Clamp(yOrder + MapWallTrim.SortBias(renderer.sprite), -9000, 9000);
                if (renderer.sortingOrder == order)
                    continue;
                renderer.sortingOrder = order;
                if (recordOverrides)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        private static void CreatePalette()
        {
            foreach (var item in Ground)
            {
                CreateSpritePrefab("Ground", item, root =>
                {
                    if (item == "ExtractionMarker")
                        Collider(root, Vector2.zero, new Vector2(1.08f, 1.04f)).isTrigger = true;
                });
            }

            CreateSpritePrefab("Walls", "WallHorizontal", root =>
                Collider(root, new Vector2(0, WallDepth * .5f), new Vector2(WallLength, WallDepth)));
            CreateSpritePrefab("Walls", "WallVertical", root =>
                Collider(root, new Vector2(0, WallLength * .5f), new Vector2(WallDepth, WallLength)));
            CreateSpritePrefab("Walls", "WallCorner", root =>
            {
                Collider(root, new Vector2(0, .32f), new Vector2(.72f, WallDepth));
                Collider(root, new Vector2(-.26f, .16f), new Vector2(WallDepth, .32f));
            });
            CreateSpritePrefab("Walls", "WallPillar", root =>
                Collider(root, new Vector2(0, .10f), new Vector2(.24f, .19f)));
            EnsureWallTrimPrefabs();

            foreach (var item in Props)
            {
                CreateSpritePrefab("Props", item, root =>
                {
                    var size = root.GetComponent<SpriteRenderer>().sprite.bounds.size;
                    switch (item)
                    {
                        case "Bush":
                            return;
                        case "Tree":
                            Collider(root, new Vector2(0, .10f), new Vector2(.18f, .19f));
                            return;
                    }
                    Collider(root, new Vector2(0, .10f), new Vector2(size.x * .80f, .20f));
                });
            }

            CreatePrefab("Combinations/SmallHouse", root =>
                BuildRoom(root, 2.64f, 1.87f, 1.25f));
            CreatePrefab("Combinations/SupplyHall", root =>
            {
                BuildRoom(root, 6.65f, 3.00f, 1.72f);
                var innerRoom = CreateObject("InnerRoom", root, new Vector2(2.02f, 1.27f));
                BuildRoom(innerRoom, 2.11f, 1.13f, 1.24f);
                Place("Props/ChestClosed", innerRoom, new Vector2(.03f, .65f), "RewardChest");
            });
            CreatePrefab("Combinations/CornerAssembly", root =>
            {
                Place("Walls/WallCorner", root, Vector2.zero, "Corner");
                Place("Walls/WallHorizontal", root, new Vector2(1f, .32f), "StraightEast");
                Place("Walls/WallVertical", root, new Vector2(-.26f, -WallLength), "StraightSouth");
                UpdateDrawOrder(root.gameObject, true);
            });
        }

        private static void PopulateScene()
        {
            var map = new GameObject("Map").transform;
            var ground = CreateObject("Tutorial Ground", map, Vector2.zero);
            ground.gameObject.AddComponent<SpriteRenderer>().sprite = ImportSprite("Ground/TutorialGround", true);
            ground.GetComponent<SpriteRenderer>().sortingOrder = -30000;
            var placed = CreateObject("Placed", map, Vector2.zero);

            var hall = Place("Combinations/SupplyHall", placed, Pixel(865, 534));
            Place("Props/SupplyShelf", placed, Pixel(668, 290), "HallShelf");
            Place("Props/ToolCabinet", placed, Pixel(579, 459), "HallTools");

            Place("Combinations/SmallHouse", placed, Pixel(580, 868), "Workshop");
            Place("Props/SupplyShelf", placed, Pixel(560, 729), "WorkshopShelf");
            Place("Props/WoodCrate", placed, Pixel(500, 795), "WorkshopCrate");
            Place("Props/ToolCabinet", placed, Pixel(672, 763), "WorkshopTools");

            Place("Combinations/SmallHouse", placed, Pixel(1145, 869), "MedicalRoom");
            Place("Props/MedicalCabinet", placed, Pixel(1082, 738), "MedicalCabinet");
            Place("Props/WoodCrate", placed, Pixel(1234, 783), "MedicalCrate");

            Place("CharacterPoints/TrainingTargetPoint", placed, Pixel(272, 358));
            Place("Props/Barricade", placed, Pixel(210, 439), "TrainingBarrierLeft");
            Place("Props/Barricade", placed, Pixel(351, 439), "TrainingBarrierRight");
            Place("Ground/ExtractionMarker", placed, Pixel(1387, 176));

            Place("Props/Tree", placed, Pixel(350, 808), "WestTree");
            Place("Props/Tree", placed, Pixel(1356, 814), "EastTree");
            Place("Props/Tree", placed, Pixel(484, 323), "TrainingTree");
            Place("Props/Bush", placed, Pixel(759, 854), "WorkshopBush");
            Place("Props/Bush", placed, Pixel(965, 843), "MedicalBush");
            Place("Props/HayBale", placed, Pixel(499, 474), "YardHayBale");
            Place("Props/Bush", placed, Pixel(1226, 406), "HallBush");

            var perimeter = CreateObject("Perimeter", placed, Vector2.zero);
            WallRun(perimeter, Pixel(53, 130), 14.25f, "North");
            WallRun(perimeter, Pixel(53, 978), 14.25f, "South");
            SideWall(perimeter, Pixel(40, 963), 8.15f, "West");
            SideWall(perimeter, Pixel(1492, 963), 8.15f, "East");
            MapWallTrim.AddPerimeterDetails(perimeter);
            UpdateDrawOrder(hall.gameObject, true);
            UpdateDrawOrder(placed.gameObject, true);

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetRaw/Actor/BaiLu/BaiLu.prefab");
            if (playerPrefab != null)
            {
                var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, map);
                player.name = "BaiLu Preview";
                player.transform.localPosition = Pixel(150, 777);
                player.transform.localScale *= .5f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                foreach (var renderer in player.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sortingOrder = -Mathf.RoundToInt(player.transform.position.y * PixelsPerUnit);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }

            var previewCamera = new GameObject("Map Preview Camera").AddComponent<Camera>();
            previewCamera.transform.position = new Vector3(0, 0, -10);
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = 5.35f;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(.16f, .19f, .14f);
        }

        private static void BuildRoom(Transform root, float width, float depth, float door)
        {
            var half = width * .5f;
            var frontWall = (width - door) * .5f;
            WallRun(root, new Vector2(-half, depth), width, "Back");
            WallRun(root, new Vector2(-half, 0), frontWall, "FrontLeft");
            WallRun(root, new Vector2(door * .5f, 0), frontWall, "FrontRight");
            SideWall(root, new Vector2(-half + WallDepth * .5f, 0), depth, "SideLeft");
            SideWall(root, new Vector2(half - WallDepth * .5f, 0), depth, "SideRight");
            MapWallTrim.AddRoomDetails(root);
        }

        private static void WallRun(Transform parent, Vector2 start, float width, string name)
        {
            var wall = Place("Walls/WallHorizontal", parent, start + Vector2.right * (width * .5f), name);
            MapWallSizing.Resize(wall.gameObject, width, true);
        }

        private static void SideWall(Transform parent, Vector2 start, float length, string name)
        {
            var wall = Place("Walls/WallVertical", parent, start, name);
            MapWallSizing.Resize(wall.gameObject, length, true);
        }

        internal static void EnsureWallTrimPrefabs()
        {
            EnsureFolder(PrefabFolder + "/Walls");
            CreateSpritePrefab("Walls", "WallVerticalRight", root =>
            {
                root.GetComponent<SpriteRenderer>().flipX = true;
                Collider(root, new Vector2(0, WallLength * .5f), new Vector2(WallDepth, WallLength));
            }, MapWallSizing.VerticalName);
            CreateTrimCorner(MapWallTrim.BackCorner, true, false);
            CreateTrimCorner(MapWallTrim.BackCorner + "Right", true, true);
            CreateTrimCorner(MapWallTrim.FrontCorner, false, false);
            CreateTrimCorner(MapWallTrim.FrontCorner + "Right", false, true);
        }

        private static void CreateTrimCorner(string name, bool back, bool mirror)
        {
            var image = back ? MapWallTrim.BackCorner : MapWallTrim.FrontCorner;
            CreateSpritePrefab("Walls", name, root =>
            {
                root.GetComponent<SpriteRenderer>().flipX = mirror;
                var direction = mirror ? -1 : 1;
                Collider(root, new Vector2(direction * .07f, WallDepth * .5f), new Vector2(.44f, WallDepth));
                Collider(root, new Vector2(0, back ? -.08f : .18f),
                    new Vector2(WallDepth, back ? .36f : .40f));
            }, image);
        }

        private static void CreateSpritePrefab(string category, string name, Action<GameObject> configure, string spriteName = null)
        {
            var isGround = category == "Ground";
            var sprite = ImportSprite(category + "/" + (spriteName ?? name), isGround);
            CreatePrefab(category + "/" + name, root =>
            {
                var renderer = root.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.spriteSortPoint = SpriteSortPoint.Pivot;
                if (isGround)
                    renderer.sortingOrder = name == "ExtractionMarker" ? -18000 : -21000;
                configure(root.gameObject);
                MapWallSizing.Resize(root.gameObject, WallLength, false);
            });
        }

        private static Sprite ImportSprite(string name, bool centered)
        {
            var path = Sprites + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new IOException("缺少地图贴图 " + path);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            var border = MapWallSizing.SpriteBorder(path);
            var pivot = MapWallTrim.PivotFor(path, centered ? new Vector2(.5f, .5f) : new Vector2(.5f, 0));
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit) ||
                settings.spriteAlignment != (int)SpriteAlignment.Custom || settings.spritePivot != pivot ||
                settings.spriteMeshType != SpriteMeshType.FullRect || settings.spriteBorder != border ||
                importer.mipmapEnabled || !importer.alphaIsTransparency ||
                importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteBorder = border;
                settings.spritePixelsPerUnit = PixelsPerUnit;
                importer.SetTextureSettings(settings);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                   ?? throw new IOException("无法导入 Sprite " + path);
        }

        private static void CreatePrefab(string relativePath, Action<Transform> build)
        {
            var path = PrefabFolder + "/" + relativePath + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                return;

            var temp = new GameObject(Path.GetFileNameWithoutExtension(relativePath));
            try
            {
                build(temp.transform);
                if (PrefabUtility.SaveAsPrefabAsset(temp, path) == null)
                    throw new IOException("无法保存 Prefab " + path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        private static Transform Place(string relativePath, Transform parent, Vector2 localPosition, string name = null)
        {
            var path = PrefabFolder + "/" + relativePath + ".prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                throw new IOException("缺少地图 Prefab " + path);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.transform.localPosition = localPosition;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            if (name != null)
            {
                instance.name = name;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }

            return instance.transform;
        }

        private static BoxCollider2D Collider(GameObject root, Vector2 offset, Vector2 size)
        {
            var collider = root.AddComponent<BoxCollider2D>();
            collider.offset = offset;
            collider.size = size;
            return collider;
        }

        private static Transform CreateObject(string name, Transform parent, Vector2 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static Vector2 Pixel(float x, float y)
        {
            return new Vector2((x - 768f) / PixelsPerUnit, (512f - y) / PixelsPerUnit);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var split = path.LastIndexOf('/');
            var parent = path.Substring(0, split);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
    }
}
