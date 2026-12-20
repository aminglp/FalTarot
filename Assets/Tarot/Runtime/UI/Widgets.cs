using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RTLTMPro;
using Tarot.Core;

namespace Tarot.Game
{
    // All screen coordinates are logical pixels from the top left.
    public sealed class Widgets
    {
        public readonly TableStyle Style;
        public readonly Language L;
        public readonly RectTransform Root;
        public readonly float W, H;
        public readonly bool Portrait;
        public Widgets(Canvas canvas, TableStyle style, Language language)
        {
            Style = style;
            L = language;
            Portrait = (float)Screen.width / Screen.height < style.mobileRatio;
            canvas.scaleFactor = Portrait ? (float)Screen.width / style.portraitWidth
                                          : (float)Screen.height / style.baseCanvasHeight;
            W = Screen.width / canvas.scaleFactor;
            H = Screen.height / canvas.scaleFactor;
            Root = Box(canvas.transform, "Player interface", 0, 0, W, H);
        }
        public RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.sizeDelta = new Vector2(width, height);
            r.anchoredPosition = new Vector2(x, -y);
            return r;
        }
        public Image Panel(Transform parent, string id, float x, float y, float w, float h, Color tint,
                           Sprite shape = null)
        {
            var im = Box(parent, id, x, y, w, h).gameObject.AddComponent<Image>();
            im.color = tint;
            im.sprite = shape;
            im.type = shape ? Image.Type.Sliced : Image.Type.Simple;
            return im;
        }
        public RTLTextMeshPro Text(Transform parent, string value, float x, float y, float w, float h,
                                   float size, Color color, bool bold = false, bool wrap = false,
                                   bool heading = false)
        {
            var rect = Box(parent, "Label", x, y, w, h);
            var label = rect.gameObject.AddComponent<RTLTextMeshPro>();
            bool rtl =
                L.Persian || System.Text.RegularExpressions.Regex.IsMatch(value ?? "", "[\u0600-\u06ff]");
            label.font = rtl ? (heading ? Style.heading : Style.persian) : Style.body;
            label.richText = false;
            label.raycastTarget = false;
            label.Farsi = true;
            label.PreserveNumbers = false;
            label.color = color;
            label.fontSize = size * Style.textScale;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            if (!wrap)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = Math.Min(size * .56f, 17);
                label.fontSizeMax = size * Style.textScale;
            }
            label.text = value ?? "";
            return label;
        }
        public RTLTextMeshPro Banner(string text, float cy, float width, float height, float size,
                                     bool bold = true)
        {
            var label = Text(Root, text, (W - width) / 2, cy - height / 2, width, height, size,
                             bold ? Style.goldInk : Style.cream, bold, false, bold);
            var shade = label.gameObject.AddComponent<Shadow>();
            shade.effectColor = new Color(.065f, .013f, .096f, .95f);
            shade.effectDistance = new Vector2(1.5f, -3);
            return label;
        }
        public Button Button(Transform parent, string id, string title, float x, float y, float width,
                             float height, Action act, bool primary = false, float size = 21,
                             bool clear = false)
        {
            var p = Panel(parent, id, x, y, width, height,
                          clear     ? Color.clear
                          : primary ? Color.white
                                    : Style.buttonTint,
                          primary ? Style.gold : Style.pill);
            var b = p.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1, .92f, .73f);
            colors.pressedColor = new Color(.77f, .67f, .83f);
            b.colors = colors;
            b.targetGraphic = p;
            b.onClick.AddListener(() => act());
            Text(p.transform, title, 8, 1, width - 16, height - 2, size, primary ? Style.ink : Style.goldInk,
                 true);
            return b;
        }
        public void Picture(Transform parent, Texture image, float x, float y, float height, bool reversed)
        {
            float width = height * Style.aspect;
            var r = Box(parent, "Illustration", x, y, width, height);
            r.pivot = Vector2.one * .5f;
            r.anchoredPosition = new Vector2(x + width / 2, -y - height / 2);
            var pic = r.gameObject.AddComponent<RawImage>();
            pic.texture = image;
            pic.raycastTarget = false;
            if (reversed) r.localRotation = Quaternion.Euler(0, 0, 180);
        }
        public void Clear()
        {
            Root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
