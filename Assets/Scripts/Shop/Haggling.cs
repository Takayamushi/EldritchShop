using System;
using UnityEngine;

namespace EldritchShop.Shop
{
    public enum HagglingAnswer
    {
        Agreed,

        /// <summary>The price was fair, but the customer wants to feel they won. It costs patience, and the offer stays.</summary>
        Hesitated,

        /// <summary>The price was too much. It cost patience, and the customer may have raised the offer.</summary>
        Refused,

        /// <summary>The price was too much, and the customer has had enough.</summary>
        OutOfPatience
    }

    /// <summary>
    /// The rules of haggling with one customer during one visit. Patience is shared by all curios of the visit.
    /// A hard customer hesitates over the first price, even when it is fair.
    /// </summary>
    public sealed class Haggling
    {
        private readonly HagglingData data;
        private readonly HagglingStyle style;
        private readonly float limitPercent;
        private bool hasRefused;

        /// <param name="style">How hard the customer is to haggle with. It sets the patience and the first offer.</param>
        /// <param name="generosity">From 0 to 1: where the most the customer pays lies between the lowest and the highest limit.</param>
        public Haggling(HagglingData data, HagglingStyle style, float generosity)
        {
            this.data = data;
            this.style = style;
            limitPercent = Mathf.Lerp(data.LowestLimitPercent, data.HighestLimitPercent, generosity);
            Patience = MostPatience;
        }

        /// <summary>The curio that is haggled over. Null until the first one.</summary>
        public CurioItem Curio { get; private set; }

        /// <summary>What the customer would pay right now.</summary>
        public int Offer { get; private set; }

        /// <summary>The most the player can ask for: the price on the shelf, and then less than what was refused.</summary>
        public int HighestAsk { get; private set; }

        public int Patience { get; private set; }

        public int MostPatience => data.PatienceFor(style);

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
            Offer = Math.Min(curio.Price, HagglingData.PartOf(curio.Data.BasePrice, data.FirstOfferPercentFor(style)));
        }

        public HagglingAnswer Ask(int price)
        {
            if (Curio == null || Patience == 0)
                throw new InvalidOperationException("Nobody is haggling.");
            if (price <= Offer || price > HighestAsk)
                throw new ArgumentOutOfRangeException(nameof(price));

            bool isFair = price <= Limit;
            // A hard customer refuses a fair price once, before the first refusal of the visit has been made.
            bool hesitates = style == HagglingStyle.Hard && !hasRefused;
            if (isFair && !hesitates)
                return HagglingAnswer.Agreed;

            bool isFarTooMuch = !isFair && price * 100 > Curio.Data.BasePrice * data.FarTooMuchPercent;
            int cost = isFarTooMuch ? data.FarTooMuchCost : data.TooMuchCost;
            Patience = Math.Max(0, Patience - cost);
            hasRefused = true;
            if (Patience == 0)
                return HagglingAnswer.OutOfPatience;
            if (isFair)
                return HagglingAnswer.Hesitated;

            HighestAsk = price - 1;
            Offer += Mathf.CeilToInt((Limit - Offer) * data.RaisePercent / 100f);
            return HagglingAnswer.Refused;
        }
    }
}
