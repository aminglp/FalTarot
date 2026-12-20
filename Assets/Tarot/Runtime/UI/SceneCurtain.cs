using UnityEngine;
using UnityEngine.UI;

namespace Tarot.Game
{
    // One screen-space veil covers the world and the HUD. Swap views only at full opacity.
    public sealed class SceneCurtain : IMotionSink
    {
        readonly Image veil;
        readonly MotionProfile timing;
        readonly IMotionPlayer animator;
        bool closing;
        public bool Covered { get; private set; }

        public SceneCurtain(Canvas canvas, MotionProfile timing, IMotionPlayer animator)
        {
            this.timing = timing;
            this.animator = animator;
            var rect = new GameObject("Scene fade", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            veil = rect.gameObject.AddComponent<Image>();
            veil.color = Color.clear;
            veil.raycastTarget = false;
        }
        public void Close()
        {
            closing = true;
            Block(true);
            animator.Play(this, Track.Blackout, timing.blackout);
        }
        public void Open()
        {
            Covered = closing = false;
            Block(true);
            animator.Play(this, Track.Blackout, timing.brighten);
        }
        public void Block(bool busy)
        {
            if (busy && veil.transform.GetSiblingIndex() != veil.transform.parent.childCount - 1)
                veil.transform.SetAsLastSibling();
            veil.raycastTarget = busy;
        }
        public void Sample(Track track, float progress, float arc)
        {
            veil.color = new Color(.014f, .006f, .032f, closing ? progress : 1 - progress);
            if (closing && progress >= 1) Covered = true;
        }
    }
}
