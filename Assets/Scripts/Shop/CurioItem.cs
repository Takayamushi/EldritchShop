using System;

namespace EldritchShop.Shop
{
    /// <summary>One curio the player owns. It does not tell what it is until it is identified.</summary>
    public sealed class CurioItem
    {
        public const int HighestPrice = 995;

        private readonly int priceStep;
        private readonly int highestPrice;

        /// <param name="priceStep">How many coins the price goes up or down at a time.</param>
        public CurioItem(CurioData data, int priceStep = 5, int highestPrice = HighestPrice)
        {
            Data = data;
            this.priceStep = priceStep;
            this.highestPrice = highestPrice;
            Price = data.BasePrice;
        }

        public CurioData Data { get; }
        public bool IsIdentified { get; private set; }
        public string DisplayName => IsIdentified ? Data.DisplayName : "Unidentified curio";

        /// <summary>What the player asks for it, in coins. It starts at the base price.</summary>
        public int Price { get; private set; }

        public void Identify() => IsIdentified = true;

        /// <summary>Takes up what a saved game holds. The price stays within today's highest price.</summary>
        public void Restore(bool isIdentified, int price)
        {
            IsIdentified = isIdentified;
            Price = Math.Max(1, Math.Min(highestPrice, price));
        }

        /// <summary>Goes to the next multiple of the price step, so that prices stay round.</summary>
        public void RaisePrice() => Price = Math.Min(highestPrice, (Price / priceStep + 1) * priceStep);

        public void LowerPrice() => Price = Math.Max(priceStep, (Price - 1) / priceStep * priceStep);
    }
}
