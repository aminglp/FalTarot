using System;
using System.Collections.Generic;
using System.Linq;

namespace Tarot.Core
{
    [Serializable]
    public sealed class Words
    {
        public string en, fa;
        public string Get(bool persian) => persian ? fa : en;
    }

    [Serializable]
    public sealed class Meaning
    {
        public Words theme, insight, step, question, brief;
        public string lean, lens;
    }

    [Serializable]
    public sealed class CardData
    {
        public int id, suit, rank;
        public Words name, symbol;
        public Meaning upright, reversed;
        public Meaning Side(bool inverse) => inverse ? reversed : upright;
    }

    [Serializable]
    public sealed class PositionData
    {
        public Words label, hint;
        public float x, y, turn;
    }

    [Serializable]
    public sealed class SpreadData
    {
        public string id, inputHint;
        public Words name, description, summary, action, shortForm;
        public PositionData[] positions;
        public bool binary;
        public int focus;
    }

    [Serializable]
    public sealed class Phrase
    {
        public string key;
        public Words words;
    }
    [Serializable]
    public sealed class TopicApplication
    {
        public string key;
        public Words words, outlook, question;
    }
    [Serializable]
    public sealed class AnswerVariant
    {
        public string lens;
        public Words answer, step;
    }
    [Serializable]
    public sealed class QuestionRule
    {
        public string[] terms;
        public Words positive, uncertain, negative, action;
        public AnswerVariant[] variants;
        public Words Answer(string lean) => lean == "+" ? positive : lean == "-" ? negative : uncertain;
    }
    [Serializable]
    public sealed class Topic
    {
        public string code;
        public string[] examples;
        public TopicApplication[] applications;
        public QuestionRule[] specific;
    }
    [Serializable]
    public sealed class TextData
    {
        public Phrase[] phrases;
        public Words[] guide;
        public Topic[] topics;
        public string[] ignoredWords;
        public float confidenceMargin = 0.4f;
    }

    public sealed class Catalog
    {
        readonly Dictionary<int, CardData> lookup;
        readonly Dictionary<string, SpreadData> layouts;
        public IReadOnlyList<CardData> Cards { get; }
        public IReadOnlyList<SpreadData> Spreads { get; }
        public Catalog(CardData[] cards, SpreadData[] spreads)
        {
            lookup = cards.ToDictionary(c => c.id);
            layouts = spreads.ToDictionary(s => s.id);
            if (cards.Length == 0 || spreads.Length == 0) throw new ArgumentException("Empty catalog");
            foreach (var s in spreads)
                if (s.positions.Length == 0 || s.positions.Length > cards.Length || s.focus < 0 ||
                    s.focus >= s.positions.Length)
                    throw new ArgumentException("Invalid slots in " + s.id);
            Cards = Array.AsReadOnly(cards);
            Spreads = Array.AsReadOnly(spreads);
        }
        public CardData Card(int id) => lookup[id];
        public SpreadData Spread(string id) => layouts[id];
        public bool Accepts(Reading r) => r != null && r.spread != null
                                          && layouts.TryGetValue(r.spread, out var s) && r.picks != null
                                          && r.picks.Length == s.positions.Length
                                          && r.picks.All(p => lookup.ContainsKey(p.id)) &&
                                          r.picks.Select(p => p.id).Distinct().Count() == r.picks.Length;
    }
}
