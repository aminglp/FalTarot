using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Tarot.Core;

namespace Tarot.Game
{
    public sealed class TableDirector : IDisposable
    {
        readonly Transform root;
        readonly TableSpace space;
        readonly IMotionPlayer player;
        readonly TableGeometry geometry;
        readonly TarotSettings settings;
        readonly TableStyle style;
        readonly MotionProfile motion;
        readonly ReadingRoom room;
        readonly Dictionary<int, Texture> faces;
        readonly Dictionary<string, CardView> views = new Dictionary<string, CardView>();
        readonly HashSet<string> used = new HashSet<string>();
        int shuffles;
        Phase shown;
        public Pose[] Slots { get; private set; }
        public TableDirector(Transform parent, Camera camera, TarotSettings config, IMotionPlayer animator)
        {
            root = parent;
            settings = config;
            style = config.style;
            motion = config.motion;
            player = animator;
            space = new TableSpace(camera, style);
            geometry = new TableGeometry(style);
            room = parent.gameObject.AddComponent<ReadingRoom>();
            room.Init(geometry, config, space, player);
            faces = config.cards.ToDictionary(c => c.data.id, c => (Texture)c.face);
        }
        public void Present(ReadingSession session, Action<int> click, bool instant,
                            bool reshuffle = false)
        {
            used.Clear();
            var phase = session.Phase;
            bool opening = phase != shown;
            shown = phase;
            room.Display(phase, instant, session.Packets);
            Slots = Array.Empty<Pose>();
            void Show(string key, int id, Pose target, Action<int> onClick, float seconds, float delay = 0,
                      Texture image = null, bool inverse = false, bool glow = false)
            {
                used.Add(key);
                bool fresh = !views.TryGetValue(key, out var v);
                if (fresh)
                {
                    v = new GameObject(key).AddComponent<CardView>();
                    v.transform.SetParent(root, false);
                    v.Init(geometry, style, motion, space, player);
                    views.Add(key, v);
                }
                var origin = phase == Phase.Cut
                    ? new Pose(.5f, -.24f, target.size * .92f, target.depth, 19, 0, -8)
                    : new Pose(.5f, -.14f, Math.Min(target.size, .17f), 0, 20, 0, -12);
                v.Display(id, origin, target, image, inverse, glow, onClick, instant ? 0 : seconds, delay,
                          fresh);
            }
            if (phase == Phase.Cut)
            {
                if (reshuffle) shuffles++;
                for (int i = 0; i < session.Packets; i++)
                    for (int j = 0; j < style.stackLayers; j++)
                        Show($"Packet {shuffles}-{i}-{j}", i, space.Pile(i, session.Packets, j),
                             j == style.stackLayers - 1 ? click : null, motion.shuffle,
                             motion.brighten * .4f + i * motion.pileInterval);
            }
            else if (phase != Phase.Home)
            {
                bool choosing = phase == Phase.Pick;
                if (choosing)
                {
                    int total = session.Remaining.Count + session.Drawn.Count;
                    var board = new SelectionLayout(total, session.Layout.positions.Length,
                                                    space.Ratio, style);
                    Slots = board.Tray;
                    for (int i = 0; i < session.Remaining.Count; i++)
                    {
                        int id = session.Remaining[i].id;
                        float delay = opening ? motion.brighten * .32f + motion.boardDuration * i / total : 0;
                        Show("Card " + id, i, board.Cards[i], click, opening ? motion.deal : motion.gather, delay);
                    }
                }
                else Slots = space.Spread(session.Layout, false);
                if (!choosing && Slots.Length > 1 && Slots[1].roll == 90 && session.Revealed == 1)
                {
                    Slots[0].depth = .09f;
                    Slots[1].center.x += Slots[1].size * .27f / space.Ratio;
                }
                for (int i = 0; i < session.Drawn.Count; i++)
                {
                    Pick p = session.Drawn[i];
                    bool revealed = i < session.Revealed;
                    bool next = phase == Phase.Reveal && i == session.Revealed;
                    var target = Slots[i];
                    target.flip = revealed ? 180 : 0;
                    Show("Card " + p.id, i, target, next || phase == Phase.Complete ? click : null,
                         revealed ? motion.flip : motion.deal,
                         phase == Phase.Complete ? i * motion.delay : (choosing ? 0 : i * motion.stagger),
                         faces[p.id], p.reversed, next);
                }
            }
            foreach (string k in views.Keys.Where(k => !used.Contains(k)).ToArray())
            {
                views[k].Retire();
                views.Remove(k);
            }
        }
        public void Dispose()
        {
            foreach (var v in views.Values)
                if (v) v.Retire();
            views.Clear();
            player.Cancel(room);
            geometry.Dispose();
        }
    }
}
