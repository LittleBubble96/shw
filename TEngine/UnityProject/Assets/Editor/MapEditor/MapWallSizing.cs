using UnityEditor;
using UnityEngine;

namespace JieMao.MapEditing
{
    internal static class MapWallSizing
    {
        internal const string SpriteFolder = MapEditContent.AssetFolder + "/Sprites/Walls/";
        internal const string HorizontalName = "WallHorizontal";
        internal const string VerticalName = "WallVertical";
        internal const float DefaultLength = 1.28f;
        internal const float MinimumLength = .10f;

        internal static Vector4 SpriteBorder(string path)
        {
            if (path == SpriteFolder + HorizontalName + ".png")
                return new Vector4(4, 12, 4, 17);
            if (path == SpriteFolder + VerticalName + ".png")
                return new Vector4(4, 4, 12, 4);
            return Vector4.zero;
        }

        internal static bool TryGetWall(GameObject target, out SpriteRenderer renderer,
            out BoxCollider2D collider, out bool horizontal)
        {
            renderer = target != null ? target.GetComponent<SpriteRenderer>() : null;
            collider = target != null ? target.GetComponent<BoxCollider2D>() : null;
            horizontal = false;
            if (renderer == null || renderer.sprite == null || collider == null)
                return false;

            var path = AssetDatabase.GetAssetPath(renderer.sprite);
            horizontal = path == SpriteFolder + HorizontalName + ".png";
            return horizontal || path == SpriteFolder + VerticalName + ".png";
        }

        internal static bool Resize(GameObject target, float length, bool recordOverrides)
        {
            if (!TryGetWall(target, out var renderer, out var collider, out var horizontal))
                return false;

            length = Mathf.Max(MinimumLength, length);
            Vector2 spriteSize = renderer.drawMode == SpriteDrawMode.Sliced
                ? renderer.size
                : renderer.sprite.rect.size / renderer.sprite.pixelsPerUnit;
            var colliderSize = collider.size;
            var offset = collider.offset;
            if (horizontal)
            {
                spriteSize.x = length;
                colliderSize.x = length;
                offset.x = 0;
            }
            else
            {
                spriteSize.y = length;
                colliderSize.y = length;
                offset.y = length * .5f;
            }

            if (renderer.drawMode != SpriteDrawMode.Sliced)
            {
                var originalScale = target.transform.localScale;
                renderer.drawMode = SpriteDrawMode.Sliced;
                target.transform.localScale = originalScale;
            }
            renderer.size = spriteSize;
            collider.size = colliderSize;
            collider.offset = offset;
            if (recordOverrides)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }
            return true;
        }
    }
}
