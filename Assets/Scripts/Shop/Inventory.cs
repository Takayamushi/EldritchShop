using System.Collections.Generic;

namespace EldritchShop.Shop
{
    /// <summary>Everything the player owns, shared by the shop and the dream.</summary>
    public sealed class Inventory
    {
        private readonly List<CurioItem> curios = new List<CurioItem>();

        /// <summary>In the order they were found.</summary>
        public IReadOnlyList<CurioItem> Curios => curios;

        public void Add(CurioItem curio) => curios.Add(curio);
    }
}
