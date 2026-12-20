using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tarot.Game
{
    // One writer per (target, channel). Tracks hold no delegates or closures over a view.
    public enum Track
    {
        Pose,
        Hover,
        Curtain,
        Pulse,
        Panel,
        Blackout,
        Gesture
    }
    public interface IMotionSink
    {
        void Sample(Track track, float progress, float arc);
    }
    public interface IMotionPlayer
    {
        void Play(IMotionSink target, Track track, float seconds, float delay = 0);
        void Cancel(IMotionSink target);
    }
    public sealed class MotionPlayer : IMotionPlayer
    {
        sealed class Clip
        {
            public WeakReference<IMotionSink> Target;
            public Track Track;
            public float Elapsed, Duration;
        }
        readonly List<Clip> active = new List<Clip>();
        readonly MotionProfile settings;
        public MotionPlayer(MotionProfile settings) { this.settings = settings; }
        public bool Busy => active.Exists(c => c.Track == Track.Pose || c.Track == Track.Blackout);
        public void Play(IMotionSink target, Track track, float seconds, float delay = 0)
        {
            active.RemoveAll(c => c.Track == track && c.Target.TryGetTarget(out var view) &&
                                  ReferenceEquals(view, target));
            if (settings.reduceMotion || seconds <= 0)
            {
                target.Sample(track, 1, 0);
                return;
            }
            active.Add(new Clip { Target = new WeakReference<IMotionSink>(target), Track = track,
                                  Elapsed = -delay, Duration = seconds });
            target.Sample(track, 0, 0);
        }
        public void Cancel(IMotionSink target) =>
            active.RemoveAll(c => !c.Target.TryGetTarget(out var view) || ReferenceEquals(view, target));
        public void Tick(float dt)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Clip c = active[i];
                if (!c.Target.TryGetTarget(out var sink) || (sink is UnityEngine.Object o && o == null))
                {
                    active.RemoveAt(i);
                    continue;
                }
                c.Elapsed += dt;
                if (c.Elapsed < 0) continue;
                float t = Mathf.Clamp01(c.Elapsed / c.Duration);
                if (t >= 1) active.RemoveAt(i);
                sink.Sample(c.Track, t >= 1 ? 1 : settings.easing.Evaluate(t),
                            t >= 1 ? 0 : settings.flight.Evaluate(t));
            }
        }
    }
}
