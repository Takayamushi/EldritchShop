using UnityEngine;

namespace EldritchShop.Shop
{
    public enum ShopSpotKind
    {
        Shelf,
        Curio,
        Door,
        Bed
    }

    /// <summary>A place in the shop that the player can select.</summary>
    public sealed class ShopSpot
    {
        public ShopSpot(ShopSpotKind kind, Rect area, int sortingOrder, CurioItem curio = null)
        {
            Kind = kind;
            Area = area;
            SortingOrder = sortingOrder;
            Curio = curio;
        }

        public ShopSpotKind Kind { get; }

        /// <summary>In world units.</summary>
        public Rect Area { get; }

        public int SortingOrder { get; }

        /// <summary>Null unless this is a curio.</summary>
        public CurioItem Curio { get; }
    }
}
