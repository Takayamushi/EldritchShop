using System;
using System.Collections.Generic;
using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Game
{
    /// <summary>
    /// Every curio of the game under an id that stays the same, so that a saved game can name them.
    /// The editor keeps the list up to date.
    /// </summary>
    public sealed class CurioCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string id;
            public CurioData curio;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Null for a curio that is not in the list.</summary>
        public string IdOf(CurioData curio) => Array.Find(entries, entry => entry.curio == curio).id;

        /// <summary>Null for an unknown id.</summary>
        public CurioData Find(string id) => Array.Find(entries, entry => entry.id == id).curio;

        public void Fill(IEnumerable<Entry> newEntries) => entries = new List<Entry>(newEntries).ToArray();
    }
}
