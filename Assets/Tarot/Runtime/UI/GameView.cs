using UnityEngine;
using Tarot.Core;

namespace Tarot.Game
{
    public sealed class GameView : IMotionSink
    {
        readonly Canvas canvas;
        readonly ReadingFlow flow;
        readonly TarotSettings settings;
        readonly IMotionPlayer animator;
        readonly TableHud hud;
        readonly BookPages book;
        CanvasGroup introduction;
        public void Sample(Track track, float progress, float arc)
        {
            if (introduction) introduction.alpha = progress;
        }
        Widgets ui;
        ScrollPanel panel;
        public GameView(Canvas canvas, ReadingFlow flow, TarotSettings settings, IMotionPlayer player)
        {
            this.canvas = canvas;
            this.flow = flow;
            this.settings = settings;
            animator = player;
            hud = new TableHud(flow);
            book = new BookPages(flow, settings);
        }
        public void SuspendInput()
        {
            // The overlay catches pointer events, but a focused button can still receive Submit.
            if (!ui.Root.TryGetComponent<CanvasGroup>(out var group))
                group = ui.Root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
        }
        public void Draw(Pose[] poses, bool entering = false)
        {
            animator.Cancel(this);
            if (panel != null) animator.Cancel(panel);
            ui?.Clear();
            panel = null;
            var l = flow.L;
            ui = new Widgets(canvas, settings.style, l);
            hud.Draw(ui, poses);
            if (flow.Current == Page.Table)
            {
                if (entering)
                {
                    introduction = ui.Root.gameObject.AddComponent<CanvasGroup>();
                    var m = settings.motion;
                    float delay = flow.Session.Phase == Phase.Cut
                        ? m.brighten * .4f + (flow.Session.Packets - 1) * m.pileInterval + m.shuffle
                        : m.brighten * .32f + m.boardDuration + m.deal * .45f;
                    animator.Play(this, Track.Panel, m.fade, delay);
                }
                return;
            }
            var layout = flow.Session.Layout;
            float target = -1;
            void Open(string title, bool wide = false) => panel = new ScrollPanel(
                ui, title, flow.Back, flow.ChangeLanguage, animator, settings.motion.fade, wide);
            string Toggle(string id, bool yes) => l[id] + "   ·   " + l[yes ? "on" : "off"];
            switch (flow.Current)
            {
            case Page.Spreads:
                Open(l["choose"], true);
                foreach (var s in flow.Data.Spreads)
                {
                    panel.Action("Select-" + s.id, l.Of(s.name) + "    ·    " + l.Number(s.positions.Length),
                                 () => flow.Select(s.id), layout == s);
                    panel.Paragraph(l.Of(s.description));
                }
                break;
            case Page.Intent:
                Open(l.Of(layout.name));
                panel.Paragraph(l.Of(layout.description), true);
                panel.Paragraph(l["intention"] + "  (" + l["optional"] + ")");
                panel.Input(flow.Question, l[layout.inputHint], settings.rules.questionLimit,
                            v => flow.Question = v);
                panel.Action("Reverse", Toggle("reversals", flow.Reversals), flow.ToggleReverse);
                panel.Action("Major", Toggle("majors", flow.Majors), flow.ToggleMajor);
                panel.Paragraph(l["privacy"]);
                panel.Action("Begin", l["begin"], flow.Begin, true);
                break;
            case Page.Report:
                Open(l.Of(flow.Data.Spread(flow.Opened.spread).name), true);
                target = book.Result(panel);
                break;
            case Page.History:
                Open(l["history"]);
                book.History(panel);
                break;
            case Page.Library:
                Open(l["book"], true);
                book.Library(panel);
                break;
            case Page.Card:
                Open(l["book"]);
                book.Entry(panel);
                break;
            case Page.Guide:
                Open(l["guide"], true);
                foreach (var line in settings.language.texts.guide)
                {
                    var parts = l.Of(line).Split('\n');
                    panel.Paragraph(parts[0], true);
                    for (int i = 1; i < parts.Length; i++)
                        panel.Paragraph(parts[i]);
                    panel.Line();
                }
                break;
            case Page.Leave:
                Open(l["leave"]);
                panel.Paragraph(l["lose"]);
                panel.Action("Resume", l["resume"], flow.Back, true);
                panel.Action("QuitReading", l["home"], flow.Reset);
                break;
            case Page.ConfirmDelete:
                Open(l["delete"]);
                panel.Paragraph(l["confirm"]);
                panel.Paragraph(flow.Notice);
                panel.Action("Remove", l["confirmDelete"], flow.Remove);
                panel.Action("Cancel", l["back"], flow.Back, true);
                break;
            }
            panel.End();
            if (target >= 0) panel.Jump(target);
        }
    }
}
