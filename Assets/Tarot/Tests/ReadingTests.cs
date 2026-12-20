using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using Tarot.Core;
using Tarot.Game;

namespace Tarot.Tests
{
    public sealed class ReadingTests
    {
        sealed class Fixed : IRandomIndex
        {
            readonly Random rng = new Random(8271);
            public int Calls;
            public int Below(int limit)
            {
                Calls++;
                return rng.Next(limit);
            }
        }
        TarotSettings settings;
        Catalog data;
        IntentModel model;
        ReadingInterpreter interpreter;
        [SetUp]
        public void Setup()
        {
            settings = AssetDatabase.LoadAssetAtPath<TarotSettings>("Assets/Tarot/Data/TarotSettings.asset");
            data = settings.CreateCatalog();
            model = new IntentModel(settings.language.texts);
            interpreter = new ReadingInterpreter(data, model);
        }
        [Test]
        public void CatalogIntegrity()
        {
            Assert.AreEqual(78, data.Cards.Count);
            Assert.AreEqual(18, data.Spreads.Count);
            Assert.AreEqual(22, data.Cards.Count(c => c.suit == settings.rules.majorSuit));
            Assert.AreEqual(78, settings.cards.Select(c => c.face).Distinct().Count());
            Assert.IsTrue(settings.cards.All(c => c.face));
            Assert.IsNotNull(settings.style.persian);
            Assert.IsNotNull(settings.style.gold);
            Assert.IsNotNull(settings.audio.reveal);
            foreach (var m in new[] { settings.style.metal, settings.style.orb, settings.style.print,
                                      settings.style.shadow, settings.style.backdrop })
                Assert.IsFalse(ShaderUtil.ShaderHasError(m.shader));
        }

        [TestCase(78, true)]
        [TestCase(22, true)]
        [TestCase(22, false)]
        [TestCase(78, false)]
        public void EveryCutPreservesOrientationAndPermutation(int count, bool reverse)
        {
            for (int packet = 0; packet < 3; packet++)
            {
                var rng = new Fixed();
                var pile = new DrawPile(Enumerable.Range(0, count), reverse, rng);
                Assert.AreEqual(count - 1 + (reverse ? count : 0), rng.Calls);
                var ordered = pile.Cards.ToArray();
                Assert.AreEqual(reverse, ordered.Any(i => i.reversed));
                int start = count * packet / 3;
                pile.Cut(packet, 3);
                CollectionAssert.AreEqual(ordered.Skip(start).Concat(ordered.Take(start)), pile.Cards);
                var ids = new HashSet<int>();
                while (pile.Count > 0)
                    Assert.IsTrue(ids.Add(pile.Take(pile.Count / 2).id));
                Assert.AreEqual(count, ids.Count);
                Assert.AreEqual(count - 1 + (reverse ? count : 0), rng.Calls);
            }
        }

