using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>Draws the shop with placeholders, and knows where everything in it is.</summary>
    public sealed class ShopView : MonoBehaviour
    {
        private const int FurnitureOrder = 10;
        private const int CurioOrder = 20;
        private const int EveningOrder = 100;
        private const float WallThickness = 0.25f;
        private const float CurioSize = 0.5f;

        private static readonly Color WallColor = new Color(0.22f, 0.13f, 0.09f);
        private static readonly Color FloorColor = new Color(0.55f, 0.37f, 0.23f);
        private static readonly Color CustomerAreaColor = new Color(0.62f, 0.24f, 0.22f);
        private static readonly Color WoodColor = new Color(0.36f, 0.21f, 0.12f);
        private static readonly Color BoardColor = new Color(0.45f, 0.28f, 0.17f);
        private static readonly Color DoorColor = new Color(0.3f, 0.47f, 0.42f);
        private static readonly Color BlanketColor = new Color(0.33f, 0.36f, 0.58f);
        private static readonly Color PillowColor = new Color(0.9f, 0.86f, 0.76f);
        private static readonly Color CurioColor = new Color(0.6f, 0.45f, 0.75f);
        private static readonly Color FlameColor = new Color(1f, 0.75f, 0.35f);
        private static readonly Color GlowColor = new Color(1f, 0.7f, 0.3f, 0.12f);
        private static readonly Color EveningColor = new Color(0.04f, 0.04f, 0.14f, 0.6f);

        [Header("In world units, with the camera at the center")]
        [SerializeField] private Rect floor = new Rect(-7.5f, -4.6f, 15f, 7.8f);
        [Tooltip("Where customers stand.")]
        [SerializeField] private Rect customerArea = new Rect(-2.5f, -2.4f, 5f, 3f);
        [SerializeField] private Rect[] shelves =
        {
            new Rect(-6.2f, 2f, 3.2f, 0.9f),
            new Rect(-1.6f, 2f, 3.2f, 0.9f),
            new Rect(-7.2f, -2.4f, 0.9f, 3.2f),
            new Rect(6.3f, -3.6f, 0.9f, 3.2f)
        };
        [Tooltip("Holds the curios in storage.")]
        [SerializeField] private Rect table = new Rect(-6.2f, -4.3f, 3.6f, 0.9f);
        [SerializeField] private Rect door = new Rect(-0.9f, -4.6f, 1.8f, 0.4f);
        [SerializeField] private Rect bed = new Rect(5.2f, 0.7f, 1.7f, 2.3f);
        [Tooltip("Stands between the bed and the shop.")]
        [SerializeField] private Rect screen = new Rect(3.3f, 0.7f, 0.2f, 2.3f);
        [SerializeField] private Vector2 lamp = new Vector2(4.4f, 2.2f);

        private readonly List<ShopSpot> spots = new List<ShopSpot>();
        private readonly List<GameObject> curioSprites = new List<GameObject>();
        private GameObject evening;
        private GameObject flame;

        /// <summary>Everything the player can select.</summary>
        public IReadOnlyList<ShopSpot> Spots => spots;

        public Rect Floor => floor;
        public Rect CustomerArea => customerArea;
        public bool IsEvening => evening.activeSelf;
        public bool IsLampLit => flame.activeSelf;

        public ShopSpot Door { get; private set; }
        public ShopSpot Bed { get; private set; }

        private void Awake()
        {
            var walls = new Rect(floor.position - WallThickness * Vector2.one, floor.size + 2f * WallThickness * Vector2.one);
            Draw("Walls", walls, WallColor, 0);
            Draw("Floor", floor, FloorColor, 1);
            Draw("Customer area", customerArea, CustomerAreaColor, 2);

            foreach (Rect shelf in shelves)
            {
                Draw("Shelf", shelf, WoodColor, FurnitureOrder);
                Draw("Board", Inset(shelf, 0.12f), BoardColor, FurnitureOrder + 1);
                AddSpot(ShopSpotKind.Shelf, shelf);
            }

            Draw("Storage table", table, WoodColor, FurnitureOrder);
            Draw("Door", door, DoorColor, FurnitureOrder);
            Door = AddSpot(ShopSpotKind.Door, door);
            DrawBedside();
            Bed = AddSpot(ShopSpotKind.Bed, bed);

            evening = Draw("Evening", walls, EveningColor, EveningOrder).gameObject;
            DrawFlame();
            SetEvening(false);
        }

        /// <summary>Lays the curios out on the storage table, in place of those that were there.</summary>
        public void ShowCurios(IReadOnlyList<CurioItem> curios)
        {
            foreach (GameObject sprite in curioSprites)
                Destroy(sprite);
            curioSprites.Clear();
            spots.RemoveAll(spot => spot.Kind == ShopSpotKind.Curio);

            float spacing = table.width / Mathf.Max(1, curios.Count);
            float size = Mathf.Min(CurioSize, 0.8f * spacing);
            for (int i = 0; i < curios.Count; i++)
            {
                var center = new Vector2(table.xMin + (i + 0.5f) * spacing, table.center.y);
                var area = new Rect(center - 0.5f * size * Vector2.one, size * Vector2.one);
                curioSprites.Add(Draw("Curio", area, CurioColor, CurioOrder).gameObject);
                spots.Add(new ShopSpot(ShopSpotKind.Curio, area, CurioOrder, curios[i]));
            }
        }

        /// <summary>In the evening the shop is dark, except for the lamp beside the bed.</summary>
        public void SetEvening(bool isEvening)
        {
            evening.SetActive(isEvening);
            flame.SetActive(isEvening);
        }

        public void PutOutLamp() => flame.SetActive(false);

        /// <summary>The spot at a position in the world, or null. A curio comes before the furniture under it.</summary>
        public ShopSpot SpotAt(Vector2 position) => spots
            .Where(spot => spot.Area.Contains(position))
            .OrderByDescending(spot => spot.SortingOrder)
            .FirstOrDefault();

        private void DrawBedside()
        {
            Draw("Screen", screen, WoodColor, FurnitureOrder);
            Draw("Bed", bed, WoodColor, FurnitureOrder);

            Rect sheet = Inset(bed, 0.1f);
            Draw("Blanket", sheet, BlanketColor, FurnitureOrder + 1);
            var pillow = new Rect(sheet.xMin + 0.2f, sheet.yMax - 0.6f, sheet.width - 0.4f, 0.45f);
            Draw("Pillow", pillow, PillowColor, FurnitureOrder + 2);
            Draw("Lamp", new Rect(lamp - new Vector2(0.15f, 0.3f), new Vector2(0.3f, 0.3f)), WoodColor, FurnitureOrder);
        }

        private void DrawFlame()
        {
            SpriteRenderer sprite = PlaceholderSprite.Create("Flame", transform, lamp, new Vector2(0.4f, 0.5f),
                FlameColor, EveningOrder + 2);
            sprite.sprite = PlaceholderSprite.Flame;
            flame = sprite.gameObject;

            // Counts in the size of the flame, because it goes out with it.
            for (int ring = 1; ring <= 3; ring++)
            {
                PlaceholderSprite.Create("Glow", flame.transform, new Vector2(0f, 0.3f), new Vector2(2f, 1.6f) * ring,
                    GlowColor, EveningOrder + 1);
            }
        }

        private ShopSpot AddSpot(ShopSpotKind kind, Rect area)
        {
            var spot = new ShopSpot(kind, area, FurnitureOrder);
            spots.Add(spot);
            return spot;
        }

        private SpriteRenderer Draw(string label, Rect area, Color color, int sortingOrder) =>
            PlaceholderSprite.Create(label, transform, area.center, area.size, color, sortingOrder);

        private static Rect Inset(Rect rect, float border) =>
            new Rect(rect.position + border * Vector2.one, rect.size - 2f * border * Vector2.one);
    }
}
