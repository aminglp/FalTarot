using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Tarot.Game;

namespace Tarot.Editor
{
    // One-time migration, preserving existing card data, material GUIDs and custom rules.
    public static class EditionFour
    {
        public static void Apply()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TarotSettings>(ContentFactory.Config);
            if (!Application.isBatchMode || cfg.style.seer) throw new System.InvalidOperationException();
            var seed = JsonUtility.FromJson<ContentFactory.Seed>(
                File.ReadAllText(ContentFactory.Root + "Data/Seed.json"));
            var keys = new[] { "thinking", "thinkingInfo", "quick", "synthesis", "offlineFallback", "retry", "cut", "pileHint", "privacy" };
            var texts = cfg.language.texts;
            texts.phrases = texts.phrases.Where(p => !keys.Contains(p.key))
                .Concat(seed.texts.phrases.Where(p => keys.Contains(p.key))).ToArray();
            foreach (int i in new[] {2,3}) texts.guide[i] = seed.texts.guide[i];
            Texture2D Art(string name, bool alpha = false)
            {
                string path = ContentFactory.Root + "Art/Anime/" + name + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = alpha;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var style = cfg.style;
            style.seer = Art("seer",true);
            style.salon = Art("salon");
            style.salonTall = Art("salonTall");
            style.blink = Art("blink",true);
            style.gesture = Art("gesture",true);
            style.tableLeft = Art("tableLeft");
            style.orbRadius = .088f;
            style.orbY = .614f;
            style.orbPortraitY = .583f;
            style.pileY = .558f;
            style.seerHeight = new Vector2(.497f,.452f);
            style.seerBottom = new Vector2(.678f,.645f);
            cfg.synthesis = AssetDatabase.LoadAssetAtPath<TextAsset>(ContentFactory.Root+"Data/Synthesis.json");
            foreach (var target in new Object[] { cfg, cfg.motion, style, cfg.language })
                EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();
            Debug.Log("EDITION_FOUR_OK");
        }
    }
}
