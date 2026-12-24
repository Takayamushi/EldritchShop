using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>Draws the bedroom with placeholders: a bed, a window on the night, and a lit lamp.</summary>
    public sealed class BedroomView : MonoBehaviour
    {
        private static readonly Color WallColor = new Color(0.17f, 0.16f, 0.27f);
        private static readonly Color FloorColor = new Color(0.2f, 0.13f, 0.12f);
        private static readonly Color FrameColor = new Color(0.3f, 0.2f, 0.15f);
        private static readonly Color NightColor = new Color(0.07f, 0.09f, 0.2f);
        private static readonly Color MoonColor = new Color(0.92f, 0.9f, 0.75f);
        private static readonly Color WoodColor = new Color(0.36f, 0.22f, 0.14f);
        private static readonly Color MattressColor = new Color(0.75f, 0.72f, 0.66f);
        private static readonly Color PillowColor = new Color(0.9f, 0.86f, 0.76f);
        private static readonly Color BlanketColor = new Color(0.33f, 0.36f, 0.58f);
        private static readonly Color FoldColor = new Color(0.45f, 0.48f, 0.7f);
        private static readonly Color FlameColor = new Color(1f, 0.75f, 0.35f);
        private static readonly Color GlowColor = new Color(1f, 0.7f, 0.3f, 0.45f);

        private ShopSpot[] spots;
        private GameObject flame;

        /// <summary>Everything the player can select.</summary>
        public IReadOnlyList<ShopSpot> Spots => spots;

        public ShopSpot Bed { get; private set; }

        public bool IsLampLit => flame.activeSelf;

        private void Awake()
        {
            // Wider than the view, for wide screens.
            Draw("Wall", -12f, -2f, 24f, 8f, WallColor, 0);
            Draw("Floor", -12f, -6f, 24f, 4f, FloorColor, 0);
            DrawWindow();
            DrawBed();
            DrawLamp();

            Bed = new ShopSpot(ShopSpotKind.Bed, new Rect(-2.6f, -2.9f, 7f, 4.1f));
            spots = new[] { Bed };
        }

        public void PutOutLamp() => flame.SetActive(false);

        private void DrawWindow()
        {
            Draw("Window frame", -6.6f, 0.4f, 3.2f, 3.4f, FrameColor, 1);
            Draw("Night", -6.4f, 0.6f, 2.8f, 3f, NightColor, 2);
            PlaceholderSprite.Create("Moon", transform, new Vector2(-4.6f, 2.7f), new Vector2(0.8f, 0.8f), MoonColor, 3)
                .sprite = PlaceholderSprite.Circle;
            Draw("Star", -5.9f, 1.3f, 0.06f, 0.06f, MoonColor, 3);
            Draw("Star", -5.3f, 3.1f, 0.06f, 0.06f, MoonColor, 3);
            Draw("Star", -4.1f, 1.6f, 0.06f, 0.06f, MoonColor, 3);
            Draw("Window bar", -5.05f, 0.6f, 0.1f, 3f, FrameColor, 4);
            Draw("Window bar", -6.4f, 2.05f, 2.8f, 0.1f, FrameColor, 4);
        }

        private void DrawBed()
        {
            Draw("Headboard", -2.6f, -2.9f, 0.5f, 4.1f, WoodColor, 5);
            Draw("Footboard", 4f, -2.9f, 0.4f, 2f, WoodColor, 5);
            Draw("Bed frame", -2.1f, -2.6f, 6.1f, 0.6f, WoodColor, 5);
            Draw("Mattress", -2.1f, -2f, 6.1f, 0.8f, MattressColor, 5);
            Draw("Pillow", -1.9f, -1.2f, 1.5f, 0.6f, PillowColor, 5);
            Draw("Blanket", -0.2f, -2.3f, 4.2f, 1.5f, BlanketColor, 6);
            Draw("Blanket fold", -0.2f, -1.1f, 4.2f, 0.3f, FoldColor, 7);
        }

        private void DrawLamp()
        {
            Draw("Bedside table", 5.2f, -2.9f, 1.8f, 1.9f, WoodColor, 5);
            Draw("Table top", 5.1f, -1.1f, 2f, 0.2f, FrameColor, 6);
            Draw("Lamp", 5.9f, -0.9f, 0.4f, 0.3f, FoldColor, 6);

            SpriteRenderer sprite = PlaceholderSprite.Create("Flame", transform, new Vector2(6.1f, -0.6f),
                new Vector2(0.5f, 0.7f), FlameColor, 9);
            sprite.sprite = PlaceholderSprite.Flame;
            flame = sprite.gameObject;

            // A child of the flame, to go out with it. Its size counts in that of the flame: 9 units wide.
            PlaceholderSprite.Create("Glow", flame.transform, new Vector2(0f, 0.3f), new Vector2(18f, 9f / 0.7f),
                GlowColor, 8).sprite = PlaceholderSprite.Glow;
        }

        private void Draw(string label, float x, float y, float width, float height, Color color, int sortingOrder) =>
            PlaceholderSprite.CreateQuad(label, transform, Quad.Corners(new Rect(x, y, width, height)), color, sortingOrder);
    }
}
