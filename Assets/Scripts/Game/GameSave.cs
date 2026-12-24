using System;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Shop;

namespace EldritchShop.Game
{
    /// <summary>One curio of the player, as a saved game has it.</summary>
    [Serializable]
    public sealed class SavedCurio
    {
        /// <summary>The name of the curio's asset, which finds it in <see cref="MoneyData.AllCurios"/>.</summary>
        public string curio;
        public bool identified;
        public int price;
        /// <summary>The shelf it stands on, or -1 when it is not on one.</summary>
        public int shelf = -1;
    }

    /// <summary>
    /// What a saved game keeps: the morning of a day, with the coins and the curios of the player.
    /// The customers of a day come the same way every time, so they are not kept.
    /// </summary>
    [Serializable]
    public sealed class GameSave
    {
        public int day;
        public int coins;
        public SavedCurio[] curios = Array.Empty<SavedCurio>();
        /// <summary>The names of the curios the player has ever owned, including those sold.</summary>
        public string[] collected = Array.Empty<string>();

        /// <summary>Takes what the player has now. Call this in the morning, when the shop is not in use.</summary>
        /// <param name="catalog">Every curio that the player can own, which tells which ones were collected.</param>
        public static GameSave Capture(int day, int coins, Inventory storage, IEnumerable<CurioData> catalog)
        {
            var curios = storage.Curios.Select(item => new SavedCurio
            {
                curio = item.Data.name,
                identified = item.IsIdentified,
                price = item.Price,
                shelf = ShelfOf(storage, item)
            });
            return new GameSave
            {
                day = day,
                coins = coins,
                curios = curios.ToArray(),
                collected = catalog.Where(storage.HasCollected).Select(curio => curio.name).ToArray()
            };
        }

        private static int ShelfOf(Inventory storage, CurioItem item)
        {
            for (int shelf = 0; shelf < Inventory.ShelfCount; shelf++)
            {
                if (storage.Shelves[shelf] == item)
                    return shelf;
            }

            return -1;
        }
    }
}
