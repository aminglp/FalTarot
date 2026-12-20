using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Tarot.Core;
using Tarot.Game;

namespace Tarot.Tests
{
    public sealed class ReadingCopyTests
    {
        Catalog catalog;
        TextData copy;
        ReadingInterpreter interpreter;
        Language fa;

        [SetUp]
        public void Setup()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TarotSettings>("Assets/Tarot/Data/TarotSettings.asset");
            catalog = settings.CreateCatalog();
            copy = settings.language.texts;
            fa = new Language(copy, true);
            interpreter = new ReadingInterpreter(catalog, new IntentModel(copy));
        }

        static Reading Single(string question, int id, bool reverse = false) => new Reading {
            spread = "single", question = question, picks = new[] { new Pick(id, reverse) }
        };

        [Test]
        public void EveryCardHasTwoCompleteReadingsAndQuestions()
        {
            foreach (var card in catalog.Cards)
            {
                Assert.AreNotEqual(card.upright.insight.fa, card.reversed.insight.fa);
                Assert.AreNotEqual(card.upright.question.fa, card.reversed.question.fa);
                foreach (var m in new[] { card.upright, card.reversed })
                {
                    Assert.That(m.insight.fa.Length, Is.GreaterThan(35), card.name.en);
                    Assert.IsNotEmpty(m.step.fa);
                    StringAssert.EndsWith("؟", m.question.fa);
                    StringAssert.EndsWith("?", m.question.en);
                    Assert.IsNotEmpty(m.lens);
                    foreach (var topic in copy.topics)
                    {
                        var words = topic.applications.Single(a => a.key == m.lens).words;
                        Assert.IsNotEmpty(words.fa);
                        Assert.IsNotEmpty(words.en);
                        StringAssert.DoesNotContain("{", words.fa + words.en);
                    }
                }
            }
        }

        [Test]
        public void SameQuestionChangesWithCardAndLanguage()
        {
            const string job = "آیا تغییر شغل برای من مناسب است؟";
            var moon = interpreter.Read(Single(job, 18), fa);
            var nine = interpreter.Read(Single(job, 72), fa);
            StringAssert.Contains("وظایف", moon.Context);
            StringAssert.Contains("استخدام", moon.Next);
            StringAssert.Contains("اضافه‌کاری", nine.Next);
            Assert.AreNotEqual(moon.Context, nine.Context);
            Assert.AreNotEqual(moon.Context, interpreter.Read(Single("رابطه‌ام چطور است؟", 18), fa).Context);
            Assert.AreNotEqual(moon.Summary, interpreter.Read(Single(job, 18, true), fa).Summary);
            var en = interpreter.Read(Single(job, 18), new Language(copy, false));
            StringAssert.Contains("manager", en.Next);
            Assert.AreNotEqual(moon.Summary, en.Summary);
        }

        [Test]
        public void CareerReadingDoesNotSwitchToRomanticAdvice()
        {
            var reading = new Reading { spread = "time", question = "آیا تغییر شغل برای من مناسب است؟",
                picks = new[] { new Pick(45, true), new Pick(32, false), new Pick(3, true) } };
            var report = interpreter.Read(reading, fa);
            StringAssert.Contains("مدیر", report.Overview);
            StringAssert.Contains("وظایفم", report.Overview);
            StringAssert.Contains("شرایط کار", report.Next);
            StringAssert.Contains("کاری", report.Focus.Question);
            StringAssert.DoesNotContain("علاقه‌ام", report.ToText());
        }

        [Test]
        public void ForecastKeepsSpecificQuestionWhenPastHasTheSameTopic()
        {
            var reading = new Reading { spread = "time", question = "آیا تغییر شغل برای من مناسب است؟",
                picks = new[] { new Pick(24, true), new Pick(72, false), new Pick(15, false) } };
            var report = interpreter.Read(reading, fa);
            StringAssert.Contains("وظایفم", report.Overview);
            Assert.AreEqual(catalog.Spread("time").positions[0].hint.fa, report.Rows[0].Prompt);
            Assert.AreNotEqual(report.Rows[0].Question, report.Rows[2].Question);
        }

        [TestCase("دوستم داره؟", "love")]
        [TestCase("دوست دخترم", "love")]
        [TestCase("آیا پیشنهاد شغلی را قبول کنم؟", "career")]
        [TestCase("هزینه نقل مکان در شهر جدید", "move")]
        [TestCase("دوستم چه کمکی لازم دارد؟", "family")]
        public void InformalExpressions(string q, string expected) =>
            Assert.AreEqual(expected, new IntentModel(copy).Predict(q)?.code);

        [TestCase("")]
        [TestCase("آیا خبر خوبی می‌رسد؟")]
        [TestCase("job relationship")]
        public void UncertainQuestionStillGetsFullCardReading(string question)
        {
            var report = interpreter.Read(Single(question, 18), fa);
            var txt = report.ToText();
            Assert.IsEmpty(report.Context);
            StringAssert.DoesNotContain(report.ContextLabel, txt);
            StringAssert.Contains(report.Focus.Question, txt);
            StringAssert.Contains(report.Next, txt);
        }

