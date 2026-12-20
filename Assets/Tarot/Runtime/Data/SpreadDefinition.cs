using UnityEngine;
using Tarot.Core;
namespace Tarot.Game
{
    [CreateAssetMenu(menuName = "Tarot/Spread")]
    public sealed class SpreadDefinition : ScriptableObject
    {
        public SpreadData data;
    }
}
