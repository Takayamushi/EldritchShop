using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>A placeholder customer who walks up to the counter, facing the player, and leaves again.</summary>
    public sealed class CustomerFigure : MonoBehaviour
    {
        private const float WalkSeconds = 0.7f;
        private const float FarSize = 0.45f;

        // Where the figure shrinks to when it is far away: on the street, off to the side.
        private static readonly Vector2 FarPosition = new Vector2(3.8f, -0.6f);

        private static readonly Color SkinColor = new Color(0.78f, 0.58f, 0.46f);
        private static readonly Color NeckColor = new Color(0.7f, 0.5f, 0.4f);
        private static readonly Color EyeColor = new Color(0.1f, 0.08f, 0.1f);
        private static readonly Color MouthColor = new Color(0.5f, 0.25f, 0.24f);
        private static readonly (Color Hair, Color Clothes)[] Looks =
        {
            (new Color(0.22f, 0.16f, 0.14f), new Color(0.42f, 0.3f, 0.5f)),
            (new Color(0.62f, 0.6f, 0.57f), new Color(0.28f, 0.4f, 0.33f))
        };

        private SpriteRenderer hair;
        private SpriteRenderer clothes;
        private SpriteRenderer[] parts;
        private float closeness;

        /// <summary>True from the first step towards the counter until the customer turns away.</summary>
        public bool IsHere { get; private set; }

        public void Draw(int sortingOrder)
        {
            clothes = PlaceholderSprite.CreateQuad("Clothes", transform, new[]
            {
                new Vector2(-1.75f, -3.4f), new Vector2(-1.2f, -0.1f), new Vector2(1.2f, -0.1f), new Vector2(1.75f, -3.4f)
            }, Color.white, sortingOrder);
            PlaceholderSprite.Create("Neck", transform, Vector2.zero, new Vector2(0.6f, 0.6f), NeckColor, sortingOrder + 1);
            hair = DrawCircle("Hair", new Vector2(0f, 1.35f), new Vector2(2.15f, 2.15f), Color.white, sortingOrder + 1);
            DrawCircle("Face", new Vector2(0f, 1.1f), new Vector2(1.6f, 1.9f), SkinColor, sortingOrder + 2);
            DrawCircle("Eye", new Vector2(-0.36f, 1.2f), new Vector2(0.2f, 0.2f), EyeColor, sortingOrder + 3);
            DrawCircle("Eye", new Vector2(0.36f, 1.2f), new Vector2(0.2f, 0.2f), EyeColor, sortingOrder + 3);
            PlaceholderSprite.Create("Mouth", transform, new Vector2(0f, 0.56f), new Vector2(0.5f, 0.08f), MouthColor,
                sortingOrder + 3);
            parts = GetComponentsInChildren<SpriteRenderer>();
            Place();
        }

        /// <param name="number">Picks one of the looks.</param>
        public void ComeIn(int number)
        {
            (hair.color, clothes.color) = Looks[number % Looks.Length];
            IsHere = true;
            closeness = 0f;
            Place();
        }

        public void Leave() => IsHere = false;

        private void Update()
        {
            float target = IsHere ? 1f : 0f;
            if (Mathf.Approximately(closeness, target))
                return;

            closeness = Mathf.MoveTowards(closeness, target, Time.deltaTime / WalkSeconds);
            Place();
        }

        private void Place()
        {
            float eased = Mathf.SmoothStep(0f, 1f, closeness);
            transform.localPosition = Vector2.Lerp(FarPosition, Vector2.zero, eased);
            transform.localScale = Mathf.Lerp(FarSize, 1f, eased) * Vector3.one;
            foreach (SpriteRenderer part in parts)
            {
                Color color = part.color;
                color.a = Mathf.Clamp01(3f * closeness);
                part.color = color;
            }
        }

        private SpriteRenderer DrawCircle(string label, Vector2 center, Vector2 size, Color color, int sortingOrder)
        {
            SpriteRenderer circle = PlaceholderSprite.Create(label, transform, center, size, color, sortingOrder);
            circle.sprite = PlaceholderSprite.Circle;
            return circle;
        }
    }
}
