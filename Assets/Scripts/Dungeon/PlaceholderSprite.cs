using System;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>White shapes, one unit wide, to tint until there is art.</summary>
    public static class PlaceholderSprite
    {
        private const int ShapePixels = 64;

        private static Sprite square;
        private static Sprite arrow;
        private static Sprite flame;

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

        /// <param name="halfWidthAt">Half the width of the shape at a height, both as parts of one unit.</param>
        private static Sprite CreateShape(Func<float, float> halfWidthAt, Vector2 pivot)
        {
            var texture = new Texture2D(ShapePixels, ShapePixels) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < ShapePixels; y++)
            {
                float halfWidth = halfWidthAt((y + 0.5f) / ShapePixels);
                for (int x = 0; x < ShapePixels; x++)
                {
                    bool isInside = Mathf.Abs((x + 0.5f) / ShapePixels - 0.5f) <= halfWidth;
                    texture.SetPixel(x, y, isInside ? Color.white : new Color(1f, 1f, 1f, 0f));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, ShapePixels, ShapePixels), pivot, ShapePixels);
        }
    }
}
