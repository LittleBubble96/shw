using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JieMao.MapEditing
{
    internal static class MapWallTrim
    {
        internal const string BackCorner = "WallBackCorner";
        internal const string FrontCorner = "WallFrontCorner";
        private const string Pillar = "WallPillar";
        private const float PillarHalfWidth = .15f;

        internal static Vector2 PivotFor(string path, Vector2 fallback)
        {
            if (path == MapWallSizing.SpriteFolder + BackCorner + ".png")
                return new Vector2(15f / 44f, 26f / 90f);
            if (path == MapWallSizing.SpriteFolder + FrontCorner + ".png")
                return new Vector2(15f / 44f, 2f / 96f);
            return fallback;
        }

        internal static int SortBias(Sprite sprite)
        {
            if (sprite == null)
                return 0;
            if (sprite.name == Pillar)
                return 6;
            return sprite.name == BackCorner || sprite.name == FrontCorner || sprite.name == "WallCorner" ? 4 : 0;
        }

        internal static bool AddRoomDetails(Transform room)
        {
            var left = WallPieces(room, "SideLeft").FirstOrDefault();
            var right = WallPieces(room, "SideRight").FirstOrDefault();
            var back = WallPieces(room, "Back").FirstOrDefault();
            var frontLeft = WallPieces(room, "FrontLeft").OrderByDescending(wall => HorizontalEdge(wall, true)).FirstOrDefault();
            var frontRight = WallPieces(room, "FrontRight").OrderBy(wall => HorizontalEdge(wall, false)).FirstOrDefault();
            if (left == null || right == null || back == null || frontLeft == null || frontRight == null)
                return false;

            var changed = MirrorRightWalls(room, "SideRight");
            changed |= AddCorners(room, left.localPosition.x, right.localPosition.x, back.localPosition.y,
                frontLeft.localPosition.y, frontRight.localPosition.y);
            changed |= Place(room, Pillar, "DoorPostLeft",
                HorizontalEdge(frontLeft, true) - PillarHalfWidth, frontLeft.localPosition.y);
            changed |= Place(room, Pillar, "DoorPostRight",
                HorizontalEdge(frontRight, false) + PillarHalfWidth, frontRight.localPosition.y);
            return changed;
        }

        internal static bool AddPerimeterDetails(Transform perimeter)
        {
            var west = WallPieces(perimeter, "West").FirstOrDefault();
            var east = WallPieces(perimeter, "East").FirstOrDefault();
            var north = WallPieces(perimeter, "North").FirstOrDefault();
            var south = WallPieces(perimeter, "South").FirstOrDefault();
            if (west == null || east == null || north == null || south == null)
                return false;

            var changed = MirrorRightWalls(perimeter, "East");
            changed |= AddCorners(perimeter, west.localPosition.x, east.localPosition.x,
                north.localPosition.y, south.localPosition.y, south.localPosition.y);
            return changed;
        }

        internal static IEnumerable<Transform> WallPieces(Transform parent, string prefix)
        {
            foreach (Transform child in parent)
            {
                if ((child.name == prefix || child.name.StartsWith(prefix + " ", StringComparison.Ordinal)) &&
                    MapWallSizing.TryGetWall(child.gameObject, out _, out _, out _))
                    yield return child;
            }
        }

        private static bool MirrorRightWalls(Transform parent, string prefix)
        {
            var changed = false;
            foreach (var wall in WallPieces(parent, prefix))
            {
                if (!MapWallSizing.TryGetWall(wall.gameObject, out var renderer, out _, out var horizontal) ||
                    horizontal || renderer.flipX)
                    continue;

                renderer.flipX = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                changed = true;
            }
            return changed;
        }

        internal static float HorizontalEdge(Transform wall, bool right)
        {
            var collider = wall.GetComponent<BoxCollider2D>();
            var x = collider.offset.x + (right ? .5f : -.5f) * collider.size.x;
            return wall.localPosition.x + x * wall.localScale.x;
        }

        private static bool AddCorners(Transform parent, float leftX, float rightX, float backY,
            float frontLeftY, float frontRightY)
        {
            var changed = Place(parent, BackCorner, "TrimBackLeft", leftX, backY);
            changed |= Place(parent, BackCorner + "Right", "TrimBackRight", rightX, backY);
            changed |= Place(parent, FrontCorner, "TrimFrontLeft", leftX, frontLeftY);
            changed |= Place(parent, FrontCorner + "Right", "TrimFrontRight", rightX, frontRightY);
            return changed;
        }

        private static bool Place(Transform parent, string prefab, string name, float x, float y)
        {
            if (parent.Find(name) != null)
                return false;

            var path = $"{MapEditContent.PrefabFolder}/Walls/{prefab}.prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                throw new IOException("缺少墙件 " + path);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.name = name;
            instance.transform.localPosition = new Vector3(x, y, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            MapEditContent.UpdateDrawOrder(instance, true);
            return true;
        }
    }
}
