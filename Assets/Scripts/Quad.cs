using UnityEngine;

namespace EldritchShop
{
    /// <summary>Shapes with four corners, always in this order: bottom left, top left, top right, bottom right.</summary>
    public static class Quad
    {
        public static Vector2[] Corners(Rect rect) => new[]
        {
            rect.min, new Vector2(rect.xMin, rect.yMax), rect.max, new Vector2(rect.xMax, rect.yMin)
        };

        public static Rect Bounds(Vector2[] corners)
        {
            Vector2 min = corners[0];
            Vector2 max = corners[0];
            foreach (Vector2 corner in corners)
            {
                min = Vector2.Min(min, corner);
                max = Vector2.Max(max, corner);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Only for a shape without a dent.</summary>
        public static bool Contains(Vector2[] corners, Vector2 position)
        {
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 edge = corners[(i + 1) % corners.Length] - corners[i];
                Vector2 way = position - corners[i];
                // The corners go around clockwise, so the inside is on the right of every edge.
                if (edge.x * way.y - edge.y * way.x > 0f)
                    return false;
            }

            return true;
        }
    }
}
