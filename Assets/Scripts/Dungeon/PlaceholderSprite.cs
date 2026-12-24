using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>White shapes, one unit wide, to tint until there is art.</summary>
    public static class PlaceholderSprite
    {
        private const int ArrowPixels = 64;

        private static Sprite square;
        private static Sprite arrow;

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
                if (arrow == null)
                {
                    var texture = new Texture2D(ArrowPixels, ArrowPixels) { wrapMode = TextureWrapMode.Clamp };
                    for (int y = 0; y < ArrowPixels; y++)
                    {
                        // The head narrows from the full width in the middle to a point at the top.
                        float halfWidth = y < ArrowPixels / 2 ? ArrowPixels / 6f : ArrowPixels - y;
                        for (int x = 0; x < ArrowPixels; x++)
                        {
                            bool isInside = Mathf.Abs(x + 0.5f - ArrowPixels / 2f) <= halfWidth;
                            texture.SetPixel(x, y, isInside ? Color.white : new Color(1f, 1f, 1f, 0f));
                        }
                    }

                    texture.Apply();
                    arrow = Sprite.Create(texture, new Rect(0, 0, ArrowPixels, ArrowPixels), new Vector2(0.5f, 0.5f),
                        ArrowPixels);
                }

                return arrow;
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
    }
}
