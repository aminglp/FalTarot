using System;
using System.Collections.Generic;
using System.Linq;

namespace Tarot.Core
{
    [Serializable]
    public struct Pick
    {
        public int id;
        public bool reversed;
        public Pick(int card, bool inverse)
        {
            id = card;
            reversed = inverse;
        }
    }
    public interface IRandomIndex
    {
        int Below(int limit);
    }

    // One random permutation, then an ordered physical pile. Draws never call the RNG.
    public sealed class DrawPile
    {
        readonly List<Pick> cards;
        public IReadOnlyList<Pick> Cards { get; }
        public int Count => cards.Count;

        public DrawPile(IEnumerable<int> ids, bool reversals, IRandomIndex rng)
        {
            cards = ids.Select(id => new Pick(id, reversals && rng.Below(2) == 1)).ToList();
            if (Count == 0 || cards.Select(p => p.id).Distinct().Count() != Count)
                throw new ArgumentException("Empty deck or duplicate ID");
            for (int i = Count - 1; i > 0; i--)
            {
                int j = rng.Below(i + 1);
                var swap = cards[i];
                cards[i] = cards[j];
                cards[j] = swap;
            }
            Cards = cards.AsReadOnly();
        }

        public void Cut(int packet, int packets)
        {
            if (packets < 1 || packets > Count || packet < 0 || packet >= packets)
                throw new ArgumentOutOfRangeException(nameof(packet));
            int start = Count * packet / packets;
            cards.AddRange(cards.GetRange(0, start));
            cards.RemoveRange(0, start);
        }

        public Pick Take(int index)
        {
            var pick = cards[index];
            cards.RemoveAt(index);
            return pick;
        }
    }
}
