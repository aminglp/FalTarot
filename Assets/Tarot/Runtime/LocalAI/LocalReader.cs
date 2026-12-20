using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Tarot.Core;
using UnityEngine;

namespace Tarot.LocalAI
{
    public sealed class LocalReader : IReadingSynthesizer
    {
        readonly ReadingPrompt prompt;
        readonly ModelSettings options;
        readonly string directory;

        public LocalReader(Catalog data, TextData texts, TextAsset settings)
        {
            directory = Path.GetFullPath(Path.Combine(Application.dataPath,
                Application.isEditor ? "../Delivery/LocalAI" : "../LocalAI"));
            if (settings == null) return;
            options = JsonUtility.FromJson<ModelSettings>(settings.text);
            prompt = new ReadingPrompt(data, texts, options);
        }

        public async Task<Synthesis> Generate(Reading reading, bool persian, CancellationToken token)
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if (prompt == null || !File.Exists(Path.Combine(directory, options.model))) return null;
            int count = reading.picks.Length;
            return await GenerateChecked(persian, count, options.seconds, token, (retry, cancel) =>
            {
                var message = prompt.Compose(reading, persian, retry);
                return Task.Run(() => Completion.Run(directory, options, message, count, retry, cancel), cancel);
            });
#else
            await Task.Yield();
            return null;
#endif
        }

        // Both attempts share the same deadline. A cancelled or unavailable engine is never retried.
        public static async Task<Synthesis> GenerateChecked(bool persian, int count, int seconds,
            CancellationToken token, Func<bool, CancellationToken, Task<string>> run)
        {
            using (var budget = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                budget.CancelAfter(TimeSpan.FromSeconds(seconds));
                for (int attempt = 0; attempt < 2; ++attempt)
                {
                    budget.Token.ThrowIfCancellationRequested();
                    var raw = await run(attempt != 0, budget.Token);
                    budget.Token.ThrowIfCancellationRequested();
                    if (string.IsNullOrWhiteSpace(raw)) return null;
                    var reading = Parse(raw, persian, count);
                    if (reading != null) return reading;
                }
                return null;
            }
        }

        public static Synthesis Parse(string result, bool persian, int count = 0)
        {
            if (string.IsNullOrEmpty(result)) return null;
            int start = result.IndexOf('{'), end = result.LastIndexOf('}');
            if (start < 0 || end <= start) return null;
            try
            {
                var response = JsonUtility.FromJson<Synthesis>(result.Substring(start, end - start + 1));
                return response != null && response.Usable(persian, count) ? response : null;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
