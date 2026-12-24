using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Shop
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Money", fileName = "Money")]
    public sealed class MoneyData : GameData
    {
        [Header("New game")]
        [Tooltip("Enough to identify every curio of the first night.")]
        [SerializeField, Min(0)] private int startingCoins = 15;
        [Tooltip("On the shelves when a new game starts, already identified.")]
        [SerializeField] private CurioData[] startingCurios = Array.Empty<CurioData>();

        [Header("Prices")]
        [Tooltip("Coins to identify one curio.")]
        [SerializeField, Min(1)] private int identificationFee = 5;
        [Tooltip("How many coins a price goes up or down at a time.")]
        [SerializeField, Min(1)] private int priceStep = 5;
        [Tooltip("The most that the player can ask for a curio.")]
        [SerializeField, Min(1)] private int highestPrice = CurioItem.HighestPrice;

        public int StartingCoins => startingCoins;
        public IReadOnlyList<CurioData> StartingCurios => startingCurios;
        public int IdentificationFee => identificationFee;
        public int PriceStep => priceStep;
        public int HighestPrice => highestPrice;

        public override string FindProblem()
        {
            if (Array.Exists(startingCurios, curio => curio == null))
                return "One of the starting curios is empty.";
            if (highestPrice < priceStep)
                return "The highest price is lower than one price step.";
            return startingCurios.Length > Inventory.ShelfCount
                ? $"There are only {Inventory.ShelfCount} shelves for the starting curios."
                : string.Empty;
        }
    }
}
