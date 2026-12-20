using UnityEngine;
using Tarot.Core;

namespace Tarot.Game
{
    public sealed class TableHud
    {
        readonly ReadingFlow flow;
        readonly Language l;
        public TableHud(ReadingFlow flow)
        {
            this.flow = flow;
            l = flow.L;
        }
        void Choices(Widgets ui, Pose[] tray)
        {
            var session = flow.Session;
            int index = session.Drawn.Count;
            float w = ui.W, h = ui.H;
            bool narrow = ui.Portrait;
            var bounds = narrow ? ui.Style.selection.portrait : ui.Style.selection.landscape;
            float headerBottom = h * bounds.yMin;
            var title = l["pick"] + "   " + l.Number(index + 1) + "   " + l["of"] + "   " +
                        l.Number(tray.Length);
            ui.Banner(title, narrow ? Mathf.Max(69, headerBottom * .55f) : 46,
                      narrow ? w - 24 : w * .39f, narrow ? 32 : 46, narrow ? 27 : 36);
            string hint = l.Of(session.Layout.positions[index].label) + "   ·   " + l["chooseAny"];
            ui.Banner(hint, narrow ? headerBottom - 23 : headerBottom * .69f, w * .94f, 35,
                      narrow ? 18 : 22, false);

            // The empty spaces show the reading order. Chosen cards fly to the same positions.
            for (int i = index; i < tray.Length; i++)
            {
                var slot = tray[i];
                float height = slot.size * h, width = height * ui.Style.aspect;
                var tint = i == index ? ui.Style.goldInk : new Color(.86f, .59f, .27f, .45f);
                var frame = ui.Panel(ui.Root, "Slot", slot.center.x * w - width / 2,
                                     slot.center.y * h - height / 2, width, height, tint, ui.Style.panel);
                frame.raycastTarget = false;
                ui.Panel(frame.transform, "Inset", 2, 2, width - 4, height - 4,
                         new Color(.07f, .03f, .14f, .94f), ui.Style.panel).raycastTarget = false;
                ui.Text(frame.transform, l.Number(i + 1), 0, 0, width, height,
                        Mathf.Min(width * .46f, 23), tint, true);
            }
            float row = narrow ? h * .933f : h * ui.Style.selection.trayY.x;
            float side = narrow ? 13 : w * .047f;
            float button = narrow ? w * .52f : Mathf.Min(270, w * .225f);
            float bh = narrow ? Mathf.Min(54, h * .092f) : 58;
            ui.Button(ui.Root, "Draw", l[index == 0 ? "auto" : "rest"],
                      w - side - button, row - bh / 2, button, bh, flow.DrawAll, false, narrow ? 18 : 20);
            string count = l.Number(session.Remaining.Count) + " " + l["leftOnTable"];
            ui.Text(ui.Root, count, side, row - bh / 2, narrow ? w * .39f : button, bh,
                    narrow ? 18 : 22, ui.Style.cream, true);
        }

