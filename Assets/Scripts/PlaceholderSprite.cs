using System;
using UnityEngine;

namespace EldritchShop
{
    /// <summary>White shapes, one unit wide, to tint until there is art.</summary>
    public static class PlaceholderSprite
    {
        private const int ShapePixels = 64;

        private static Sprite square;
        private static Sprite arrow;
        private static Sprite flame;
        private static Sprite glow;
        private static Sprite circle;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    Texture2D texture = Texture2D.whiteTexture;
                    square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), texture.width);
                }

                return square;
            }
        }

        /// <summary>An arrow that points up.</summary>
        public static Sprite Arrow
        {
            get
            {
                // The head narrows from the full width in the middle to a point at the top.
                if (arrow == null)
                    arrow = CreateShape(height => height < 0.5f ? 1f / 6f : 1f - height, new Vector2(0.5f, 0.5f));
                return arrow;
            }
        }

        /// <summary>A flame that stands on its position.</summary>
        public static Sprite Flame
        {
            get
            {
                // Round at the bottom, with a long tip.
                const float radius = 0.3f;
                if (flame == null)
                    flame = CreateShape(height => height < radius
                        ? Mathf.Sqrt(radius * radius - (height - radius) * (height - radius))
                        : radius * Mathf.Pow((1f - height) / (1f - radius), 1.4f), new Vector2(0.5f, 0f));
                return flame;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                    circle = CreateShape(height => Mathf.Sqrt(height * (1f - height)), new Vector2(0.5f, 0.5f));
                return circle;
            }
        }

        /// <summary>A round light that fades out towards its edge.</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow == null)
                {
                    glow = CreateSprite((x, y) =>
                    {
                        float distance = 2f * new Vector2(x - 0.5f, y - 0.5f).magnitude;
                        return Mathf.SmoothStep(1f, 0f, distance);
                    }, new Vector2(0.5f, 0.5f));
                }

                return glow;
            }
        }

        public static SpriteRenderer Create(string name, Transform parent, Vector2 localPosition, Vector2 size,
            Color color, int sortingOrder)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localPosition = localPosition;
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            renderer.sprite = Square;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <param name="corners">In the units of the parent, in the order that <see cref="Quad"/> uses.</param>
        public static SpriteRenderer CreateQuad(string name, Transform parent, Vector2[] corners, Color color,
            int sortingOrder)
        {
            Rect bounds = Quad.Bounds(corners);
            SpriteRenderer renderer = Create(name, parent, bounds.center, bounds.size, color, sortingOrder);

            Texture2D texture = Texture2D.whiteTexture;
            var size = new Vector2(texture.width, texture.height);
            var vertices = new Vector2[corners.Length];
            for (int i = 0; i < corners.Length; i++)
                vertices[i] = Rect.PointToNormalized(bounds, corners[i]) * size;

            Sprite sprite = Sprite.Create(texture, new Rect(Vector2.zero, size), new Vector2(0.5f, 0.5f), size.x);
            sprite.OverrideGeometry(vertices, new ushort[] { 0, 1, 2, 0, 2, 3 });
            renderer.sprite = sprite;
            return renderer;
        }

        /// <param name="halfWidthAt">Half the width of the shape at a height, both as parts of one unit.</param>
        private static Sprite CreateShape(Func<float, float> halfWidthAt, Vector2 pivot) =>
            CreateSprite((x, y) => Mathf.Abs(x - 0.5f) <= halfWidthAt(y) ? 1f : 0f, pivot);

        /// <param name="alphaAt">How opaque a point is. The point is given as parts of one unit, from the bottom left.</param>
        private static Sprite CreateSprite(Func<float, float, float> alphaAt, Vector2 pivot)
        {
            var texture = new Texture2D(ShapePixels, ShapePixels) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < ShapePixels; y++)
            {
                for (int x = 0; x < ShapePixels; x++)
                {
                    float alpha = alphaAt((x + 0.5f) / ShapePixels, (y + 0.5f) / ShapePixels);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, ShapePixels, ShapePixels), pivot, ShapePixels);
        }
    }
}
