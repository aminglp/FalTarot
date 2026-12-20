using UnityEngine;
using Tarot.Core;

namespace Tarot.Game
{
    public struct Pose
    {
        public Vector2 center; // normalized, from the top left
        public float size, pitch, yaw, roll, depth, flip;
        public Pose(float x, float y, float h, float z = 0, float pitch = 0, float yaw = 0, float angle = 0)
        {
            center = new Vector2(x, y);
            size = h;
            depth = z;
            this.pitch = pitch;
            this.yaw = yaw;
            roll = angle;
            flip = 0;
        }
        public static Pose Lerp(Pose a, Pose b,
                                float t) => new Pose { center = Vector2.Lerp(a.center, b.center, t),
                                                       size = Mathf.Lerp(a.size, b.size, t),
                                                       depth = Mathf.Lerp(a.depth, b.depth, t),
                                                       pitch = Mathf.Lerp(a.pitch, b.pitch, t),
                                                       yaw = Mathf.Lerp(a.yaw, b.yaw, t),
                                                       roll = Mathf.LerpAngle(a.roll, b.roll, t),
                                                       flip = Mathf.Lerp(a.flip, b.flip, t) };
    }

    public sealed class TableSpace
    {
        readonly Camera camera;
        readonly TableStyle s;
        public bool Portrait => Ratio < s.mobileRatio;
        public float Ratio => camera.aspect;
        public TableSpace(Camera camera, TableStyle style)
        {
            this.camera = camera;
            s = style;
            camera.fieldOfView = s.fieldOfView;
            camera.nearClipPlane = s.tableDepth * .15f;
            camera.farClipPlane = s.tableDepth * 3f;
        }
        public float WorldHeight(float depth) => 2 * depth * Mathf.Tan(s.fieldOfView * .5f * Mathf.Deg2Rad);
        public void Place(Transform tr, Vector2 center, float size, float layer, float widthFactor = 1)
        {
            var depth = s.tableDepth * (1 - layer);
            tr.position = camera.ViewportToWorldPoint(new Vector3(center.x, 1 - center.y, depth));
            tr.localScale = new Vector3(widthFactor, 1, 1) * size *WorldHeight(depth);
        }
        public Pose Fan(int i, int n, bool drawing)
        {
            float t = n <= 1 ? 0 : i * 2f / (n - 1) - 1;
            float size = Mathf.Min(Portrait ? s.fanSize.y : s.fanSize.x, Ratio * (Portrait ? .34f : .17f));
            float span =
                Mathf.Min(Portrait ? s.fanSpan.y : s.fanSpan.x, 1 / Ratio, size * .68f * (n - 1) / Ratio);
            return new Pose(.5f + t * span * .5f,
                            (drawing ? s.drawY : s.homeY) + t * t * span * Ratio * s.fanBend * .5f, size,
                            (1 - Mathf.Abs(t)) * .075f, s.fanPitch, t * s.fanYaw, t * s.fanTilt);
        }
        public Pose Pile(int index, int total, int layer)
        {
            float rel = index - (total - 1) * .5f;
            float size = Mathf.Min(.236f, Ratio * 1.14f / total);
            return new Pose(.5f + rel * Mathf.Min(.81f / total, .25f / Ratio), s.pileY - layer * size * .025f,
                            size, layer * .008f, 27, rel * 7, rel * 6);
        }
        public Pose[] Spread(SpreadData spread, bool mini)
        {
            var slots = spread.positions;
            Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
            foreach (var p in slots)
            {
                var v = new Vector2(p.x * s.aspect, p.y);
                var dim = p.turn == 0 ? new Vector2(s.aspect, 1) : new Vector2(1, s.aspect);
                min = Vector2.Min(min, v - dim * .5f);
                max = Vector2.Max(max, v + dim * .5f);
            }
            float size = Mathf.Min((Portrait ? .91f : .73f) * Ratio / (max.x - min.x),
                                   (mini ? s.miniHeight : s.spreadHeight) / (max.y - min.y),
                                   mini ? .148f : s.cardHeight);
            var result = new Pose[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var p = slots[i];
                Vector2 local = (new Vector2(p.x * s.aspect, p.y) - (min + max) * .5f) * size;
                result[i] = new Pose(.5f + local.x / Ratio, (mini ? s.miniY : s.spreadY) + local.y, size,
                                     i * .008f, mini ? 3 : 8, 0, p.turn);
            }
            return result;
        }
    }
}
