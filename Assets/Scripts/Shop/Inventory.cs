using System.Collections.Generic;

namespace EldritchShop.Shop
{
    /// <summary>Everything the player owns, shared by the shop and the dream.</summary>
    public sealed class Inventory
    {
        private readonly List<CurioItem> curios = new List<CurioItem>();
        private readonly HashSet<CurioData> collected = new HashSet<CurioData>();

        /// <summary>In the order they were found.</summary>
        public IReadOnlyList<CurioItem> Curios => curios;

        public void Add(CurioItem curio)
        {
            curios.Add(curio);
            collected.Add(curio.Data);
        }

        /// <summary>True once the player has ever owned the curio. It stays true after a sale.</summary>
        public bool HasCollected(CurioData curio) => collected.Contains(curio);
    }
}
