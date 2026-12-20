using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Tarot.Core;
using Tarot.Game;
using Tarot.LocalAI;
using UnityEditor;
using UnityEngine;

namespace Tarot.Tests
{
    public sealed class OfflineGenerationTests
    {
        const string Valid = "{\"answer\":\"Start small. Build on a trial.\"," +
            "\"step\":\"Set a date.\",\"links\":[\"Check the costs.\"]}";
        const string Repeated = "{\"answer\":\"Start small. Start small. Start small. Start small.\"," +
            "\"step\":\"Set a date.\",\"links\":[\"Check the costs.\"]}";

        [Test]
        public void CardCountsHaveOneSlotPerPositionAndBoundedGeneration()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TarotSettings>("Assets/Tarot/Data/TarotSettings.asset");
            var model = JsonUtility.FromJson<ModelSettings>(settings.synthesis.text);
            Assert.AreNotEqual(model.retrySeed,model.seed);
            Assert.Greater(model.dryMultiplier,0);
            Assert.Greater(model.repeatPenalty,1);
            foreach (var spread in settings.CreateCatalog().Spreads)
            {
                int count = spread.positions.Length;
                string root = ResponseFormat.Grammar(count).Split('\n')[0];
                Assert.AreEqual(count,root.Split(new[] {" line"},StringSplitOptions.None).Length-1);
                Assert.That(model.TokenBudget(count), Is.InRange(1,model.maxTokens));
            }
            Assert.Less(model.TokenBudget(1),model.TokenBudget(12));
            Assert.Throws<ArgumentOutOfRangeException>(() => ResponseFormat.Grammar(0));
        }

        [Test]
        public void RepeatedEnglishAndPersianPhrasesAreRejected()
        {
            Assert.IsNull(LocalReader.Parse(Repeated,false,1));
            var sample = new Synthesis {
                answer = "پیش از شروع دربارهٔ سهم هر نفر صحبت کن.",
                step = "اول هزینه‌های هر بخش را جدا بنویس. اول هزينه هاي هر بخش را جدا بنويس.",
                links = new[] {"اطلاعات بیشتری لازم داری."}
            };
            Assert.IsFalse(sample.Usable(true,1));
            sample.step = "هزینهٔ رفت‌وآمد و اجاره را جداگانه حساب کن.";
            Assert.IsTrue(sample.Usable(true,1));
            sample.links = new[] {sample.links[0],sample.links[0]};
            Assert.IsFalse(sample.Usable(true,2));
        }

        [TestCase(Repeated)]
        [TestCase("{\"links\":[\"First item.\"],\"step\":\"Read more")]
        [TestCase("{\"answer\":\"Start small.\",\"step\":\"Set a date.\",\"links\":[]}")]
        public void BadFirstResultRetriesWithDifferentPromptAndSameDeadline(string bad)
        {
            int calls = 0;
            CancellationToken firstToken = default;
            var task = LocalReader.GenerateChecked(false,1,30,CancellationToken.None,(retry,token) => {
                if (calls++ == 0) firstToken = token;
                Assert.AreEqual(firstToken,token);
                Assert.AreEqual(calls == 2,retry);
                return Task.FromResult(retry ? Valid : bad);
            });
            Assert.AreEqual("Set a date.",task.GetAwaiter().GetResult().step);
            Assert.AreEqual(2,calls);
        }

        [TestCase(Valid,1,true)]
        [TestCase(null,1,false)]
        [TestCase(Repeated,2,false)]
        public void NoUnnecessaryOrUnboundedRetry(string output,int expected,bool success)
        {
            int calls = 0;
            var task = LocalReader.GenerateChecked(false,1,30,CancellationToken.None,(r,t) => {
                calls++;
                return Task.FromResult(output);
            });
            Assert.AreEqual(success,task.GetAwaiter().GetResult() != null);
            Assert.AreEqual(expected,calls);
        }

        [Test]
        public void QuickReadingCancelsBeforeRetry()
        {
            using (var source = new CancellationTokenSource())
            {
                int calls = 0;
                var task = LocalReader.GenerateChecked(false,1,30,source.Token,(r,t) => {
                    calls++;
                    source.Cancel();
                    return Task.FromResult(Repeated);
                });
                Assert.IsTrue(task.IsCanceled);
                Assert.AreEqual(1,calls);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EmptyQuestionUsesExampleInstructionsWithoutInventingAnIntention(bool persian)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TarotSettings>("Assets/Tarot/Data/TarotSettings.asset");
            var model = JsonUtility.FromJson<ModelSettings>(cfg.synthesis.text);
            var prompt = new ReadingPrompt(cfg.CreateCatalog(), cfg.language.texts, model);
            var sample = new Reading { spread = "single", question = "  ", picks = new[] { new Pick(18, true) } };
            var empty = prompt.Compose(sample, persian);
            StringAssert.Contains(model.noQuestion.Get(persian), empty);
            StringAssert.Contains("\"question\":\"\"", empty);
            Assert.AreEqual("  ", sample.question);
            sample.question = persian ? "چطور شروع کنم؟" : "How do I start?";
            var asked = prompt.Compose(sample, persian);
            StringAssert.Contains(model.system.Get(persian), asked);
            StringAssert.DoesNotContain(model.noQuestion.Get(persian), asked);
        }

        [Test]
        public void SecondAttemptKeepsAllCardFactsButChangesInstructions()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TarotSettings>("Assets/Tarot/Data/TarotSettings.asset");
            var model = JsonUtility.FromJson<ModelSettings>(cfg.synthesis.text);
            var catalog = cfg.CreateCatalog();
            var prompt = new ReadingPrompt(catalog,cfg.language.texts,model);
            var sample = new Reading { spread="single",question="آماده‌ام؟", picks=new[]{ new Pick(18,true) }};
            foreach (bool fa in new[]{true,false})
            {
                string first = prompt.Compose(sample,fa), retry = prompt.Compose(sample,fa,true);
                Assert.AreNotEqual(first,retry);
                const string marker = "<|im_start|>user";
                Assert.AreEqual(first.Substring(first.IndexOf(marker,StringComparison.Ordinal)),
                                retry.Substring(retry.IndexOf(marker,StringComparison.Ordinal)));
                StringAssert.Contains(catalog.Card(18).reversed.brief.Get(fa),retry);
            }
        }
    }
}
