using System;
using System.Linq;
using System.Collections.Generic;

namespace Tarot.Core
{
    public enum Phase
    {
        Home,
        Cut,
        Pick,
        Reveal,
        Complete
    }
    [Serializable]
    public sealed class Reading
    {
        public string question, spread, key, date;
        public Pick[] picks;
        public Synthesis persianAnswer, englishAnswer;
    }

    public sealed class ReadingSession
    {
        readonly Catalog catalog;
        readonly IRandomIndex random;
        readonly List<Pick> drawn = new List<Pick>();
        readonly int majorSuit;
        int[] source;
        bool reversals;
        public int Packets { get; }
        public Phase Phase { get; private set; }
        public SpreadData Layout { get; private set; }
        public string Question { get; private set; } = "";
        public int Revealed { get; private set; }
        public IReadOnlyList<Pick> Drawn { get; }
        public IReadOnlyList<Pick> Remaining => pile.Cards;
        public Reading Result { get; private set; }
        DrawPile pile;

        public ReadingSession(Catalog data, IRandomIndex random, int packets, int majorSuit)
        {
            catalog = data;
            this.random = random;
            Packets = packets;
            this.majorSuit = majorSuit;
            Drawn = drawn.AsReadOnly();
            Layout = data.Spreads[0];
        }
        public void Select(string id)
        {
            Require(Phase.Home);
            Layout = catalog.Spread(id);
        }
        public void Begin(string question, bool majorOnly, bool reverse)
        {
            Require(Phase.Home);
            source = catalog.Cards.Where(c => !majorOnly || c.suit == majorSuit).Select(c => c.id).ToArray();
            if (source.Length < Math.Max(Packets, Layout.positions.Length) || Packets <= 0)
                throw new InvalidOperationException("Insufficient cards for spread or cut");
            Question = question?.Trim() ?? "";
            reversals = reverse;
            Phase = Phase.Cut;
            Shuffle();
        }
        public void Shuffle()
        {
            Require(Phase.Cut);
            pile = new DrawPile(source, reversals, random);
        }
        public void Cut(int packet)
        {
            Require(Phase.Cut);
            pile.Cut(packet, Packets);
            Phase = Phase.Pick;
        }
        public void Draw(int index)
        {
            Require(Phase.Pick);
            drawn.Add(pile.Take(index));
            if (drawn.Count == Layout.positions.Length) Phase = Phase.Reveal;
        }
        public void Fill()
        {
            Require(Phase.Pick);
            while (Phase == Phase.Pick)
                Draw(0);
        }
        public void Reveal(bool all)
        {
            Require(Phase.Reveal);
            Revealed = all ? drawn.Count : Revealed + 1;
            if (Revealed != drawn.Count) return;
            Result = new Reading { question = Question, spread = Layout.id, picks = drawn.ToArray(),
                                   key = Guid.NewGuid().ToString("N"), date = DateTime.UtcNow.ToString("o") };
            Phase = Phase.Complete;
        }
        public void Reset()
        {
            drawn.Clear();
            Revealed = 0;
            pile = null;
            source = null;
            Question = "";
            Result = null;
            Phase = Phase.Home;
        }
        void Require(Phase expected)
        {
            if (Phase != expected) throw new InvalidOperationException($"Expected {expected}, found {Phase}");
        }
    }
}
