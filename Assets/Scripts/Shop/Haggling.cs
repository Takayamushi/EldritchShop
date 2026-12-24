using System;
using UnityEngine;

namespace EldritchShop.Shop
{
    public enum HagglingAnswer
    {
        Agreed,

        /// <summary>The price was too much. It cost patience, and the customer may have raised the offer.</summary>
        Refused,

        /// <summary>
        /// The customer would have paid it, but never takes the first price. It costs patience like a price that is
        /// too much.
        /// </summary>
        RefusedFirstPrice,

        /// <summary>The price was too much, and the customer has had enough.</summary>
        OutOfPatience
    }

    /// <summary>
    /// The rules of haggling with one customer during one visit. Patience is shared by all curios of the visit.
    /// </summary>
    public sealed class Haggling
    {
        private readonly HagglingData data;
        private readonly HagglingStyleValues style;
        private readonly float limitPercent;
        private bool hasAsked;

        /// <param name="customerStyle">How the customer haggles.</param>
        /// <param name="generosity">From 0 to 1: where the most the customer pays lies between the lowest and the highest limit.</param>
        public Haggling(HagglingData data, HagglingStyle customerStyle, float generosity)
        {
            this.data = data;
            style = data.For(customerStyle);
            limitPercent = Mathf.Lerp(style.LowestLimitPercent, style.HighestLimitPercent, generosity);
            Patience = style.Patience;
        }

        /// <summary>The curio that is haggled over. Null until the first one.</summary>
        public CurioItem Curio { get; private set; }

        /// <summary>What the customer would pay right now.</summary>
        public int Offer { get; private set; }

        /// <summary>The most the player can ask for: the price on the shelf, and then less than what was refused.</summary>
        public int HighestAsk { get; private set; }

        public int Patience { get; private set; }

        public int MostPatience => style.Patience;

        /// <summary>False when the customer already offers all that the player could ask for.</summary>
        public bool CanAsk => HighestAsk > Offer;

        private int Limit => HagglingData.PartOf(Curio.Data.BasePrice, limitPercent);

        /// <summary>Begins to haggle over a curio, or goes on where it stopped if it is still the same one.</summary>
        public void Begin(CurioItem curio)
        {
            if (curio == Curio)
                return;

            Curio = curio;
            HighestAsk = curio.Price;
            // Nobody offers more than the price on the shelf.
            Offer = Math.Min(curio.Price, HagglingData.PartOf(curio.Data.BasePrice, style.FirstOfferPercent));
        }

        public HagglingAnswer Ask(int price)
        {
            if (Curio == null || Patience == 0)
                throw new InvalidOperationException("Nobody is haggling.");
            if (price <= Offer || price > HighestAsk)
                throw new ArgumentOutOfRangeException(nameof(price));
            bool isFair = price <= Limit;
            bool isRefusedAsFirst = isFair && !hasAsked && style.RefusesFirstPrice;
            hasAsked = true;
            if (isFair && !isRefusedAsFirst)
                return HagglingAnswer.Agreed;

            bool isFarTooMuch = !isFair && price * 100 > Curio.Data.BasePrice * data.FarTooMuchPercent;
            Patience = Math.Max(0, Patience - (isFarTooMuch ? data.FarTooMuchCost : data.TooMuchCost));
            if (Patience == 0)
                return HagglingAnswer.OutOfPatience;

            HighestAsk = price - 1;
            // The new offer stays below the refused price, which a first price can do without being too much.
            Offer = Math.Min(price - 1, Offer + Mathf.CeilToInt((Limit - Offer) * style.RaisePercent / 100f));
            return isRefusedAsFirst ? HagglingAnswer.RefusedFirstPrice : HagglingAnswer.Refused;
        }
    }
}
