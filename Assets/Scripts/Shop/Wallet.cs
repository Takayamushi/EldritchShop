using System;

namespace EldritchShop.Shop
{
    /// <summary>The coins of the player.</summary>
    public sealed class Wallet
    {
        public event Action Changed;

        public int Coins { get; private set; }

        public bool CanPay(int amount) => amount <= Coins;

        /// <summary>Takes up the coins of a saved game.</summary>
        public void Restore(int coins)
        {
            if (coins < 0)
                throw new ArgumentOutOfRangeException(nameof(coins));
            Coins = coins;
            Changed?.Invoke();
        }

        public void Earn(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            Coins += amount;
            Changed?.Invoke();
        }

        public void Pay(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            if (!CanPay(amount))
                throw new InvalidOperationException($"{Coins} coins are not enough to pay {amount}.");
            Coins -= amount;
            Changed?.Invoke();
        }
    }
}
