using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>The placeholder street in front of the shop. Its light follows the time of day.</summary>
    public sealed class StreetView : MonoBehaviour
    {
        private const float GroundHeight = -1.2f;
        private const float SunSize = 0.9f;
        private const float SunGlowSize = 2f;

        private static readonly Rect Area = Rect.MinMaxRect(-4.6f, -3.4f, 4.6f, 3.6f);

        // Parts of the day: 0 is when the shop opens, 1 when it closes.
        // The windows light up slowly between these two.
        private const float LampsStart = 0.7f;
        private const float LampsLit = 0.95f;
        private const float LateSunStart = 0.62f;

        private static readonly Color GroundColor = new Color(0.58f, 0.52f, 0.45f);
        private static readonly Color RoofColor = new Color(0.45f, 0.32f, 0.3f);
        private static readonly Color DarkWindowColor = new Color(0.7f, 0.72f, 0.7f);
        private static readonly Color LitWindowColor = new Color(1f, 0.86f, 0.45f);
        private static readonly Color SunColor = new Color(1f, 0.93f, 0.6f);
        private static readonly Color LateSunColor = new Color(1f, 0.55f, 0.3f);

        // The light is a color laid over the houses and the ground, as strong as its alpha.
        private static readonly (float Part, Color Sky, Color Light)[] TimesOfDay =
        {
            (0f, new Color(0.93f, 0.82f, 0.72f), new Color(1f, 0.85f, 0.6f, 0.1f)),
            (0.25f, new Color(0.68f, 0.82f, 0.88f), new Color(1f, 1f, 1f, 0f)),
            (0.62f, new Color(0.62f, 0.76f, 0.82f), new Color(1f, 1f, 1f, 0f)),
            (0.81f, new Color(0.88f, 0.76f, 0.58f), new Color(1f, 0.7f, 0.35f, 0.1f)),
            (1f, new Color(0.86f, 0.5f, 0.36f), new Color(0.55f, 0.22f, 0.35f, 0.28f))
        };

        private readonly List<SpriteRenderer> windows = new List<SpriteRenderer>();
        private SpriteRenderer sky;
        private SpriteRenderer sun;
        private SpriteRenderer sunGlow;
        private SpriteRenderer tint;

        public Color SkyColor => sky.color;

        /// <param name="sortingOrder">The street uses this one and the five above it.</param>
        public void Draw(int sortingOrder)
        {
            sky = Draw("Sky", Area, Color.white, sortingOrder);
            sunGlow = DrawSun("Sun glow", SunGlowSize, PlaceholderSprite.Glow, sortingOrder + 1);
            sun = DrawSun("Sun", SunSize, PlaceholderSprite.Circle, sortingOrder + 1);
            DrawHouse(-4.6f, 2.2f, 3.6f, new Color(0.53f, 0.55f, 0.6f), sortingOrder + 2);
            DrawHouse(-2.2f, 1.7f, 2.7f, new Color(0.6f, 0.55f, 0.52f), sortingOrder + 2);
            DrawHouse(1.1f, 1.5f, 3.1f, new Color(0.56f, 0.54f, 0.6f), sortingOrder + 2);
            DrawHouse(2.8f, 1.9f, 2.4f, new Color(0.6f, 0.57f, 0.5f), sortingOrder + 2);
            Draw("Ground", Rect.MinMaxRect(Area.xMin, Area.yMin, Area.xMax, GroundHeight), GroundColor, sortingOrder + 3);
            tint = Draw("Light", Area, Color.clear, sortingOrder + 4);
        }

        /// <param name="partOfDay">0 when the shop opens, 1 when it closes.</param>
        public void ShowTime(float partOfDay)
        {
            int next = 1;
            while (next < TimesOfDay.Length - 1 && partOfDay > TimesOfDay[next].Part)
                next++;
            (float fromPart, Color fromSky, Color fromLight) = TimesOfDay[next - 1];
            (float toPart, Color toSky, Color toLight) = TimesOfDay[next];
            float blend = Mathf.InverseLerp(fromPart, toPart, partOfDay);
            sky.color = Color.Lerp(fromSky, toSky, blend);
            tint.color = Color.Lerp(fromLight, toLight, blend);

            MoveSun(partOfDay);

            Color windowColor = Color.Lerp(DarkWindowColor, LitWindowColor,
                Mathf.InverseLerp(LampsStart, LampsLit, partOfDay));
            foreach (SpriteRenderer window in windows)
                window.color = windowColor;
        }

        /// <summary>The sun crosses the sky from the left to the right, and is highest halfway.</summary>
        private void MoveSun(float partOfDay)
        {
            var position = new Vector2(Mathf.Lerp(-3.9f, 3.9f, partOfDay), 0.9f + 1.45f * Mathf.Sin(Mathf.PI * partOfDay));
            Color color = Color.Lerp(SunColor, LateSunColor, Mathf.InverseLerp(LateSunStart, 1f, partOfDay));
            sun.transform.localPosition = position;
            sun.color = color;
            sunGlow.transform.localPosition = position;
            color.a = 0.5f;
            sunGlow.color = color;
        }

        private void DrawHouse(float left, float width, float height, Color color, int sortingOrder)
        {
            var top = new Vector2(left + width / 2f, GroundHeight + height + 0.7f);
            Draw("House", new Rect(left, GroundHeight, width, height), color, sortingOrder);
            PlaceholderSprite.CreateQuad("Roof", transform, new[]
            {
                new Vector2(left - 0.12f, GroundHeight + height), top, top,
                new Vector2(left + width + 0.12f, GroundHeight + height)
            }, RoofColor, sortingOrder);

            foreach (float x in new[] { 0.25f, 0.62f })
            {
                foreach (float y in new[] { 0.4f, 0.7f })
                {
                    // In front of the light, so that lit windows shine in the evening.
                    var area = new Rect(left + width * x, GroundHeight + height * y, 0.28f, 0.4f);
                    windows.Add(Draw("Window", area, DarkWindowColor, sortingOrder + 3));
                }
            }
        }

        private SpriteRenderer DrawSun(string label, float size, Sprite sprite, int sortingOrder)
        {
            SpriteRenderer circle = PlaceholderSprite.Create(label, transform, Vector2.zero, size * Vector2.one,
                SunColor, sortingOrder);
            circle.sprite = sprite;
            return circle;
        }

        private SpriteRenderer Draw(string label, Rect area, Color color, int sortingOrder) =>
            PlaceholderSprite.CreateQuad(label, transform, Quad.Corners(area), color, sortingOrder);
    }
}
