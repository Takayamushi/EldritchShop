using System;
using System.Collections.Generic;
using System.Linq;

namespace EldritchShop.Shop
{
    /// <summary>Everything the player owns, shared by the shop and the dream.</summary>
    public sealed class Inventory
    {
        private readonly List<CurioItem> curios = new List<CurioItem>();
        private readonly List<CurioItem> shelved = new List<CurioItem>();
        private readonly HashSet<CurioData> collected = new HashSet<CurioData>();

        /// <summary>All of them, in the order they were found.</summary>
        public IReadOnlyList<CurioItem> Curios => curios;

        /// <summary>The curios on the shelves, in the order they were put there.</summary>
        public IReadOnlyList<CurioItem> Shelved => shelved;

        /// <summary>The curios that are not on a shelf.</summary>
        public IReadOnlyList<CurioItem> Unshelved => curios.Except(shelved).ToList();

        public void Add(CurioItem curio)
        {
            curios.Add(curio);
            collected.Add(curio.Data);
        }

        /// <summary>Puts a curio of the player on a shelf. Only identified curios go there.</summary>
        public void PutOnShelf(CurioItem curio)
        {
            if (!curio.IsIdentified || !curios.Contains(curio) || shelved.Contains(curio))
                throw new InvalidOperationException($"{curio.DisplayName} cannot be put on a shelf.");
            shelved.Add(curio);
        }

        /// <summary>True once the player has ever owned the curio. It stays true after a sale.</summary>
        public bool HasCollected(CurioData curio) => collected.Contains(curio);
    }
}