        [Test]
        public void BothChoicesAndTheComparisonCardMatter()
        {
            var reading = new Reading { spread = "choice",
                picks = new[] { new Pick(72, false), new Pick(1, true), new Pick(11, false) } };
            var report = interpreter.Read(reading, fa);
            StringAssert.Contains(catalog.Card(72).upright.question.fa, report.Summary);
            StringAssert.Contains(catalog.Card(1).reversed.question.fa, report.Summary);
            StringAssert.Contains(catalog.Card(11).upright.insight.fa, report.Summary);
            Assert.AreEqual(2, report.FocusIndex);
        }

        [Test]
        public void ShortAnswerMatchesQuestionAndDoesNotAskAnotherQuestion()
        {
            var love = interpreter.Read(Single("دوستم داره؟", 18), fa);
            var again = interpreter.Read(Single("برمی‌گرده؟", 18), fa);
            var work = interpreter.Read(Single("آیا تغییر شغل برای من مناسب است؟", 18), fa);
            StringAssert.Contains("دوستت دارد", love.Answer);
            StringAssert.Contains("برگشتن", again.Answer);
            StringAssert.Contains("شغل", work.Answer);
            StringAssert.Contains("استخدام", work.Next);
            Assert.AreNotEqual(love.Answer, again.Answer);
            foreach (var r in new[] { love, again, work })
            {
                StringAssert.DoesNotContain("؟", r.Answer);
                StringAssert.DoesNotContain("از خودت بپرس", r.Answer);
                StringAssert.Contains(r.Answer, r.ToText());
            }
        }

        [Test]
        public void EveryOrientationGetsItsOwnPlainLanguageAnswer()
        {
            foreach (var c in catalog.Cards)
            {
                var a = interpreter.Read(Single("", c.id), fa);
                var b = interpreter.Read(Single("", c.id, true), fa);
                Assert.AreNotEqual(a.Answer, b.Answer);
                foreach (var r in new[] { a, b })
                {
                    Assert.That(r.Answer.Length, Is.InRange(20, 140), c.name.fa);
                    StringAssert.DoesNotContain("؟", r.Answer);
                    StringAssert.DoesNotContain("{", r.Answer);
                    Assert.IsNotEmpty(r.Next);
                }
            }
        }

        [Test]
        public void SameQuestionAndLeanUseTheSpecificCard()
        {
            const string job = "آیا تغییر شغل برای من مناسب است؟";
            var moon = interpreter.Read(Single(job, 18), fa);
            var wands = interpreter.Read(Single(job, 72), fa);
            Assert.AreEqual(catalog.Card(18).upright.lean, catalog.Card(72).upright.lean);
            Assert.AreNotEqual(moon.Answer, wands.Answer);
            StringAssert.Contains("وظایف", moon.Answer);
            StringAssert.Contains("استراحت", wands.Answer);
            var again = interpreter.Read(Single("دوستم داره؟", 1), fa);
            var other = interpreter.Read(Single("دوستم داره؟", 6), fa);
            Assert.AreNotEqual(again.Answer, other.Answer);
        }

        [Test]
        public void ShortChoiceIncludesBothAlternatives()
        {
            var r = new Reading { spread = "choice",
                picks = new[] { new Pick(72, false), new Pick(1, true), new Pick(11, false) }};
            var report = interpreter.Read(r, fa);
            StringAssert.Contains(catalog.Card(72).upright.brief.fa, report.Answer);
            StringAssert.Contains(catalog.Card(1).reversed.brief.fa, report.Answer);
            StringAssert.Contains(catalog.Card(11).upright.brief.fa, report.Next);
        }

        [Test]
        public void BinaryAnswerMatchesEveryCardAndDirection()
        {
            foreach (var c in catalog.Cards)
                foreach (bool reversed in new[] { false, true })
                {
                    var r = Single("", c.id, reversed);
                    r.spread = "yes";
                    string lean = c.Side(reversed).lean;
                    Assert.AreEqual(fa[lean == "+" ? "yes" : lean == "-" ? "no" : "maybe"],
                                    interpreter.Read(r, fa).Title);
                }
        }

        [Test]
        public void ExportShowsEachCardOnceIncludingTheFocusAndUsesHeadings()
        {
            foreach (var s in catalog.Spreads)
                foreach (var lang in new[] { fa, new Language(copy, false) })
                {
                    Assert.IsNotEmpty(lang[s.inputHint]);
                    var r = new Reading { spread = s.id, question = "کنکور",
                        picks = s.positions.Select((p, i) => new Pick(i + 15, i % 2 == 0)).ToArray() };
                    var report = interpreter.Read(r, lang);
                    string text = report.ToText();
                    StringAssert.DoesNotContain("{", text);
                    StringAssert.Contains(lang["related"], text);
                    StringAssert.Contains(lang["try"], text);
                    Assert.IsNotEmpty(report.Context);
                    foreach (var row in report.Rows)
                        foreach (var item in new[] { row.Title, row.Body, row.Question })
                            Assert.AreEqual(2, text.Split(new[] { item }, StringSplitOptions.None).Length,
                                            s.id + " " + item);
                }
        }
    }
}
