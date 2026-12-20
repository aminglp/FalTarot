using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Tarot.LocalAI
{
    // Keep the output shape independent of the deck, prompt text and native process.
    public static class ResponseFormat
    {
        const string Template = @"root ::= ""{\n  \""links\"": [\n    "" line{links} ""\n  ],\n  \""answer\"": \"""" sentence "" "" sentence ""\"",\n  \""step\"": "" step ""\n}""
line ::= ""\"""" [^""\\\x00-\x1f.?!\u061f:<>]{5,192} [.!?\u061f] ""\""""
sentence ::= [^""\\\x00-\x1f.?!\u061f:<>]{6,225} [.!?\u061f]
step ::= ""\"""" [^""\\\x00-\x1f.?!\u061f:<>]{6,192} ""."" ""\""""";
        const string NextSlot = @" "",\n    "" line";

        public static string Grammar(int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            return Template.Replace("{links}", string.Concat(Enumerable.Repeat(NextSlot, count - 1)));
        }

        // Mono on Windows passes one command line to CreateProcess. Escape every embedded
        // quote as well as the backslashes immediately preceding that quote.
        internal static string GrammarArgument(int count)
        {
            string escaped = Regex.Replace(Grammar(count), @"\\*""", match =>
                new string('\\', (match.Length - 1) * 2 + 1) + "\"");
            return "\"" + escaped + "\"";
        }
    }
}
