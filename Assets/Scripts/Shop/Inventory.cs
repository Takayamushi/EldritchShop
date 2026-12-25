using System;
using System.Collections.Generic;
using System.Linq;

namespace EldritchShop.Shop
{
    /// <summary>Everything the player owns, shared by the shop and the dream.</summary>
    public sealed class Inventory
    {
        public const int ShelfCount = 6;

        private readonly List<CurioItem> curios = new List<CurioItem>();
        private readonly CurioItem[] shelves = new CurioItem[ShelfCount];
        private readonly HashSet<CurioData> collected = new HashSet<CurioData>();

        /// <summary>Raised after a curio was added or removed, or moved to or from a shelf.</summary>
        public event Action Changed;

        /// <summary>All of them, in the order they were found.</summary>
        public IReadOnlyList<CurioItem> Curios => curios;

        /// <summary>What stands on each shelf. Null for an empty one.</summary>
        public IReadOnlyList<CurioItem> Shelves => shelves;

        /// <summary>The curios on the shelves, which are for sale, in the order of the shelves.</summary>
        public IReadOnlyList<CurioItem> Shelved => shelves.Where(curio => curio != null).ToList();

        /// <summary>The curios that are not on a shelf.</summary>
        public IReadOnlyList<CurioItem> Unshelved => curios.Except(shelves).ToList();

        public bool HasEmptyShelf => shelves.Contains(null);

        /// <summary>Every curio that the player has ever owned.</summary>
        public IReadOnlyCollection<CurioData> Collected => collected;

        /// <summary>The number of its shelf, counted from 0, or -1 for a curio that is not on one.</summary>
        public int ShelfOf(CurioItem curio) => curio == null ? -1 : Array.IndexOf(shelves, curio);

        /// <summary>Replaces everything with what a saved game holds.</summary>
        /// <param name="savedShelves">One per shelf, null for an empty one.</param>
        public void Restore(IEnumerable<CurioItem> savedCurios, IReadOnlyList<CurioItem> savedShelves,
            IEnumerable<CurioData> savedCollected)
        {
            curios.Clear();
            curios.AddRange(savedCurios);
            for (int i = 0; i < ShelfCount; i++)
                shelves[i] = savedShelves[i];
            collected.Clear();
            collected.UnionWith(savedCollected);
            collected.UnionWith(curios.Select(curio => curio.Data));
            Changed?.Invoke();
        }

        public void Add(CurioItem curio)
        {
            curios.Add(curio);
            collected.Add(curio.Data);
            Changed?.Invoke();
        }

        public bool IsShelved(CurioItem curio) => curio != null && shelves.Contains(curio);

        public bool CanPutOnShelf(CurioItem curio) =>
            curio.IsIdentified && curios.Contains(curio) && !IsShelved(curio) && HasEmptyShelf;

        /// <summary>Puts a curio of the player on the first empty shelf, which puts it up for sale. Only identified curios go there.</summary>
        public void PutOnShelf(CurioItem curio)
        {
            if (!CanPutOnShelf(curio))
                throw new InvalidOperationException($"{curio.DisplayName} cannot be put on a shelf.");
            shelves[Array.IndexOf(shelves, null)] = curio;
            Changed?.Invoke();
        }

        /// <summary>Takes a curio off its shelf. The others stay where they are.</summary>
        public void TakeOffShelf(CurioItem curio)
        {
            if (!IsShelved(curio))
                throw new InvalidOperationException($"{curio.DisplayName} is not on a shelf.");
            shelves[Array.IndexOf(shelves, curio)] = null;
            Changed?.Invoke();
        }

        /// <summary>Takes a curio out for good, also off its shelf.</summary>
        public void Remove(CurioItem curio)
        {
            if (!curios.Remove(curio))
                throw new InvalidOperationException($"The player does not own {curio.DisplayName}.");
            int shelf = Array.IndexOf(shelves, curio);
            if (shelf >= 0)
                shelves[shelf] = null;
            Changed?.Invoke();
        }

        /// <summary>True once the player has ever owned the curio. It stays true after a sale.</summary>
        public bool HasCollected(CurioData curio) => collected.Contains(curio);
    }
}
