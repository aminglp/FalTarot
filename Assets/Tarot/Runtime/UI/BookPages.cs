using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Tarot.Core;

namespace Tarot.Game
{
    public sealed class BookPages
    {
        readonly ReadingFlow flow;
        readonly Language l;
        readonly Dictionary<int, Texture> art;
        public BookPages(ReadingFlow flow, TarotSettings config)
        {
            this.flow = flow;
            l = flow.L;
            art = config.cards.ToDictionary(c => c.data.id, c => (Texture)c.face);
        }
        public void Library(ScrollPanel p)
        {
            p.Input(flow.Query, l["search"], 64, text => flow.Query = text);
            p.Action("Search", l["search"], flow.Search);
            var results = flow.Data.Cards
                              .Where(c => c.name.en.IndexOf(flow.Query.Trim(),
                                                            StringComparison.OrdinalIgnoreCase) >= 0 ||
                                          c.name.fa.Contains(flow.Query.Trim()))
                              .ToList();
            int size = flow.Rules.libraryPageSize;
            int page = Mathf.Clamp(flow.LibraryPage, 0, Math.Max(0, (results.Count - 1) / size));
            if (page > 0) p.Action("PrevBatch", l["less"], () => flow.Browse(-1));
            if (results.Count == 0) p.Paragraph(l["noMatch"]);
            foreach (var c in results.Skip(page * size).Take(size))
            {
                p.Card(art[c.id], false, l.Of(c.name), l.Direction(false) + "  ·  " + l.Of(c.upright.theme) +
                    "\n" + l.Direction(true) + "  ·  " + l.Of(c.reversed.theme));
                p.Action("Inspect" + c.id, l["cardMeaning"], () => flow.Inspect(c.id));
                p.Line();
            }
            if ((page + 1) * size < results.Count) p.Action("NextBatch", l["more"], () => flow.Browse(1));
        }
        public void Entry(ScrollPanel p)
        {
            var c = flow.Data.Card(flow.CardId);
            p.Card(art[c.id], false, l.Of(c.name), l.Of(c.symbol));
            foreach (bool reversed in new[] { false, true })
            {
                var m = c.Side(reversed);
                p.Line();
                p.Paragraph(l.Direction(reversed) + "  ·  " + l.Of(m.theme), true);
                p.Paragraph(l.Of(m.insight));
                p.Paragraph(l["try"], true);
                p.Paragraph(l.Of(m.step));
                p.Paragraph(l["personalQuestion"], true);
                p.Paragraph(l.Of(m.question));
            }
        }
        public void History(ScrollPanel p)
        {
            p.Paragraph(l[flow.Journal.Items.Count == 0 ? "noHistory" : "journal"]);
            foreach (var item in flow.Journal.Items)
            {
                p.Line();
                p.Paragraph(l.Of(flow.Data.Spread(item.spread).name), true);
                if (DateTime.TryParse(item.date, out var date))
                    p.Paragraph(date.ToLocalTime().ToString("yyyy-MM-dd  HH:mm"));
                p.Paragraph(item.question);
                p.Action("OpenSaved", l["result"], () => flow.Read(item, true), true);
                p.Action("Delete", l["delete"], () => flow.Confirm(item));
            }
        }
        public float Result(ScrollPanel p)
        {
            float target = -1;
            var r = flow.Report;
            p.Paragraph(flow.Notice, true);
            p.Paragraph(flow.Opened.question);
            if (flow.Pending)
            {
                p.Paragraph(l["thinking"], true);
                p.Paragraph(l["thinkingInfo"]);
                foreach (var row in r.Rows) p.Paragraph(row.Title);
                p.Action("Quick", l["quick"], flow.Quick, true);
                return target;
            }
            if (flow.Synthesized)
            {
                p.Paragraph(l["synthesis"] + "   ·   " + r.Title, true);
                p.Paragraph(r.Answer);
            }
            else
            {
                if (flow.Unavailable) p.Paragraph(l["offlineFallback"]);
                p.Paragraph(r.Title, true);
                var main = r.Focus;
                p.Card(art[main.Pick.id], main.Pick.reversed, main.Title, r.Answer);
                p.Action("Retry", l["retry"], flow.Retry);
            }
            p.Paragraph(r.NextLabel, true);
            p.Paragraph(r.Next);
            p.Action("ShowDetails", l[flow.ShowDetails ? "hideDetails" : "showDetails"], flow.ToggleDetails);
            if (flow.ShowDetails)
            {
                for (int i = 0; i < r.Rows.Count; i++)
                {
                    p.Line();
                    if (i == flow.ScrollTo) target = p.Y;
                    var row = r.Rows[i];
                    bool included = r.AlreadyShown(row);
                    p.Card(art[row.Pick.id], row.Pick.reversed, row.Title, included ? row.Question : row.Body);
                    if (!included) p.Paragraph(row.Question);
                }
                p.Line();
            }
            if (!flow.FromHistory) p.Action("Save", l["save"], flow.Save, true);
            p.Action("Export", l["download"], flow.Export);
            p.Action("Reset", l["reset"], flow.Reset, true);
            p.Paragraph(l["shortCaution"]);
            return target;
        }
    }
}
