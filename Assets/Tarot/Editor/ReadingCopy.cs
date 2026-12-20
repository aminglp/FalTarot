using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Tarot.Game;

namespace Tarot.Editor
{
    // One-time migration for the original edition. Do not overwrite later Inspector edits.
    public static class ReadingCopy
    {
        // Add only the authored response variants. Preserve all unrelated Inspector values.
        public static void ApplyVariants()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run in batch mode.");
            var language = AssetDatabase.LoadAssetAtPath<TarotSettings>(ContentFactory.Config).language;
            var seed = JsonUtility.FromJson<ContentFactory.Seed>(
                File.ReadAllText(ContentFactory.Root + "Data/Seed.json"));
            foreach (var topic in language.texts.topics)
            {
                var source = seed.texts.topics.Single(t => t.code == topic.code);
                foreach (var rule in topic.specific)
                {
                    var match = source.specific.Single(r => rule.terms.SequenceEqual(r.terms));
                    if (match.variants == null || match.variants.Length == 0) continue;
                    if (rule.variants != null && rule.variants.Length != 0)
                        throw new InvalidOperationException("Already applied.");
                    rule.variants = match.variants;
                }
            }
            EditorUtility.SetDirty(language);
            AssetDatabase.SaveAssets();
            Debug.Log("READING_VARIANTS_OK");
        }

        public static void Apply()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run the migration in batch mode.");
            var config = AssetDatabase.LoadAssetAtPath<TarotSettings>(ContentFactory.Config);
            var seed = JsonUtility.FromJson<ContentFactory.Seed>(
                File.ReadAllText(ContentFactory.Root + "Data/Seed.json"));
            var cards = seed.cards.ToDictionary(c => c.id);
            var spreads = seed.spreads.ToDictionary(s => s.id);
            if (config.cards.Any(c => !string.IsNullOrEmpty(c.data.upright.brief?.fa)))
                throw new InvalidOperationException("The reading copy has already been migrated.");
            if (cards.Count != config.cards.Length || spreads.Count != config.spreads.Length ||
                seed.texts.topics.Any(t => t.applications.Length != 8))
                throw new InvalidDataException("Unexpected source content.");
            foreach (var asset in config.cards)
            {
                var old = asset.data;
                var copy = cards[old.id];
                if (old.suit != copy.suit || old.rank != copy.rank || old.name.en != copy.name.en ||
                    old.upright.lean != copy.upright.lean || old.reversed.lean != copy.reversed.lean ||
                    (!string.IsNullOrEmpty(old.upright.lens) && old.upright.lens != copy.upright.lens) ||
                    (!string.IsNullOrEmpty(old.reversed.lens) && old.reversed.lens != copy.reversed.lens))
                    throw new InvalidDataException(asset.name + " has already changed.");
            }
            foreach (var asset in config.spreads)
            {
                var old = asset.data;
                var copy = spreads[old.id];
                if (old.focus != copy.focus || old.binary != copy.binary ||
                    old.positions.Length != copy.positions.Length ||
                    old.positions.Where((p,i) => !Mathf.Approximately(p.x,copy.positions[i].x) ||
                        !Mathf.Approximately(p.y,copy.positions[i].y) ||
                        !Mathf.Approximately(p.turn,copy.positions[i].turn)).Any())
                    throw new InvalidDataException("Layout has changed in " + asset.name);
            }
            foreach (var asset in config.cards)
            {
                var copy = cards[asset.data.id];
                asset.data.upright = copy.upright;
                asset.data.reversed = copy.reversed;
                EditorUtility.SetDirty(asset);
            }
            foreach (var asset in config.spreads)
            {
                var old = asset.data;
                var copy = spreads[old.id];
                old.inputHint = copy.inputHint;
                old.summary = copy.summary;
                old.shortForm = copy.shortForm;
                old.action = copy.action;
                old.description = copy.description;
                old.name = copy.name;
                for (int i=0; i<old.positions.Length; i++)
                {
                    old.positions[i].label = copy.positions[i].label;
                    old.positions[i].hint = copy.positions[i].hint;
                }
                EditorUtility.SetDirty(asset);
            }
            if (config.style.selection == null) config.style.selection = new SelectionStyle();
            EditorUtility.SetDirty(config.style);
            config.language.texts = seed.texts;
            EditorUtility.SetDirty(config.language);
            AssetDatabase.SaveAssets();
            Debug.Log("READING_COPY_OK " + cards.Count + " cards " + spreads.Count + " layouts");
        }
    }
}
