using System;

namespace EldritchShop.Shop
{
    /// <summary>One curio the player owns. It does not tell what it is until it is identified.</summary>
    public sealed class CurioItem
    {
        public const int HighestPrice = 995;

        private const int PriceStep = 5;

        public CurioItem(CurioData data)
        {
            Data = data;
            Price = data.BasePrice;
        }

        public CurioData Data { get; }
        public bool IsIdentified { get; private set; }
        public string DisplayName => IsIdentified ? Data.DisplayName : "Unidentified curio";

        /// <summary>What the player asks for it, in coins. It starts at the base price.</summary>
        public int Price { get; private set; }

        public void Identify() => IsIdentified = true;

        /// <summary>Goes to the next multiple of five coins, so that prices stay round.</summary>
        public void RaisePrice() => Price = Math.Min(HighestPrice, (Price / PriceStep + 1) * PriceStep);

        public void LowerPrice() => Price = Math.Max(PriceStep, (Price - 1) / PriceStep * PriceStep);
    }
}
