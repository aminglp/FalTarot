using UnityEngine;
using Tarot.Core;
namespace Tarot.Game
{
    [CreateAssetMenu(menuName = "Tarot/Language and intent")]
    public sealed class Lexicon : ScriptableObject
    {
        public TextData texts;
    }
}