        [Test]
        public void GuardsAndReset()
        {
            var s = new ReadingSession(data, new Fixed(), 3, 0);
            Assert.Throws<InvalidOperationException>(() => s.Draw(0));
            s.Begin("", false, true);
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Cut(3));
            s.Cut(2);
            Assert.Throws<InvalidOperationException>(() => s.Shuffle());
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Draw(78));
            var chosen = s.Remaining[12];
            s.Draw(12);
            Assert.AreEqual(chosen, s.Drawn[0]);
            var rest = s.Remaining.Take(2).ToArray();
            s.Fill();
            CollectionAssert.AreEqual(rest, s.Drawn.Skip(1));
            s.Reveal(false);
            s.Reveal(true);
            Assert.Throws<InvalidOperationException>(() => s.Reveal(true));
            s.Reset();
            Assert.IsNull(s.Result);
            Assert.AreEqual(0, s.Drawn.Count);
            Assert.AreEqual(Phase.Home, s.Phase);
        }
        [Test]
        public void QuestionCannotChangeDraw()
        {
            Reading Run(string question)
            {
                var s = new ReadingSession(data, new Fixed(), 3, 0);
                s.Begin(question, false, true);
                s.Cut(1);
                s.Fill();
                s.Reveal(true);
                return s.Result;
            }
            var none = Run("");
            var work = Run("Should I change my job?");
            CollectionAssert.AreEqual(none.picks, work.picks);
            var l = new Language(settings.language.texts, false);
            var a = interpreter.Read(none, l);
            var b = interpreter.Read(work, l);
            Assert.IsEmpty(a.Context);
            Assert.IsNotEmpty(b.Context);
            Assert.AreEqual(a.Summary, b.Summary);
        }
        [TestCase("Should I take the job?", "career")]
        [TestCase("رابطه‌ام به کجا می‌رسد؟", "love")]
        [TestCase("آیا تغییر شغل برای من مناسب است؟", "career")]
        [TestCase("درس و کنکور", "education")]
        [TestCase("بودجه و درآمد", "resources")]
        [TestCase("What about my sister?", "family")]
        [TestCase("آینده مهاجرت", "move")]
        [TestCase("job relationship", null)]
        [TestCase("what lies ahead?", null)]
        [TestCase("  ", null)]
        public void TopicOrAbstain(string q, string expected) => Assert.AreEqual(expected,
                                                                                 model.Predict(q)?.code);

        [Test]
        public void EveryLayoutEveryOrientationBothLanguages()
        {
            foreach (var spread in data.Spreads)
                foreach (bool fa in new[] { true, false })
                    foreach (bool reversed in new[] { false, true })
                        foreach (int start in Enumerable.Range(0, data.Cards.Count))
                        {
                            var l = new Language(settings.language.texts, fa);
                            var r = new Reading {
                                spread = spread.id,
                                picks =
                                    spread.positions
                                        .Select((p, i) => new Pick(
                                                    data.Cards[(start + i) % data.Cards.Count].id, reversed))
                                        .ToArray()
                            };
                            var report = interpreter.Read(r, l);
                            Assert.AreEqual(spread.positions.Length, report.Rows.Count);
                            StringAssert.DoesNotContain("{", report.ToText());
                            Assert.IsNotEmpty(report.Next);
                            Assert.IsNotEmpty(report.Summary);
                            for (int i = 0; i < report.Rows.Count; i++)
                            {
                                StringAssert.Contains(l.Of(spread.positions[i].label), report.Rows[i].Title);
                                StringAssert.Contains(l.Of(data.Card(r.picks[i].id).Side(reversed).insight),
                                                      report.Rows[i].Body);
                            }
                        }
        }

        [Test]
        public void JournalRoundTripUsesIsolatedTestFolder()
        {
            string folder = Path.GetFullPath("Delivery/Reports/Journal-" + Guid.NewGuid().ToString("N"));
            var log = new Journal(folder, 1, data);
            var s = new ReadingSession(data, new Fixed(), 3, 0);
            s.Begin("Test", true, false);
            s.Cut(1);
            s.Fill();
            s.Reveal(true);
            Assert.AreEqual(WriteStatus.Saved, log.Save(s.Result));
            Assert.AreEqual(WriteStatus.Duplicate, log.Save(s.Result));
            var reloaded = new Journal(folder, 1, data);
            CollectionAssert.AreEqual(s.Drawn, reloaded.Items.Single().picks);
            Assert.True(reloaded.Remove(s.Result.key));
            Assert.IsEmpty(new Journal(folder, 1, data).Items);
        }
        sealed class Sink : IMotionSink
        {
            public float Last;
            public void Sample(Track track, float progress, float arc) { Last = progress; }
        }
        [Test]
        public void TweenReplacementAndCancellation()
        {
            var player = new MotionPlayer(settings.motion);
            var v = new Sink();
            player.Play(v, Track.Pose, 1);
            player.Tick(.5f);
            Assert.That(v.Last, Is.InRange(.1f, .9f));
            player.Play(v, Track.Pose, 2);
            player.Tick(.5f);
            Assert.Less(v.Last, .5f);
            player.Cancel(v);
            float x = v.Last;
            player.Tick(3);
            Assert.AreEqual(x, v.Last);
            Assert.IsFalse(player.Busy);
        }
    }
}
