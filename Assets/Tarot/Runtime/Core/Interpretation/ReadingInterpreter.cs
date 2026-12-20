using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Tarot.Core
{
    public sealed class Language
    {
        readonly Dictionary<string, Words> dictionary;
        public bool Persian { get; set; }
        public Language(TextData data, bool fa)
        {
            dictionary = data.phrases.ToDictionary(p => p.key, p => p.words);
            Persian = fa;
        }
        public string this[string key] => dictionary[key].Get(Persian);
        public string Of(Words w) => w.Get(Persian);
        public string Number(int n)
        {
            var value = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Persian
                       ? new string(value.Select(c => char.IsDigit(c) ? (char)('۰' + c - '0') : c).ToArray())
                       : value;
        }
        public string Direction(bool reversed) => this[reversed ? "reversed" : "upright"];
    }

    public sealed class Report
    {
        public string Title, Summary, Next, Context, Answer;
        public string NextLabel, ContextLabel, QuestionLabel, DetailLabel;
        public int FocusIndex;
        public readonly List<Detail> Rows = new List<Detail>();
        public Detail Focus => Rows[FocusIndex];

        public bool HasContext => !string.IsNullOrEmpty(Context);
        public string Overview => HasContext ? Context : Summary;
        public bool AlreadyShown(Detail row) => Answer.Contains(row.Body) || Next.Contains(row.Body);

        public string ToText()
        {
            var b = new StringBuilder().AppendLine(Title).AppendLine(Answer);
            void Section(string title, string body)
            {
                if (!string.IsNullOrWhiteSpace(body))
                    b.AppendLine().AppendLine(title).AppendLine(body);
            }
            Section(NextLabel, Next);
            b.AppendLine().AppendLine(HasContext ? ContextLabel : DetailLabel);
            foreach (var row in Rows)
            {
                b.AppendLine().AppendLine(row.Title);
                if (!AlreadyShown(row)) b.AppendLine(row.Body);
                if (!string.IsNullOrEmpty(row.Question)) b.AppendLine(row.Question);
            }
            return b.ToString();
        }
    }

    public sealed class Detail
    {
        public Pick Pick;
        public string Title, Body, Question, Prompt;
    }

    public interface IInterpreter
    {
        Report Read(Reading reading, Language language);
    }

    public sealed class ReadingInterpreter : IInterpreter
    {
        readonly Catalog data;
        readonly IIntentModel topics;
        public ReadingInterpreter(Catalog data, IIntentModel model)
        {
            this.data = data;
            topics = model;
        }

        // Keep the symbolic reading independent of intent. Only the applied interpretation
        // and its follow-up prompts use the detected topic.
        public Report Read(Reading reading, Language lang)
        {
            if (!data.Accepts(reading)) throw new System.ArgumentException("Invalid reading");
            var spread = data.Spread(reading.spread);
            var topic = topics.Predict(reading.question);
            var meanings = reading.picks.Select(p => data.Card(p.id).Side(p.reversed)).ToArray();
            TopicApplication Match(int index) =>
                topic?.applications?.FirstOrDefault(a => a.key == meanings[index].lens);
            var main = Match(spread.focus);
            var template = lang.Of(spread.summary);
            var focus = meanings[spread.focus];
            var rule = main == null ? null : QuestionMatcher.Find(topic.specific, reading.question);
            var variation = rule?.variants?.FirstOrDefault(v => v.lens == focus.lens);
            var shortForm = lang.Of(spread.shortForm);
            // In a comparison, the third card sets the criterion rather than choosing an option.
            bool comparison = !shortForm.Contains("{brief" + spread.focus + "}");
            var suggestion = comparison ? lang.Of(spread.action)
                : (variation?.step ?? rule?.action)?.Get(lang.Persian);
            if (string.IsNullOrWhiteSpace(suggestion))
                suggestion = main == null ? lang.Of(spread.action) : lang.Of(main.words);
            var report = new Report {
                Title = lang["summary"], Summary = template, Context = main == null ? "" : template,
                Next = suggestion, Answer = shortForm,
                FocusIndex = spread.focus, NextLabel = lang["try"], ContextLabel = lang["related"],
                QuestionLabel = lang["personalQuestion"], DetailLabel = lang["details"]
            };
            if (spread.binary)
            {
                string lean = meanings[spread.focus].lean;
                report.Title = lang[lean == "+" ? "yes" : lean == "-" ? "no" : "maybe"];
            }
            // Reserve specific questions for the overview before filling the remaining rows.
            var questions = new string[meanings.Length];
            var used = new HashSet<string>();
            bool InOverview(int index) => template.Contains("{ask" + index + "}");
            foreach (int i in Enumerable.Range(0, meanings.Length).OrderByDescending(InOverview)
                         .ThenByDescending(index => index == spread.focus))
            {
                var match = main == null ? null : Match(i);
                string text = lang.Of(match?.question ?? meanings[i].question);
                questions[i] = used.Add(text) ? text : lang.Of(spread.positions[i].hint);
            }
            for (int i = 0; i < reading.picks.Length; i++)
            {
                var pick = reading.picks[i];
                var slot = spread.positions[i];
                var card = data.Card(pick.id);
                var meaning = meanings[i];
                var name = lang.Of(card.name);
                var insight = lang.Of(meaning.insight);
                var question = lang.Of(meaning.question);
                var application = main == null ? null : Match(i);
                var prompt = questions[i];

                string Bind(string text, string message, string ask) =>
                    text.Replace("{theme" + i + "}", lang.Of(meaning.theme))
                        .Replace("{insight" + i + "}", message).Replace("{step" + i + "}", lang.Of(meaning.step))
                        .Replace("{name" + i + "}", name).Replace("{ask" + i + "}", ask);
                string brief = lang.Of(meaning.brief);
                if (i == spread.focus && main != null && !comparison)
                {
                    var answer = rule == null ? main.outlook : rule.Answer(focus.lean);
                    if (!spread.binary && variation != null) answer = variation.answer;
                    brief = lang.Of(answer);
                }
                string token = "{brief" + i + "}";
                report.Answer = report.Answer.Replace(token, brief);
                report.Next = report.Next.Replace(token, brief);
                report.Summary = Bind(report.Summary, insight, question);
                report.Next = Bind(report.Next, insight, question);
                if (main != null)
                    report.Context = Bind(report.Context,
                        application == null ? insight : lang.Of(application.outlook), prompt);

                report.Rows.Add(new Detail {
                    Pick = pick, Body = insight, Question = prompt,
                    Prompt = InOverview(i) ? "" : prompt,
                    Title = lang.Of(slot.label) + "  ·  " + name + "  (" + lang.Direction(pick.reversed) + ")"
                });
            }
            return report;
        }
    }
}
