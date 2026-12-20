using UnityEngine;
using Tarot.Core;
namespace Tarot.Game
{
    [CreateAssetMenu(menuName = "Tarot/Card")]
    public sealed class CardDefinition : ScriptableObject
    {
        public CardData data;
        public Texture2D face;
    }
}
