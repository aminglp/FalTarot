using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using TMPro;
using Tarot.Core;
using Tarot.Game;

namespace Tarot.Editor
{
    // One-time content import. Build and Play always use the authored assets.
    public static class ContentFactory
    {
        public const string Root = "Assets/Tarot/";
        public const string Config = Root + "Data/TarotSettings.asset";
        [Serializable]
        internal sealed class Seed
        {
            public CardData[] cards = null;
            public SpreadData[] spreads = null;
            public TextData texts = null;
        }

        static T Create<T>(string name)
            where T : ScriptableObject
        {
            var obj = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(obj, Root + "Data/" + name + ".asset");
            return obj;
        }
        static T Art<T>(string file)
            where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(Root + "Art/" + file) ?? throw new Exception(file);
        static Material Material(string shader)
        {
            var m = new Material(Art<Shader>("Shaders/" + shader + ".shader"));
            AssetDatabase.CreateAsset(m, Root + "Art/Materials/" + shader + ".mat");
            return m;
        }
        static TMP_FontAsset FontAsset(string name, TMP_FontAsset fallback)
        {
            var f = TMP_FontAsset.CreateFontAsset(Art<Font>("Fonts/" + name + ".ttf"), 64, 7,
                                                  GlyphRenderMode.SDFAA, 1024, 1024,
                                                  AtlasPopulationMode.Dynamic, true);
            f.name = name + " SDF";
            f.material.name = name + " SDF Material";
            f.atlasTexture.name = name + " Atlas";
            f.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
            AssetDatabase.CreateAsset(f, Root + "Art/Fonts/" + f.name + ".asset");
            AssetDatabase.AddObjectToAsset(f.atlasTexture, f);
            AssetDatabase.AddObjectToAsset(f.material, f);
            EditorUtility.SetDirty(f);
            return f;
        }
        static Sprite Panel(string id, int radius, bool gold)
        {
            const int d = 96;
            var t = new Texture2D(d, d, TextureFormat.RGBA32, false) { name = id,
                                                                       wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < d; y++)
                for (int x = 0; x < d; x++)
                {
                    float dx = Mathf.Max(0, Math.Abs(x - 47.5f) - 47.5f + radius);
                    float dy = Mathf.Max(0, Math.Abs(y - 47.5f) - 47.5f + radius);
                    float inset = radius - Mathf.Sqrt(dx * dx + dy * dy);
                    var color = gold ? Color.Lerp(new Color32(218, 141, 54, 255),
                                                  new Color32(255, 235, 166, 255), y / 95f)
                                     : Color.white;
                    if (gold && inset < 5)
                        color = inset < 2 ? new Color32(114, 65, 21, 255) : new Color32(255, 226, 137, 255);
                    color.a = Mathf.Clamp01(inset + .5f);
                    t.SetPixel(x, y, color);
                }
            t.Apply();
            var sprite = Sprite.Create(t, new Rect(0, 0, d, d), Vector2.one * .5f, 100, 0,
                                       SpriteMeshType.FullRect, Vector4.one * (radius + 1));
            sprite.name = id;
            AssetDatabase.CreateAsset(t, Root + "Art/Materials/" + id + ".asset");
            AssetDatabase.AddObjectToAsset(sprite, t);
            return sprite;
        }
        public static void Generate()
        {
            if (File.Exists(Config))
                throw new InvalidOperationException("The authored catalog already exists.");
            foreach (var dir in new[] { "Data/Cards", "Data/Spreads", "Art/Materials" })
                Directory.CreateDirectory(Root + dir);
            AssetDatabase.Refresh();
            var seed = JsonUtility.FromJson<Seed>(File.ReadAllText(Root + "Data/Seed.json"));
            var rules = Create<GameRules>("Rules");
            var motion = Create<MotionProfile>("Motion");
            var lang = Create<Lexicon>("LanguageAndIntent");
            lang.texts = seed.texts;
            var style = Create<TableStyle>("Style");
            style.print = Material("Print");
            style.metal = Material("Metal");
            style.backdrop = Material("Backdrop");
            style.orb = Material("Crystal");
            style.shadow = Material("Shadow");
            style.back = Art<Texture2D>("Anime/back.png");
            style.table = Art<Texture2D>("Anime/table.png");
            style.tableTall = Art<Texture2D>("Anime/tableTall.png");
            style.tent = Art<Texture2D>("Anime/tent.png");
            style.portrait = Art<Texture2D>("Anime/portrait.png");
            style.body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            style.persian = FontAsset("vazir", style.body);
            style.heading = FontAsset("amiri", style.persian);
            style.panel = Panel("Panel", 21, false);
            style.pill = Panel("Pill", 35, false);
            style.gold = Panel("Gold", 16, true);
            var sounds = Create<SoundPalette>("Sound");
            AudioClip Sound(string name) => Art<AudioClip>("Audio/" + name + ".wav");
            sounds.tap = Sound("Tap");
            sounds.shuffle = Sound("Shuffle");
            sounds.deal = Sound("Deal");
            sounds.reveal = Sound("Reveal");
            sounds.ambience = Sound("Night");
            var cards = seed.cards
                            .Select(c =>
                                    {
                                        var item = Create<CardDefinition>($"Cards/{c.id:D2} {c.name.en}");
                                        item.data = c;
                                        item.face = Art<Texture2D>($"Cards/{c.id:D2}.png");
                                        EditorUtility.SetDirty(item);
                                        return item;
                                    })
                            .ToArray();
            var spreads = seed.spreads
                              .Select(c =>
                                      {
                                          var item = Create<SpreadDefinition>("Spreads/" + c.id);
                                          item.data = c;
                                          EditorUtility.SetDirty(item);
                                          return item;
                                      })
                              .ToArray();
            var config = Create<TarotSettings>("TarotSettings");
            config.rules = rules;
            config.motion = motion;
            config.style = style;
            config.audio = sounds;
            config.language = lang;
            config.cards = cards;
            config.spreads = spreads;
            foreach (var asset in new UnityEngine.Object[] { style, sounds, lang, config })
                EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log(
                $"TAROT_AUTHORING {config.CreateCatalog().Cards.Count} faces, {spreads.Length} layouts");
        }
    }
}
