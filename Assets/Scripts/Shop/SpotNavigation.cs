using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>Finds the way between spots for the arrow keys and a gamepad.</summary>
    public static class SpotNavigation
    {
        // Makes a spot straight ahead win over a nearer one that lies to the side.
        private const float SidewaysCost = 2f;

        // How far to the side a spot may lie, for each unit ahead.
        private const float WidestAngle = 2f;

        /// <param name="direction">Up, down, left or right.</param>
        /// <returns>The spot to go to, or the current one when there is none in that direction.</returns>
        public static ShopSpot Next(IReadOnlyList<ShopSpot> spots, ShopSpot current, Vector2 direction)
        {
            ShopSpot next = current;
            float lowestCost = float.PositiveInfinity;
            foreach (ShopSpot spot in spots)
            {
                Vector2 way = spot.Area.center - current.Area.center;
                float ahead = Vector2.Dot(way, direction);
                float sideways = (way - ahead * direction).magnitude;
                if (ahead < 0.1f || sideways > WidestAngle * ahead)
                    continue;

                float cost = ahead + SidewaysCost * sideways;
                if (cost < lowestCost)
                {
                    lowestCost = cost;
                    next = spot;
                }
            }

            return next;
        }
    }
}
