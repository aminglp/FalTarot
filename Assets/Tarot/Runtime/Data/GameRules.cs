using UnityEngine;
namespace Tarot.Game
{
    [CreateAssetMenu(menuName = "Tarot/Game rules")]
    public sealed class GameRules : ScriptableObject
    {
        [Min(2)]
        public int packets = 3;
        public int majorSuit = 0;
        public bool allowReversals = true, onlyMajors = false, persianByDefault = false;
        [Min(1)]
        public int maxJournalEntries = 30, questionLimit = 240;
        [Min(1)]
        public int pageSize = 11, portraitPageSize = 7, libraryPageSize = 10;
        public int targetFrameRate = 60;
    }
}
