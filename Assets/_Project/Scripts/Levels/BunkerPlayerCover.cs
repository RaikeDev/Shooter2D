using _Project.Scripts.Objects;
using UnityEngine;

namespace _Project.Scripts.Levels
{
    public sealed class BunkerPlayerCover : MonoBehaviour
    {
        [System.Serializable]
        private struct SpriteCover
        {
            public BoxCollider2D footprint;
            public SpriteRenderer visual;
        }

        [SerializeField] private BoxCollider2D[] furniture = System.Array.Empty<BoxCollider2D>();
        [SerializeField] private BoxCollider2D[] solidCover = System.Array.Empty<BoxCollider2D>();
        [SerializeField] private SpriteCover[] spriteCover = System.Array.Empty<SpriteCover>();
        [SerializeField] private SpriteRenderer[] visuals = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private Door[] doorways = System.Array.Empty<Door>();

        private static readonly int UseCover = Shader.PropertyToID("_UseCover");
        private static readonly int UseDoorMask = Shader.PropertyToID("_UseDoorMask");
        private static readonly int DoorMask = Shader.PropertyToID("_DoorMask");
        private static readonly int DoorMaskU = Shader.PropertyToID("_DoorMaskU");
        private static readonly int DoorMaskV = Shader.PropertyToID("_DoorMaskV");
        private static readonly int DoorMaskRect = Shader.PropertyToID("_DoorMaskRect");
        private static readonly int SpriteUvBounds = Shader.PropertyToID("_SpriteUvBounds");
        private const float LateralMargin = .38f;
        private const float MaxProjectedReach = 2f;
        private MaterialPropertyBlock properties;
        private Camera view;
        private int coverMode;
        private bool usingDoorMask;

        private void OnEnable()
        {
            properties = new MaterialPropertyBlock();
            view = Camera.main;
            UpdateVisuals(0, null);
        }

        private void LateUpdate()
        {
            Vector2 feet = transform.position;
            int next = IsBehind(solidCover, feet, solid: true) ? 2 : IsBehind(furniture, feet) ? 1 : 0;
            SpriteRenderer mask = FindDoorCover(feet) ?? FindSpriteCover(feet);
            if (next != coverMode || mask != null || usingDoorMask)
                UpdateVisuals(next, mask);
        }

        private SpriteRenderer FindSpriteCover(Vector2 feet)
        {
            SpriteRenderer closest = null;
            float closestDistance = float.PositiveInfinity;
            foreach (SpriteCover cover in spriteCover)
            {
                if (cover.footprint == null || !cover.footprint.isActiveAndEnabled ||
                    cover.visual == null || !cover.visual.enabled || cover.visual.sprite == null)
                    continue;
                Bounds bounds = cover.footprint.bounds;
                Vector2 delta = feet - (Vector2)bounds.center;
                if (delta.y < 0 || delta.y > bounds.extents.y + MaxProjectedReach ||
                    Mathf.Abs(delta.x) > bounds.extents.x + LateralMargin || delta.sqrMagnitude >= closestDistance)
                    continue;
                closest = cover.visual;
                closestDistance = delta.sqrMagnitude;
            }
            return closest;
        }

        private SpriteRenderer FindDoorCover(Vector2 feet)
        {
            foreach (Door door in doorways)
            {
                if (door == null || !door.isActiveAndEnabled)
                    continue;

                SpriteRenderer visual = door.Visual;
                if (visual == null || !visual.enabled || visual.sprite == null)
                    continue;
                Vector2 local = door.transform.InverseTransformPoint(feet);
                bool sideView = Mathf.Abs(door.transform.right.x) > .5f;
                BoxCollider2D barrier = door.ClosedBarrier;
                float halfSpan = barrier.size.y * .5f;
                float fromCenter = local.y - barrier.offset.y;
                bool behind = sideView
                    ? local.x > -.62f && local.x < 1.55f && fromCenter > -halfSpan + .10f && fromCenter < halfSpan + .35f
                    : local.x > -.26f && local.x < 2.6f && Mathf.Abs(fromCenter) < halfSpan + .48f;
                if (behind)
                    return visual;
            }
            return null;
        }

        private static bool IsBehind(BoxCollider2D[] obstacles, Vector2 feet, bool solid = false)
        {
            float margin = solid ? 0f : LateralMargin;
            foreach (BoxCollider2D item in obstacles)
            {
                if (item == null || !item.isActiveAndEnabled)
                    continue;
                Bounds bounds = item.bounds;
                float rear = solid ? bounds.max.y : bounds.center.y;
                if (feet.y >= rear && feet.y < bounds.max.y + MaxProjectedReach &&
                    feet.x > bounds.min.x - margin && feet.x < bounds.max.x + margin)
                    return true;
            }
            return false;
        }

        private void OnDisable()
        {
            if (properties != null)
                UpdateVisuals(0, null);
        }

        private void UpdateVisuals(int mode, SpriteRenderer mask)
        {
            coverMode = mode;
            Vector4 u = default;
            Vector4 v = default;
            Vector4 rect = default;
            usingDoorMask = mask != null && TryProjectSprite(mask, out u, out v, out rect);

            foreach (SpriteRenderer visual in visuals)
            {
                if (visual == null)
                    continue;
                visual.GetPropertyBlock(properties);
                properties.SetFloat(UseCover, mode);
                properties.SetFloat(UseDoorMask, usingDoorMask ? 1f : 0f);
                if (usingDoorMask)
                {
                    properties.SetTexture(DoorMask, mask.sprite.texture);
                    properties.SetVector(DoorMaskU, u);
                    properties.SetVector(DoorMaskV, v);
                    properties.SetVector(DoorMaskRect, rect);
                }
                visual.SetPropertyBlock(properties);
            }
        }

        private bool TryProjectSprite(SpriteRenderer mask, out Vector4 u, out Vector4 v, out Vector4 rect)
        {
            u = v = rect = default;
            if (view == null || !view.orthographic)
                return false;

            Matrix4x4 worldToSprite = mask.transform.worldToLocalMatrix;
            Vector3 ray = worldToSprite.MultiplyVector(view.transform.forward);
            if (Mathf.Abs(ray.z) < .001f)
                return false;

            // Project along the camera ray onto the sprite plane, then convert to texture UV.
            Sprite sprite = mask.sprite;
            float width = sprite.texture.width;
            float height = sprite.texture.height;
            Vector4 plane = worldToSprite.GetRow(2);
            u = (worldToSprite.GetRow(0) - plane * (ray.x / ray.z)) * (sprite.pixelsPerUnit / width);
            v = (worldToSprite.GetRow(1) - plane * (ray.y / ray.z)) * (sprite.pixelsPerUnit / height);
            if (mask.flipX)
                u = -u;
            if (mask.flipY)
                v = -v;
            Rect pixels = sprite.rect;
            u.w += (pixels.x + sprite.pivot.x) / width;
            v.w += (pixels.y + sprite.pivot.y) / height;
            rect = new Vector4(pixels.xMin / width, pixels.yMin / height, pixels.xMax / width, pixels.yMax / height);
            Material material = mask.sharedMaterial;
            if (material != null && material.HasProperty(SpriteUvBounds))
            {
                Vector4 crop = material.GetVector(SpriteUvBounds);
                rect = new Vector4(Mathf.Max(rect.x, crop.x), Mathf.Max(rect.y, crop.y),
                    Mathf.Min(rect.z, crop.z), Mathf.Min(rect.w, crop.w));
            }
            return true;
        }
    }
}
