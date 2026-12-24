using System;

namespace EldritchShop.Game
{
    /// <summary>What was sold since the morning.</summary>
    public sealed class DaySales
    {
        public int CuriosSold { get; private set; }

        public int CoinsEarned { get; private set; }

        public void StartDay()
        {
            CuriosSold = 0;
            CoinsEarned = 0;
        }

        /// <summary>Counts one sold curio.</summary>
        public void Add(int price)
        {
            if (price < 0)
                throw new ArgumentOutOfRangeException(nameof(price));
            CuriosSold++;
            CoinsEarned += price;
        }
    }
}
