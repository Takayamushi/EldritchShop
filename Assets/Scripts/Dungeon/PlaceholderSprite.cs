using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>A white square, one unit wide, to tint until there is art.</summary>
    public static class PlaceholderSprite
    {
        private static Sprite square;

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
