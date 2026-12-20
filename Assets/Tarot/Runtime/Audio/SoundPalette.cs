using UnityEngine;
namespace Tarot.Game
{
    [CreateAssetMenu(menuName = "Tarot/Sound palette")]
    public sealed class SoundPalette : ScriptableObject
    {
        [Range(0, 1)]
        public float volume = .38f;
        public AudioClip deal, reveal, shuffle, tap, ambience;
    }
}
