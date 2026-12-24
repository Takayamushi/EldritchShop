using System;
using UnityEngine;

namespace EldritchShop.Shop
{
    public enum CustomerMood
    {
        Neutral,
        Pleased,
        Displeased
    }

    /// <summary>A placeholder customer who walks up to the counter, facing the player, and leaves again.</summary>
    public sealed class CustomerFigure : MonoBehaviour
    {
        private const float FarSize = 0.45f;

        // The corners of the mouth turn up or down with the mood.
        private const float MouthHeight = 0.56f;
        private const float MouthThickness = 0.08f;
        private const float MouthMiddle = 0.24f;
        private const float MouthCorner = 0.16f;
        private const float MouthAngle = 35f;

        // Where the figure shrinks to when it is far away: on the street, off to the side.
        private static readonly Vector2 ComingFrom = new Vector2(3.8f, -0.6f);
        private static readonly Vector2 GoingTo = new Vector2(-3.8f, -0.6f);

        private static readonly Color SkinColor = new Color(0.78f, 0.58f, 0.46f);
        private static readonly Color NeckColor = new Color(0.7f, 0.5f, 0.4f);
        private static readonly Color EyeColor = new Color(0.1f, 0.08f, 0.1f);
        private static readonly Color MouthColor = new Color(0.5f, 0.25f, 0.24f);
        private static readonly Color ScarfColor = new Color(0.85f, 0.62f, 0.28f);
        private static readonly Color MustacheColor = new Color(0.54f, 0.52f, 0.5f);
        private static readonly Color HatColor = new Color(0.3f, 0.24f, 0.2f);
        private static readonly Color BrimColor = new Color(0.22f, 0.17f, 0.14f);
        private static readonly (Color Hair, Color Clothes)[] Looks =
        {
            (new Color(0.22f, 0.16f, 0.14f), new Color(0.42f, 0.3f, 0.5f)),
            (new Color(0.62f, 0.6f, 0.57f), new Color(0.28f, 0.4f, 0.33f))
        };

        private SpriteRenderer hair;
        private SpriteRenderer clothes;
        private SpriteRenderer[] parts;
        private Transform leftCorner;
        private Transform rightCorner;

        // What only one of the looks has.
        private GameObject[] extras;
        private float closeness;
        private float walkSeconds = 1f;

        /// <summary>Raised at the end of the walk up to the counter.</summary>
        public event Action Arrived;

        /// <summary>True from the first step towards the counter until the customer turns away.</summary>
        public bool IsHere { get; private set; }

        public bool IsAtCounter => IsHere && closeness >= 1f;

        public CustomerMood Mood { get; private set; }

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
            PlaceholderSprite.Create("Mouth", transform, new Vector2(0f, MouthHeight),
                new Vector2(MouthMiddle, MouthThickness), MouthColor, sortingOrder + 5);
            leftCorner = DrawMouthCorner(sortingOrder + 5);
            rightCorner = DrawMouthCorner(sortingOrder + 5);
            ShowMood(CustomerMood.Neutral);
            extras = new[] { DrawBunAndScarf(sortingOrder), DrawHatAndBeard(sortingOrder) };
            parts = GetComponentsInChildren<SpriteRenderer>();
            Place();
        }

        private Transform DrawMouthCorner(int sortingOrder) => PlaceholderSprite.Create("Corner of the mouth", transform,
            Vector2.zero, new Vector2(MouthCorner, MouthThickness), MouthColor, sortingOrder).transform;

        public void ShowMood(CustomerMood mood)
        {
            Mood = mood;
            float angle = mood == CustomerMood.Pleased ? MouthAngle : mood == CustomerMood.Displeased ? -MouthAngle : 0f;
            PlaceMouthCorner(rightCorner, 1f, angle);
            PlaceMouthCorner(leftCorner, -1f, angle);
        }

