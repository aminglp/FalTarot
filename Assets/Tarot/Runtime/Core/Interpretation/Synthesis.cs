using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Tarot.Core
{
    [Serializable]
    public sealed class Synthesis
    {
        public string answer, step;
        public string[] links;

        public bool Usable(bool persian, int positions = 0)
        {
            bool Clean(string value)
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length > 850) return false;
                int letters = 0, expected = 0;
                foreach (char ch in value)
                {
                    if (ch == '<' || ch == '>' || char.IsControl(ch)) return false;
                    if (!char.IsLetter(ch)) continue;
                    letters++;
                    if (persian ? ch >= 0x0600 && ch <= 0x06ff : ch <= 127) expected++;
                }
                return expected >= 6 && expected * 2 > letters && !Loops(value);
            }
            if (!Clean(answer) || !Clean(step) || answer == step) return false;
            if (positions == 0) return true;
            if (links == null || links.Length != positions) return false;
            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return Array.TrueForAll(links, link => Clean(link) && unique.Add(link.Trim()));
        }

        // Persian half spaces and punctuation can vary between repetitions.
        static bool Loops(string value)
        {
            string normalized = value.ToLowerInvariant().Replace('ي', 'ی').Replace('ك', 'ک');
            var words = Regex.Split(normalized.Trim(), @"[^\p{L}\p{M}\p{N}]+");
            const int window = 6;
            var phrases = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i <= words.Length - window; i++)
                if (!phrases.Add(string.Join(" ", words, i, window))) return true;
            return false;
        }
    }

    public interface IReadingSynthesizer
    {
        Task<Synthesis> Generate(Reading reading, bool persian, CancellationToken token);
    }
}
