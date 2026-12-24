using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>How the customers of one <see cref="HagglingStyle"/> haggle.</summary>
    [Serializable]
    public sealed class HagglingStyleValues
    {
        [Header("Offers, in percent of the curio's base price")]
        [Tooltip("What a customer offers at first.")]
        [SerializeField, Min(1)] private int firstOfferPercent;
        [Tooltip("The most a customer pays lies between these two. It is drawn anew for each visit, and never shown.")]
        [SerializeField, Min(1)] private int lowestLimitPercent;
        [SerializeField, Min(1)] private int highestLimitPercent;
        [Tooltip("How far a customer comes towards the most they would pay after a price they refused, in percent of the way.")]
        [SerializeField, Range(0, 100)] private int raisePercent;

        [Header("Patience")]
        [Tooltip("The points of patience a customer comes in with. The customer leaves when none are left.")]
        [SerializeField, Range(1, 6)] private int patience;
        [Tooltip("The customer refuses the first price of a visit even if they would pay it, so that they feel they "
            + "won the deal. It costs as much patience as a price that is too much.")]
        [SerializeField] private bool refusesFirstPrice;

        public HagglingStyleValues(int firstOfferPercent, int lowestLimitPercent, int highestLimitPercent,
            int raisePercent, int patience, bool refusesFirstPrice)
        {
            this.firstOfferPercent = firstOfferPercent;
            this.lowestLimitPercent = lowestLimitPercent;
            this.highestLimitPercent = highestLimitPercent;
            this.raisePercent = raisePercent;
            this.patience = patience;
            this.refusesFirstPrice = refusesFirstPrice;
        }

        public int FirstOfferPercent => firstOfferPercent;
        public int LowestLimitPercent => lowestLimitPercent;
        public int HighestLimitPercent => highestLimitPercent;
        public int RaisePercent => raisePercent;
        public int Patience => patience;
        public bool RefusesFirstPrice => refusesFirstPrice;

        internal string FindProblem()
        {
            if (lowestLimitPercent > highestLimitPercent)
                return "The lowest limit is above the highest limit.";
            return firstOfferPercent > lowestLimitPercent
                ? "The first offer is above the lowest limit, so a customer could offer more than they would pay."
                : string.Empty;
        }
    }

    [CreateAssetMenu(menuName = "Eldritch Shop/Haggling", fileName = "Haggling")]
    public sealed class HagglingData : GameData
    {
        [Header("By the haggling style of a customer")]
        [SerializeField] private HagglingStyleValues easy = new HagglingStyleValues(85, 110, 130, 50, 5, false);
        [SerializeField] private HagglingStyleValues medium = new HagglingStyleValues(65, 100, 120, 25, 3, true);
        [SerializeField] private HagglingStyleValues hard = new HagglingStyleValues(60, 100, 110, 20, 2, true);

        [Header("For every customer, in percent of the curio's base price and points of patience")]
        [Tooltip("A price above this many percent of the base price is far too much.")]
        [SerializeField, Min(1)] private int farTooMuchPercent = 150;
        [Tooltip("The points a price that is too much costs.")]
        [SerializeField, Min(0)] private int tooMuchCost = 1;
        [Tooltip("The points a price that is far too much costs.")]
        [SerializeField, Min(0)] private int farTooMuchCost = 2;

        public int FarTooMuchPercent => farTooMuchPercent;
        public int TooMuchCost => tooMuchCost;
        public int FarTooMuchCost => farTooMuchCost;

        public HagglingStyleValues For(HagglingStyle style)
        {
            switch (style)
            {
                case HagglingStyle.Easy:
                    return easy;
                case HagglingStyle.Medium:
                    return medium;
                case HagglingStyle.Hard:
                    return hard;
                default:
                    throw new ArgumentOutOfRangeException(nameof(style));
            }
        }

        public override string Summary
        {
            get
            {
                if (FindProblem() != string.Empty)
                    return string.Empty;

                const int example = 20;
                return $"For a curio worth {example} coins:\n" + string.Join("\n", Styles.Select(style =>
                {
                    HagglingStyleValues values = For(style);
                    return $"{style}: offers {PartOf(example, values.FirstOfferPercent)} first and pays at most "
                        + $"{PartOf(example, values.LowestLimitPercent)} to {PartOf(example, values.HighestLimitPercent)}.";
                }));
            }
        }

        private static IEnumerable<HagglingStyle> Styles => (HagglingStyle[])Enum.GetValues(typeof(HagglingStyle));

        public override string FindProblem()
        {
            foreach (HagglingStyle style in Styles)
            {
                string problem = For(style).FindProblem();
                if (problem != string.Empty)
                    return $"{style}: {problem}";
            }

            return string.Empty;
        }

        /// <summary>A part of a price in whole coins. At least one.</summary>
        public static int PartOf(int price, float percent) => Mathf.Max(1, Mathf.RoundToInt(price * percent / 100f));
    }
}
