using UnityEngine;

namespace EldritchShop.Shop
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Haggling", fileName = "Haggling")]
    public sealed class HagglingData : GameData
    {
        [Header("Offers, in percent of the curio's base price")]
        [Tooltip("What a customer offers at first.")]
        [SerializeField, Min(1)] private int firstOfferPercent = 75;
        [Tooltip("The most a customer pays lies between these two. It is drawn anew for each visit, and never shown.")]
        [SerializeField, Min(1)] private int lowestLimitPercent = 100;
        [SerializeField, Min(1)] private int highestLimitPercent = 130;
        [Tooltip("How far a customer comes towards the most they would pay after a price they refused, in percent of the way.")]
        [SerializeField, Range(0, 100)] private int raisePercent = 33;

        [Header("Patience")]
        [Tooltip("The points of patience a customer comes in with. The customer leaves when none are left.")]
        [SerializeField, Range(1, 6)] private int patience = 4;
        [Tooltip("A price above this many percent of the base price is far too much.")]
        [SerializeField, Min(1)] private int farTooMuchPercent = 150;
        [Tooltip("The points a price that is too much costs.")]
        [SerializeField, Min(0)] private int tooMuchCost = 1;
        [Tooltip("The points a price that is far too much costs.")]
        [SerializeField, Min(0)] private int farTooMuchCost = 2;

        public int FirstOfferPercent => firstOfferPercent;
        public int LowestLimitPercent => lowestLimitPercent;
        public int HighestLimitPercent => highestLimitPercent;
        public int RaisePercent => raisePercent;
        public int Patience => patience;
        public int FarTooMuchPercent => farTooMuchPercent;
        public int TooMuchCost => tooMuchCost;
        public int FarTooMuchCost => farTooMuchCost;

        public override string Summary
        {
            get
            {
                const int example = 20;
                return FindProblem() != string.Empty
                    ? string.Empty
                    : $"For a curio worth {example} coins, a customer first offers {PartOf(example, firstOfferPercent)} "
                        + $"and pays at most {PartOf(example, lowestLimitPercent)} to {PartOf(example, highestLimitPercent)}.";
            }
        }

        public override string FindProblem()
        {
            if (lowestLimitPercent > highestLimitPercent)
                return "The lowest limit is above the highest limit.";
            return firstOfferPercent > lowestLimitPercent
                ? "The first offer is above the lowest limit, so a customer could offer more than they would pay."
                : string.Empty;
        }

        /// <summary>A part of a price in whole coins. At least one.</summary>
        public static int PartOf(int price, float percent) => Mathf.Max(1, Mathf.RoundToInt(price * percent / 100f));
    }
}
