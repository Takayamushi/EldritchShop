using UnityEngine;

namespace EldritchShop.Shop
{
    public enum ShopSpotKind
    {
        Shelf,
        Curio,

        /// <summary>The open side of the stall, where customers come. It leads on through the day.</summary>
        Counter,
        Bed
    }

    /// <summary>A place in the shop or the bedroom that the player can select.</summary>
    public sealed class ShopSpot
    {
        /// <param name="corners">In world units: bottom left, top left, top right, bottom right.</param>
        public ShopSpot(ShopSpotKind kind, Vector2[] corners, CurioItem curio = null)
        {
            Kind = kind;
            Corners = corners;
            Curio = curio;
            Area = Quad.Bounds(corners);
        }

        public ShopSpot(ShopSpotKind kind, Rect area, CurioItem curio = null) : this(kind, Quad.Corners(area), curio)
        {
        }

        public ShopSpotKind Kind { get; }
        public Vector2[] Corners { get; }

        /// <summary>The smallest upright rectangle around the spot, in world units.</summary>
        public Rect Area { get; }

        /// <summary>The curio that lies here, or null.</summary>
        public CurioItem Curio { get; }

        public bool Contains(Vector2 position) => Quad.Contains(Corners, position);
    }
}
