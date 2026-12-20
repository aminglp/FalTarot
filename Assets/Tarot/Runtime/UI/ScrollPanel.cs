using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Tarot.Game
{
    public sealed class ScrollPanel : IMotionSink
    {
        readonly Widgets ui;
        readonly CanvasGroup group;
        readonly RectTransform content;
        readonly ScrollRect scroll;
        public float Width { get; }
        public float Y { get; private set; }
        public float Normalized => scroll.verticalNormalizedPosition;
        public ScrollPanel(Widgets ui, string title, Action close, Action language, IMotionPlayer motion,
                           float fade, bool wide = false)
        {
            this.ui = ui;
            var s = ui.Style;
            var shade = ui.Panel(ui.Root, "Veil", 0, 0, ui.W, ui.H, new Color(.024f, .008f, .061f, .75f));
            group = shade.gameObject.AddComponent<CanvasGroup>();
            float w = Mathf.Min(ui.W - 28, wide ? 880 : 680);
            float h = Mathf.Min(ui.H - 40, wide ? 900 : 748);
            float left = (ui.W - w) * .5f, top = (ui.H - h) * .5f;
            ui.Panel(shade.transform, "Filigree", left - 2, top - 2, w + 4, h + 4,
                     new Color32(184, 130, 67, 255), s.panel);
            var parent = ui.Panel(shade.transform, "Page", left, top, w, h, s.panelTint, s.panel).transform;
            ui.Button(parent, "Back", ui.L["back"], 16, 16, 92, 44, close, false, 18);
            ui.Button(parent, "Locale", ui.L["language"], w - 108, 16, 92, 44, language, false, 19);
            ui.Text(parent, title, 112, 4, w - 224, 64, 30, s.goldInk, true, false, true);
            ui.Panel(parent, "Divider", 28, 74, w - 56, 1, new Color32(195, 151, 87, 135));
            var area = ui.Panel(parent, "Scroll area", 12, 84, w - 24, h - 104, new Color(0, 0, 0, 0));
            area.gameObject.AddComponent<RectMask2D>();
            scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = area.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 38;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            Width = w - 68;
            content = ui.Box(area.transform, "Content", 22, 0, Width, 1);
            scroll.content = content;
            Y = 9;
            motion.Play(this, Track.Panel, fade * .56f);
        }
        public void Sample(Track track, float progress, float arc)
        {
            if (group) group.alpha = progress;
        }
        public void End(float normalized = 1)
        {
            content.sizeDelta = new Vector2(Width, Math.Max(Y + 14, scroll.viewport.rect.height));
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(normalized);
        }
        public void Jump(float y)
        {
            var height = content.rect.height - scroll.viewport.rect.height;
            if (height > 0) scroll.verticalNormalizedPosition = Mathf.Clamp01(1 - y / height);
        }
        public void Paragraph(string text, bool heading = false, float inset = 0)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            float size = heading ? 25 : 21;
            float w = Width - inset;
            var label = ui.Text(content, text, ui.L.Persian ? 0 : inset, Y, w, 30, size,
                                heading ? ui.Style.goldInk : ui.Style.cream, heading, true);
            label.alignment = ui.L.Persian ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            float h = Mathf.Ceil(label.GetPreferredValues(label.text, w, 0).y) + 8;
            label.rectTransform.sizeDelta = new Vector2(w, h);
            Y += h + (heading ? 4 : 12);
        }
        public void Line()
        {
            Y += 6;
            ui.Panel(content, "Rule", 0, Y, Width, 1, new Color32(223, 177, 106, 82));
            Y += 19;
        }
        public void Action(string id, string label, Action callback, bool primary = false)
        {
            float h = primary ? 64 : 53;
            ui.Button(content, id, label, 0, Y, Width, h, callback, primary, primary ? 24 : 21);
            Y += h + 13;
        }
        public void Card(Texture image, bool reverse, string name, string text)
        {
            float top = Y;
            const float size = 146;
            ui.Picture(content, image, ui.L.Persian ? Width - size * ui.Style.aspect : 0, Y, size, reverse);
            float indent = size * ui.Style.aspect + 16;
            Paragraph(name, true, indent);
            Paragraph(text, false, indent);
            Y = Math.Max(Y, top + size + 14);
        }
        public void Input(string value, string placeholder, int limit, Action<string> changed)
        {
            var box =
                ui.Panel(content, "Question", 0, Y, Width, 84, new Color32(13, 7, 28, 246), ui.Style.panel);
            var input = box.gameObject.AddComponent<TMP_InputField>();
            var area = ui.Box(box.transform, "Viewport", 14, 5, Width - 28, 74);
            area.gameObject.AddComponent<RectMask2D>();
            var hint = ui.Text(area, placeholder, 0, 0, Width - 28, 74, 19, new Color32(194, 172, 209, 255),
                               false, true);
            var label = ui.Text(area, "", 0, 0, Width - 28, 74, 21, ui.Style.cream, false, true);
            label.font = ui.Style.persian;
            label.alignment =
                ui.L.Persian ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            input.textViewport = area;
            input.textComponent = label;
            input.placeholder = hint;
            input.lineType = TMP_InputField.LineType.MultiLineNewline;
            input.richText = false;
            input.characterLimit = limit;
            input.text = value;
            input.onValueChanged.AddListener(v => changed(v));
            Y += 102;
        }
    }
}
