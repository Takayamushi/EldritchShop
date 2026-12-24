using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>
    /// Draws the shop as the seller sees it, with placeholders: the street behind the counter, where customers
    /// come, and shelves on the left and the right.
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        // Drawn from the back to the front.
        private const int StreetOrder = 0;
        private const int CustomerOrder = 10;
        private const int ShutterOrder = 20;
        private const int StallOrder = 30;
        private const int CounterOrder = 40;

        // Everything in the stall gets smaller towards this point, which lies straight ahead of the player.
        private static readonly Vector2 VanishingPoint = new Vector2(0f, 0.4f);

        // Sizes at the player, counted from the vanishing point. The depths shrink them.
        private const float HalfWidth = 8.9f;
        private const float CounterDrop = 5.4f;
        private const float CeilingHeight = 6f;
        private const float FarDepth = 0.5f;
        private const float CounterDepth = 0.65f;
        private const float NearShelfDepth = 0.97f;
        private const float FarShelfDepth = 0.54f;
        private const float BoardThickness = 0.24f;
        private static readonly float[] BoardHeights = { -2.9f, -1f, 0.9f, 2.8f };

        private const float ShutterSpeed = 7f;
        private const float CurioSize = 0.6f;
        private const float ShelvedCurioSize = 0.8f;
        private const float ShelvedCurioDepth = 0.75f;

        private static readonly Rect Opening = Rect.MinMaxRect(-4.45f, -3.1f, 4.45f, 3.4f);
        private static readonly Rect CurioSpace = new Rect(-6f, -4.6f, 4.2f, 1.2f);

        private static readonly Color SkyColor = new Color(0.62f, 0.76f, 0.82f);
        private static readonly Color GroundColor = new Color(0.58f, 0.52f, 0.45f);
        private static readonly Color RoofColor = new Color(0.45f, 0.32f, 0.3f);
        private static readonly Color WindowColor = new Color(0.86f, 0.8f, 0.6f);
        private static readonly Color WallColor = new Color(0.34f, 0.2f, 0.12f);
        private static readonly Color CeilingColor = new Color(0.2f, 0.12f, 0.08f);
        private static readonly Color PostColor = new Color(0.45f, 0.28f, 0.17f);
        private static readonly Color ShelfColor = new Color(0.22f, 0.13f, 0.09f);
        private static readonly Color BoardColor = new Color(0.52f, 0.33f, 0.2f);
        private static readonly Color CounterColor = new Color(0.5f, 0.31f, 0.19f);
        private static readonly Color CounterEdgeColor = new Color(0.62f, 0.4f, 0.25f);
        private static readonly Color ShutterColor = new Color(0.4f, 0.3f, 0.22f);
        private static readonly Color SlatColor = new Color(0.28f, 0.2f, 0.15f);
        private static readonly Color AwningLight = new Color(0.92f, 0.86f, 0.74f);
        private static readonly Color AwningDark = new Color(0.72f, 0.27f, 0.25f);
        private static readonly Color CurioColor = new Color(0.6f, 0.45f, 0.75f);
        private static readonly Color UnidentifiedColor = new Color(0.38f, 0.34f, 0.44f);

        // Curios go to the left and the right in turn, and to the height of the eyes first.
        // There is one place for each shelf of the inventory.
        private static readonly (float X, int Level)[] ShelfOrder =
        {
            (-HalfWidth, 1), (HalfWidth, 1), (-HalfWidth, 2), (HalfWidth, 2), (-HalfWidth, 0), (HalfWidth, 0)
        };

        private readonly List<ShopSpot> spots = new List<ShopSpot>();
        private readonly List<GameObject> curioSprites = new List<GameObject>();
        private Transform shutter;
        private CustomerFigure customer;

        /// <summary>Everything the player can select.</summary>
        public IReadOnlyList<ShopSpot> Spots => spots;

        public ShopSpot Counter { get; private set; }

        /// <summary>The shutter closes off the street while the shop is closed.</summary>
        public bool IsOpen { get; private set; }

        public bool HasCustomer => customer.IsHere;

        private void Awake()
        {
            DrawStreet();
            customer = new GameObject("Customer").AddComponent<CustomerFigure>();
            customer.transform.SetParent(transform, false);
            customer.Draw(CustomerOrder);
            DrawShutter();
            DrawStall();

            Counter = new ShopSpot(ShopSpotKind.Counter, Opening);
            ShowCurios(Array.Empty<CurioItem>(), Array.Empty<CurioItem>());
        }

        private void Update()
        {
            // The ceiling hides the shutter once it is up.
            float target = IsOpen ? Opening.height : 0f;
            Vector3 position = shutter.localPosition;
            position.y = Mathf.MoveTowards(position.y, target, ShutterSpeed * Time.deltaTime);
            shutter.localPosition = position;
        }

        public void SetOpen(bool isOpen) => IsOpen = isOpen;

        /// <param name="number">Tells customers apart until they have their own art.</param>
        public void BringCustomerIn(int number) => customer.ComeIn(number);

        public void SeeCustomerOut() => customer.Leave();

        /// <summary>Lays curios out on the shelves and the counter, in place of those that were there.</summary>
        /// <param name="shelves">What stands on each shelf. Null for an empty one.</param>
        public void ShowCurios(IReadOnlyList<CurioItem> shelves, IReadOnlyList<CurioItem> onCounter)
        {
            foreach (GameObject sprite in curioSprites)
                Destroy(sprite);
            curioSprites.Clear();
            spots.Clear();
            spots.Add(Counter);

            for (int i = 0; i < shelves.Count; i++)
            {
                if (shelves[i] != null)
                    PutOnShelf(ShelfOrder[i].X, ShelfOrder[i].Level, shelves[i]);
            }

            LayOnCounter(onCounter);
        }

        private void PutOnShelf(float x, int level, CurioItem curio)
        {
            Vector2 bottom = At(x, BoardHeights[level] + BoardThickness / 2f, ShelvedCurioDepth);
            var area = new Rect(bottom.x - ShelvedCurioSize / 2f, bottom.y, ShelvedCurioSize, ShelvedCurioSize);
            AddCurio(curio, area, StallOrder + 5);
        }

        private void LayOnCounter(IReadOnlyList<CurioItem> curios)
        {
            float spacing = CurioSpace.width / Mathf.Max(3, curios.Count);
            float size = Mathf.Min(CurioSize, 0.8f * spacing);
            for (int i = 0; i < curios.Count; i++)
            {
                var center = new Vector2(CurioSpace.xMin + (i + 0.5f) * spacing, CurioSpace.center.y);
                var area = new Rect(center - 0.5f * size * Vector2.one, size * Vector2.one);
                AddCurio(curios[i], area, CounterOrder + 2);
            }
        }

        private void AddCurio(CurioItem curio, Rect area, int sortingOrder)
        {
            curioSprites.Add(Draw("Curio", area, ColorOf(curio), sortingOrder).gameObject);
            spots.Add(new ShopSpot(ShopSpotKind.Curio, area, curio));
        }

        private static Color ColorOf(CurioItem curio) => curio.IsIdentified ? CurioColor : UnidentifiedColor;

        private void DrawStreet()
        {
            Draw("Sky", Rect.MinMaxRect(-4.6f, -3.4f, 4.6f, 3.6f), SkyColor, StreetOrder);
            DrawHouse(-4.6f, 2.2f, 3.6f, new Color(0.53f, 0.55f, 0.6f));
            DrawHouse(-2.2f, 1.7f, 2.7f, new Color(0.6f, 0.55f, 0.52f));
            DrawHouse(1.1f, 1.5f, 3.1f, new Color(0.56f, 0.54f, 0.6f));
            DrawHouse(2.8f, 1.9f, 2.4f, new Color(0.6f, 0.57f, 0.5f));
            Draw("Ground", Rect.MinMaxRect(-4.6f, -3.4f, 4.6f, -1.2f), GroundColor, StreetOrder + 3);
        }

        private void DrawHouse(float left, float width, float height, Color color)
        {
            const float ground = -1.2f;
            var top = new Vector2(left + width / 2f, ground + height + 0.7f);
            Draw("House", new Rect(left, ground, width, height), color, StreetOrder + 1);
            Draw("Roof", new[]
            {
                new Vector2(left - 0.12f, ground + height), top, top, new Vector2(left + width + 0.12f, ground + height)
            }, RoofColor, StreetOrder + 1);

            foreach (float x in new[] { 0.25f, 0.62f })
            {
                foreach (float y in new[] { 0.4f, 0.7f })
                {
                    Draw("Window", new Rect(left + width * x, ground + height * y, 0.28f, 0.4f), WindowColor,
                        StreetOrder + 2);
                }
            }
        }

        private void DrawShutter()
        {
            const float slatHeight = 0.58f;
            shutter = new GameObject("Shutter").transform;
            shutter.SetParent(transform, false);

            var area = Rect.MinMaxRect(-4.6f, -3.4f, 4.6f, 3.6f);
            PlaceholderSprite.CreateQuad("Shutter", shutter, Quad.Corners(area), ShutterColor, ShutterOrder);
            for (float y = area.yMin; y < area.yMax; y += slatHeight)
            {
                PlaceholderSprite.CreateQuad("Slat", shutter, Quad.Corners(new Rect(area.xMin, y, area.width, 0.07f)),
                    SlatColor, ShutterOrder + 1);
            }
        }

        private void DrawStall()
        {
            const int stripes = 8;
            float stripeWidth = Opening.width / stripes;
            for (int i = 0; i < stripes; i++)
            {
                Draw("Awning", new Rect(Opening.xMin + i * stripeWidth, 2.6f, stripeWidth, 0.85f),
                    i % 2 == 0 ? AwningLight : AwningDark, StallOrder);
            }

            Draw("Ceiling", new[]
            {
                At(-HalfWidth, CeilingHeight, 1f), At(-HalfWidth, CeilingHeight, FarDepth),
                At(HalfWidth, CeilingHeight, FarDepth), At(HalfWidth, CeilingHeight, 1f)
            }, CeilingColor, StallOrder + 1);

            DrawSide(-HalfWidth);
            DrawSide(HalfWidth);

            Draw("Counter", new[]
            {
                At(-HalfWidth, -CounterDrop, 1f), At(-HalfWidth, -CounterDrop, CounterDepth),
                At(HalfWidth, -CounterDrop, CounterDepth), At(HalfWidth, -CounterDrop, 1f)
            }, CounterColor, CounterOrder);
            Draw("Counter edge", new[]
            {
                At(-HalfWidth, -CounterDrop, CounterDepth), At(-HalfWidth, 0.2f - CounterDrop, CounterDepth),
                At(HalfWidth, 0.2f - CounterDrop, CounterDepth), At(HalfWidth, -CounterDrop, CounterDepth)
            }, CounterEdgeColor, CounterOrder + 1);
        }

        private void DrawSide(float x)
        {
            // The wall goes on below the counter, so that nothing shows between them.
            Draw("Wall", Side(x, -8f, CeilingHeight, 1f, FarDepth), WallColor, StallOrder + 2);
            Draw("Post", Side(x, -8f, CeilingHeight, FarDepth + 0.035f, FarDepth), PostColor, StallOrder + 3);

            for (int i = 0; i + 1 < BoardHeights.Length; i++)
                Draw("Shelf", ShelfCorners(x, i), ShelfColor, StallOrder + 3);

            foreach (float height in BoardHeights)
            {
                Draw("Board", Side(x, height - BoardThickness / 2f, height + BoardThickness / 2f, NearShelfDepth,
                    FarShelfDepth), BoardColor, StallOrder + 4);
            }
        }

        /// <param name="level">Counts from 0 at the bottom.</param>
        private static Vector2[] ShelfCorners(float x, int level) =>
            Side(x, BoardHeights[level], BoardHeights[level + 1], NearShelfDepth, FarShelfDepth);

        /// <summary>A part of the left or the right wall.</summary>
        private static Vector2[] Side(float x, float bottom, float top, float near, float far)
        {
            // On the left wall the near end is on the left, on the right wall it is on the right.
            float left = x < 0f ? near : far;
            float right = x < 0f ? far : near;
            return new[] { At(x, bottom, left), At(x, top, left), At(x, top, right), At(x, bottom, right) };
        }

        private static Vector2 At(float x, float y, float depth) => VanishingPoint + depth * new Vector2(x, y);

        private SpriteRenderer Draw(string label, Rect area, Color color, int sortingOrder) =>
            Draw(label, Quad.Corners(area), color, sortingOrder);

        private SpriteRenderer Draw(string label, Vector2[] corners, Color color, int sortingOrder) =>
            PlaceholderSprite.CreateQuad(label, transform, corners, color, sortingOrder);
    }
}
