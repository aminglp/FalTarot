using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Tarot.Core
{
    public interface IIntentModel
    {
        Topic Predict(string question);
    }

    // Multinomial naive Bayes. Unknown words provide no evidence.
    public sealed class IntentModel : IIntentModel
    {
        sealed class Profile
        {
            public Topic Topic;
            public Dictionary<string, int> Counts;
            public int Total;
        }
        readonly HashSet<string> vocabulary = new HashSet<string>();
        readonly HashSet<string> stop;
        readonly List<Profile> profiles = new List<Profile>();
        readonly float margin;
        public IntentModel(TextData data)
        {
            margin = data.confidenceMargin;
            stop = new HashSet<string>(data.ignoredWords);
            foreach (var topic in data.topics)
            {
                // Repeating a token in a single training example cannot inflate its vote.
                var words = topic.examples.SelectMany(example => Tokens(example).Distinct()).ToList();
                vocabulary.UnionWith(words);
                profiles.Add(
                    new Profile { Topic = topic, Total = words.Count,
                                  Counts = words.GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count()) });
            }
        }
        IEnumerable<string> Tokens(string text)
        {
            string normalized =
                text.ToLowerInvariant().Replace('ي', 'ی').Replace('ك', 'ک').Replace("\u200c", "");
            return Regex.Split(normalized, @"[^\p{L}]+").Where(w => w.Length > 1 && !stop.Contains(w));
        }
        string Recognized(string token)
        {
            if (vocabulary.Contains(token)) return token;
            // Possessive Persian endings, e.g. شغلم and رابطه‌ام
            foreach (string suffix in new[] { "هایم", "مان", "تان", "شان", "ام", "ات", "اش", "ها", "م", "ت",
                                              "ش" })
                if (token.Length > suffix.Length + 1 && token.EndsWith(suffix, StringComparison.Ordinal))
                {
                    var stem = token.Substring(0, token.Length - suffix.Length);
                    if (vocabulary.Contains(stem)) return stem;
                }
            return null;
        }
        // Match compound entries written with spaces as well as a Persian half-space.
        IEnumerable<string> Evidence(string question)
        {
            var words = Tokens(question).ToArray();
            for (int i = 0; i < words.Length; i++)
            {
                var compound = i + 1 < words.Length ? Recognized(words[i] + words[i + 1]) : null;
                if (compound != null)
                {
                    yield return compound;
                    i++;
                }
                else
                {
                    var word = Recognized(words[i]);
                    if (word != null) yield return word;
                }
            }
        }

        public Topic Predict(string question)
        {
            if (string.IsNullOrWhiteSpace(question)) return null;
            var evidence = Evidence(question).Distinct().ToList();
            if (evidence.Count == 0) return null;
            double first = double.NegativeInfinity, second = first;
            Topic winner = null;
            foreach (var profile in profiles)
            {
                double score = 0;
                foreach (string word in evidence)
                {
                    profile.Counts.TryGetValue(word, out int n);
                    score += Math.Log((n + 1d) / (profile.Total + vocabulary.Count));
                }
                if (score > first)
                {
                    second = first;
                    first = score;
                    winner = profile.Topic;
                }
                else if (score > second)
                    second = score;
            }
            return first - second >= margin ? winner : null;
        }
    }
}
