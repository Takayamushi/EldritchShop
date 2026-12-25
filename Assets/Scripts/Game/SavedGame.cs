using System;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Shop;

namespace EldritchShop.Game
{
    /// <summary>
    /// What a game keeps when it is closed, as it was when a day or a night began.
    /// Maps, key items, knowledge about customers and the progression book do not exist yet.
    /// </summary>
    [Serializable]
    public sealed class SavedGame
    {
        public const int CurrentVersion = 1;

        [Serializable]
        public struct Curio
        {
            public string id;
            public bool isIdentified;
            public int price;
            /// <summary>Counted from 0, or -1 for a curio that is not on a shelf.</summary>
            public int shelf;
        }

        public int version;
        public int day;
        public bool isNight;
        public int coins;
        public List<Curio> curios = new List<Curio>();
        /// <summary>Ids of all curios ever owned, so that the dreams do not hold them again.</summary>
        public List<string> collected = new List<string>();

        public static SavedGame Capture(DayNightCycle cycle, Wallet wallet, Inventory storage, CurioCatalog catalog)
        {
            string IdOf(CurioData data) => catalog.IdOf(data)
                ?? throw new InvalidOperationException($"{data.DisplayName} is missing from the curio catalog.");

            return new SavedGame
            {
                version = CurrentVersion,
                day = cycle.DayNumber,
                isNight = cycle.IsNight,
                coins = wallet.Coins,
                curios = storage.Curios.Select(item => new Curio
                {
                    id = IdOf(item.Data),
                    isIdentified = item.IsIdentified,
                    price = item.Price,
                    shelf = storage.ShelfOf(item)
                }).ToList(),
                collected = storage.Collected.Select(IdOf).ToList()
            };
        }

        /// <summary>Whether this game can be taken up again with the curios that the game has now.</summary>
        public bool Fits(CurioCatalog catalog)
        {
            if (version != CurrentVersion || day < 1 || coins < 0 || curios == null || collected == null)
                return false;

            var shelves = curios.Where(curio => curio.shelf != -1).Select(curio => curio.shelf).ToList();
            return shelves.All(shelf => shelf >= 0 && shelf < Inventory.ShelfCount)
                && shelves.Distinct().Count() == shelves.Count
                && curios.All(curio => catalog.Find(curio.id) != null)
                && collected.All(id => catalog.Find(id) != null);
        }

        /// <summary>Replaces what the player has with what was saved. Check <see cref="Fits"/> first.</summary>
        /// <param name="createItem">Makes an unidentified curio at its base price.</param>
        public void Restore(Wallet wallet, Inventory storage, CurioCatalog catalog, Func<CurioData, CurioItem> createItem)
        {
            var items = new List<CurioItem>();
            var shelves = new CurioItem[Inventory.ShelfCount];
            foreach (Curio saved in curios)
            {
                CurioItem item = createItem(catalog.Find(saved.id));
                item.Restore(saved.isIdentified, saved.price);
                items.Add(item);
                if (saved.shelf >= 0)
                    shelves[saved.shelf] = item;
            }

            storage.Restore(items, shelves, collected.Select(catalog.Find));
            wallet.Restore(coins);
        }
    }
}
