using UnityEngine;
using System.Linq;
using Tarot.Core;
namespace Tarot.Game
{
    [CreateAssetMenu(menuName = "Tarot/Settings")]
    public sealed class TarotSettings : ScriptableObject
    {
        public CardDefinition[] cards;
        public SpreadDefinition[] spreads;
        public GameRules rules;
        public Lexicon language;
        public TextAsset synthesis;
        public TableStyle style;
        public SoundPalette audio;
        public MotionProfile motion;
        public Catalog CreateCatalog() => new Catalog(cards.Select(c => c.data).ToArray(),
                                                      spreads.Select(s => s.data).ToArray());
    }
}