        public void Draw(Widgets ui, Pose[] poses)
        {
            var session = flow.Session;
            var phase = session.Phase;
            bool home = phase == Phase.Home, mobile = ui.Portrait;
            float w = ui.W, h = ui.H, mid = w / 2;
            float nav = mobile ? 9 : 24, side = mobile ? 13 : 30;
            float navWidth = mobile ? 117 : Mathf.Min(174, w * .152f);
            ui.Button(ui.Root, "Language", l["language"], w - side - (mobile ? 85 : 106), nav,
                      mobile ? 85 : 106, 46, flow.ChangeLanguage, false, 19);
            ui.Button(ui.Root, "Sound", l["sound"] + "  " + l[flow.Sound.Enabled ? "on" : "off"],
                      w - side - (mobile ? 202 : 264), nav, mobile ? 111 : 146, 46, flow.ToggleSound, false,
                      18);
            ui.Button(ui.Root, home ? "Library" : "Leave", l[home ? "book" : "back"], side, nav, navWidth, 46,
                      () =>
                      {
                          if (home)
                              flow.Open(Page.Library);
                          else
                              flow.Back();
                      },
                      false, 19);
            ui.Button(ui.Root, home ? "History" : "Help", l[home ? "history" : "guide"], side + navWidth + 7,
                      nav, navWidth, 46, () => flow.Open(home ? Page.History : Page.Guide), false, 18);
            var layout = session.Layout;
            float top = mobile ? Mathf.Max(82, h * .099f) : h * .081f;
            float titleWidth = mobile ? w * .92f : w * .37f;
            void Center(string id, string text, float y, System.Action click, bool primary = true,
                        float width = 327)
            {
                float height = primary ? 68 : 48;
                ui.Button(ui.Root, id, text, mid - width * .5f, y - height / 2, width, height, click, primary,
                          primary ? 27 : 21);
            }
            if (home)
            {
                float ty = mobile ? Mathf.Max(96, h * .121f) : h * .102f;
                ui.Banner(l["title"], ty, titleWidth, mobile ? 91 : 123, mobile ? 60 : 69);
                float lineY = ty + (mobile ? 44 : 48);
                for (int sign = -1; sign <= 1; sign += 2)
                    ui.Panel(ui.Root, "Gold line", mid + (sign < 0 ? -104 : 18), lineY, 86, 1.3f,
                             ui.Style.goldInk)
                        .raycastTarget = false;
                var star = ui.Panel(ui.Root, "Diamond", mid - 6.36f, lineY, 9, 9, ui.Style.goldInk);
                star.raycastTarget = false;
                star.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                float y = h * (mobile ? .757f : .792f);
                float area = mobile ? w - 127 : Mathf.Min(w * .42f, 470);
                ui.Button(ui.Root, "Previous", "‹", mid - area / 2 - 57, y - 21, 49, 49, () => flow.Cycle(-1),
                          false, 35);
                ui.Button(ui.Root, "Next", "›", mid + area / 2 + 8, y - 21, 49, 49, () => flow.Cycle(1),
                          false, 35);
                ui.Button(ui.Root, "Spread", l.Of(layout.name), mid - area / 2, y - 30, area, 50,
                          () => flow.Open(Page.Spreads), false, 31, true);
                ui.Banner(l.Of(layout.description), y + 35, area + 15, 31, 20, false);
                Center("Start", l["start"], h * (mobile ? .867f : .922f), () => flow.Open(Page.Intent));
                float row = h * (mobile ? .959f : .93f) - 23, bw = mobile ? 166 : 194;
                ui.Button(ui.Root, "Spreads", l["spreads"], side, row, bw, 49, () => flow.Open(Page.Spreads));
                ui.Button(ui.Root, "Guide", l["guide"], w - side - bw, row, bw, 49,
                          () => flow.Open(Page.Guide));
                return;
            }
            if (phase == Phase.Pick)
            {
                Choices(ui, poses);
                return;
            }
            if (phase == Phase.Cut)
            {
                ui.Banner(l["cut"], h * .718f, mobile ? w - 20 : w * .6f, 50, mobile ? 32 : 40);
                ui.Banner(l["pileHint"], h * .776f, w * .9f, 38, mobile ? 18 : 22, false);
                Center("Shuffle", l["shuffle"], h * .881f, flow.Reshuffle, false);
                return;
            }
            string title = l.Of(layout.name);
            ui.Banner(title, top, titleWidth, mobile ? 46 : 62, mobile ? 32 : 44);
            int i = session.Revealed;
            string info = phase == Phase.Complete ? l["inspect"]
                                                    : l["card"] + " " + l.Number(i + 1) + " " + l["of"] +
                                                          " " + l.Number(layout.positions.Length) +
                                                          "   ·   " + l.Of(layout.positions[i].label);
            ui.Banner(info, top + (mobile ? 39 : 51), mobile ? w - 22 : w * .64f, 37, 22, false);
            if (poses.Length <= 4 && System.Array.TrueForAll(layout.positions, p => p.y == 0))
                for (int j = 0; j < poses.Length; j++)
                {
                    var p = poses[j];
                    float width = p.size * h * .71f;
                    ui.Text(ui.Root, l.Of(layout.positions[j].label), w * p.center.x - width / 2,
                            h * (p.center.y + p.size * .525f), width, 38, 21, ui.Style.goldInk);
                }
            var last = l[session.Drawn.Count == 1 ? "singleOrder" : "order"];
            if (i > 0)
            {
                var card = session.Drawn[i - 1];
                last = l.Of(layout.positions[i - 1].label) + "   ·   " + l.Of(flow.Data.Card(card.id).name) +
                       "  (" + l.Direction(card.reversed) + ")";
            }
            ui.Banner(last, h * .751f, w * .9f, 45, 21, false);
            if (phase == Phase.Complete)
                Center("Result", l["result"], h * .846f, () => flow.Read(session.Result));
            else
            {
                Center("Flip", l["flip"], h * .844f, () => flow.Reveal(false));
                if (session.Drawn.Count - i > 1)
                    Center("FlipAll", l["flipAll"], h * .936f, () => flow.Reveal(true), false, 213);
            }
        }
    }
}
