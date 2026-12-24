using UnityEngine;

namespace EldritchShop
{
    /// <summary>Values to adjust in the Game Data window (Eldritch Shop > Game Data), saved as a file in Assets/Data.</summary>
    public abstract class GameData : ScriptableObject
    {
        /// <summary>What the values amount to, if that is hard to see from them. Otherwise empty.</summary>
        public virtual string Summary => string.Empty;

        /// <summary>Says what would break the game. Empty when nothing would.</summary>
        public virtual string FindProblem() => string.Empty;
    }
}
