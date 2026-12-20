using System;
using System.Linq;
using UnityEngine;
using Tarot.Core;

namespace Tarot.LocalAI
{
    [Serializable]
    public sealed class ModelSettings
    {
        public string model, generationPrefix;
        public int threads, maxTokens, baseTokens, tokensPerCard, seconds;
        public int seed, retrySeed, repeatWindow, dryWindow, dryAllowedLength;
        public float temperature, repeatPenalty, dryMultiplier;
        public Words system, noQuestion, retryPrompt;

        public int TokenBudget(int count) => Math.Min(maxTokens, baseTokens + tokensPerCard * count);
    }

    public sealed class ReadingPrompt
    {
        [Serializable] sealed class Payload
        {
            public string spread, tendency;
            public Row[] cards;
            public string question;
        }
        [Serializable] sealed class Row
        {
            public string position, card, direction, meaning, clue;
        }
        readonly Catalog data;
        readonly ModelSettings config;
        readonly Language en, fa;
        public ReadingPrompt(Catalog data, TextData texts, ModelSettings config)
        {
            this.data = data;
            this.config = config;
            en = new Language(texts, false);
            fa = new Language(texts, true);
        }
        public string Compose(Reading reading, bool persian, bool retry = false)
        {
            if (!data.Accepts(reading)) throw new ArgumentException("Invalid spread");
            var l = persian ? fa : en;
            var spread = data.Spread(reading.spread);
            var focus = reading.picks[spread.focus];
            string lean = data.Card(focus.id).Side(focus.reversed).lean;
            var input = new Payload {
                question = new string((reading.question ?? "").Where(c => !char.IsControl(c) &&
                    c != '<' && c != '>').Take(512).ToArray()).Trim(),
                spread = l.Of(spread.name),
                tendency = spread.binary ? l[lean == "+" ? "yes" : lean == "-" ? "no" : "maybe"] : "",
                cards = reading.picks.Select((pick, i) => {
                    var c = data.Card(pick.id);
                    var side = c.Side(pick.reversed);
                    return new Row { position = l.Of(spread.positions[i].label), card = l.Of(c.name),
                        direction = l.Direction(pick.reversed), meaning = l.Of(side.theme),
                        clue = l.Of(side.brief) };
                }).ToArray()
            };
            string Turn(string role, string content) =>
                "<|im_start|>" + role + "\n" + content + "<|im_end|>\n";
            var instructions = l.Of(input.question.Length == 0 ? config.noQuestion : config.system);
            if (retry) instructions += "\n" + l.Of(config.retryPrompt);
            return Turn("system", instructions) + Turn("user", JsonUtility.ToJson(input)) +
                "<|im_start|>assistant\n" + config.generationPrefix;
        }
    }
}
