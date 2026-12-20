using UnityEngine;
namespace Tarot.Game
{
    [CreateAssetMenu(menuName = "Tarot/Motion")]
    public sealed class MotionProfile : ScriptableObject
    {
        [Min(.01f)]
        public float shuffle = .66f, deal = .49f, flip = .72f, hover = .18f, fade = .38f, pulse = .74f;
        public float delay = .085f, stagger = .027f, arc = .17f, lift = .135f, tilt = 14,
                     highlightScale = 1.1f;
        public AnimationCurve easing = AnimationCurve.EaseInOut(0, 0, 1, 1);
        public AnimationCurve flight = new AnimationCurve(
            new Keyframe(0, 0, 4, 4), new Keyframe(.5f, 1, 0, 0), new Keyframe(1, 0, -4, -4));
        [Header("Staging (seconds)")]
        public float blackout = .48f, brighten = .62f, pileInterval = .59f, gather = .32f;
        public float boardDuration = 1.65f, gestureLead = .63f, gestureEnter = .58f;
        [Header("Idle and lighting")]
        public float breathSpeed = 1.65f, breathHeight = .006f, sway = .62f, gestureSpeed = .96f;
        [Min(1)] public float blinkInterval = 4.7f;
        [Range(.05f,.3f)] public float blinkDuration = .14f;
        public float flameSpeed = 1, flameSway = .105f;
        public bool reduceMotion;
    }
}
