using System;
using System.Text.RegularExpressions;

namespace Tarot.Core
{
    // Match an authored question only within a topic the local model recognized.
    public static class QuestionMatcher
    {
        static string Normalize(string s) => " " + Regex.Replace(
            s.ToLowerInvariant().Replace('ي', 'ی').Replace('ك', 'ک').Replace("\u200c", ""),
            @"[^\p{L}]+", " ").Trim() + " ";

        public static QuestionRule Find(QuestionRule[] rules, string question)
        {
            if (rules == null || string.IsNullOrWhiteSpace(question)) return null;
            var text = Normalize(question);
            QuestionRule best = null;
            int length = 0;
            foreach (var rule in rules)
            {
                if (rule.terms == null) continue;
                foreach (var term in rule.terms)
                {
                    if (string.IsNullOrWhiteSpace(term)) continue;
                    string candidate = Normalize(term);
                    if (candidate.Length <= length || text.IndexOf(candidate, StringComparison.Ordinal) < 0)
                        continue;
                    best = rule;
                    length = candidate.Length;
                }
            }
            return best;
        }
    }
}