        /// <param name="side">1 for the right, -1 for the left.</param>
        private static void PlaceMouthCorner(Transform corner, float side, float angle)
        {
            // It turns around the end of the middle part, which it overlaps a little.
            const float reach = MouthCorner / 2f - 0.02f;
            float radians = angle * Mathf.Deg2Rad;
            corner.localPosition = new Vector2(side * (MouthMiddle / 2f + reach * Mathf.Cos(radians)),
                MouthHeight + reach * Mathf.Sin(radians));
            corner.localRotation = Quaternion.Euler(0f, 0f, side * angle);
        }

        private GameObject DrawBunAndScarf(int sortingOrder)
        {
            Transform extra = AddExtra("Bun and scarf");
            DrawCircle("Bun", new Vector2(0f, 2.45f), new Vector2(0.95f, 0.8f), Looks[0].Hair, sortingOrder, extra);
            PlaceholderSprite.CreateQuad("Scarf", extra, new[]
            {
                new Vector2(-1f, -0.45f), new Vector2(-0.75f, 0.12f), new Vector2(0.75f, 0.12f), new Vector2(1f, -0.45f)
            }, ScarfColor, sortingOrder + 3);
            return extra.gameObject;
        }

        private GameObject DrawHatAndBeard(int sortingOrder)
        {
            Transform extra = AddExtra("Hat and beard");
            // The beard lies over the face, but under the mouth.
            DrawCircle("Beard", new Vector2(0f, 0.42f), new Vector2(1.25f, 0.85f), Looks[1].Hair, sortingOrder + 3, extra);
            PlaceholderSprite.Create("Mustache", extra, new Vector2(0f, 0.76f), new Vector2(1f, 0.12f), MustacheColor,
                sortingOrder + 4);
            PlaceholderSprite.CreateQuad("Hat", extra, new[]
            {
                new Vector2(-1.12f, 1.75f), new Vector2(-0.95f, 2.45f), new Vector2(0.95f, 2.45f), new Vector2(1.12f, 1.75f)
            }, HatColor, sortingOrder + 3);
            PlaceholderSprite.Create("Brim", extra, new Vector2(0f, 1.75f), new Vector2(2.5f, 0.2f), BrimColor,
                sortingOrder + 4);
            return extra.gameObject;
        }

        private Transform AddExtra(string label)
        {
            Transform extra = new GameObject(label).transform;
            extra.SetParent(transform, false);
            return extra;
        }

        /// <param name="number">Picks one of the looks.</param>
        /// <param name="newWalkSeconds">How long the way to the counter takes, and the way back.</param>
        public void ComeIn(int number, float newWalkSeconds)
        {
            walkSeconds = newWalkSeconds;
            int look = number % Looks.Length;
            (hair.color, clothes.color) = Looks[look];
            for (int i = 0; i < extras.Length; i++)
                extras[i].SetActive(i == look);
            ShowMood(CustomerMood.Neutral);
            IsHere = true;
            closeness = 0f;
            Place();
        }

        public void Leave() => IsHere = false;

        private void Update()
        {
            float target = IsHere ? 1f : 0f;
            // It ends exactly on the target, which being at the counter depends on.
            if (closeness == target)
                return;

            closeness = Mathf.MoveTowards(closeness, target, Time.deltaTime / walkSeconds);
            Place();
            if (IsAtCounter)
                Arrived?.Invoke();
        }

        private void Place()
        {
            float eased = Mathf.SmoothStep(0f, 1f, closeness);
            transform.localPosition = Vector2.Lerp(IsHere ? ComingFrom : GoingTo, Vector2.zero, eased);
            transform.localScale = Mathf.Lerp(FarSize, 1f, eased) * Vector3.one;
            foreach (SpriteRenderer part in parts)
            {
                Color color = part.color;
                color.a = Mathf.Clamp01(3f * closeness);
                part.color = color;
            }
        }

        private SpriteRenderer DrawCircle(string label, Vector2 center, Vector2 size, Color color, int sortingOrder,
            Transform parent = null)
        {
            SpriteRenderer circle = PlaceholderSprite.Create(label, parent != null ? parent : transform, center, size,
                color, sortingOrder);
            circle.sprite = PlaceholderSprite.Circle;
            return circle;
        }
    }
}
