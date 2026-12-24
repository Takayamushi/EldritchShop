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

        // The windows light up slowly between these hours.
        private const float LampsStartHour = 14.5f;
        private const float LampsLitHour = 16.5f;

        private const float SunriseHour = 9f;
        private const float SunsetHour = 17f;
        private const float LateSunHour = 14f;

        private static readonly Color GroundColor = new Color(0.58f, 0.52f, 0.45f);
        private static readonly Color RoofColor = new Color(0.45f, 0.32f, 0.3f);
        private static readonly Color DarkWindowColor = new Color(0.7f, 0.72f, 0.7f);
        private static readonly Color LitWindowColor = new Color(1f, 0.86f, 0.45f);
        private static readonly Color SunColor = new Color(1f, 0.93f, 0.6f);
        private static readonly Color LateSunColor = new Color(1f, 0.55f, 0.3f);

        // The light is a color laid over the houses and the ground, as strong as its alpha.
        private static readonly (float Hour, Color Sky, Color Light)[] TimesOfDay =
        {
            (9f, new Color(0.93f, 0.82f, 0.72f), new Color(1f, 0.85f, 0.6f, 0.1f)),
            (11f, new Color(0.68f, 0.82f, 0.88f), new Color(1f, 1f, 1f, 0f)),
            (14f, new Color(0.62f, 0.76f, 0.82f), new Color(1f, 1f, 1f, 0f)),
            (15.5f, new Color(0.88f, 0.76f, 0.58f), new Color(1f, 0.7f, 0.35f, 0.1f)),
            (17f, new Color(0.86f, 0.5f, 0.36f), new Color(0.55f, 0.22f, 0.35f, 0.28f))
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

        /// <param name="hour">Such as 9.5 for half past nine.</param>
        public void ShowTime(float hour)
        {
            int next = 1;
            while (next < TimesOfDay.Length - 1 && hour > TimesOfDay[next].Hour)
                next++;
            (float fromHour, Color fromSky, Color fromLight) = TimesOfDay[next - 1];
            (float toHour, Color toSky, Color toLight) = TimesOfDay[next];
            float part = Mathf.InverseLerp(fromHour, toHour, hour);
            sky.color = Color.Lerp(fromSky, toSky, part);
            tint.color = Color.Lerp(fromLight, toLight, part);

            MoveSun(hour);

            Color windowColor = Color.Lerp(DarkWindowColor, LitWindowColor,
                Mathf.InverseLerp(LampsStartHour, LampsLitHour, hour));
            foreach (SpriteRenderer window in windows)
                window.color = windowColor;
        }

        /// <summary>The sun crosses the sky from the left to the right, and is highest halfway.</summary>
        private void MoveSun(float hour)
        {
            float way = Mathf.InverseLerp(SunriseHour, SunsetHour, hour);
            var position = new Vector2(Mathf.Lerp(-3.9f, 3.9f, way), 0.9f + 1.45f * Mathf.Sin(Mathf.PI * way));
            Color color = Color.Lerp(SunColor, LateSunColor, Mathf.InverseLerp(LateSunHour, SunsetHour, hour));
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
