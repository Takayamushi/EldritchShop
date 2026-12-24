using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>Builds one room out of placeholder tiles, centered on this object. A tile is one unit.</summary>
    public sealed class Room : MonoBehaviour
    {
        [SerializeField, TextArea(5, 20)] private string layout;
        [SerializeField] private Color floorColor = new Color(0.20f, 0.19f, 0.30f);
        [SerializeField] private Color floorAlternateColor = new Color(0.23f, 0.22f, 0.34f);
        [SerializeField] private Color wallColor = new Color(0.08f, 0.07f, 0.13f);

        public RoomLayout Layout { get; private set; }

        private void Awake()
        {
            Layout = RoomLayout.Parse(layout);

            for (int x = 0; x < Layout.Width; x++)
            {
                for (int y = 0; y < Layout.Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    Color floor = (x + y) % 2 == 0 ? floorColor : floorAlternateColor;
                    PlaceholderSprite.Create($"Tile {x},{y}", transform, CellToLocal(cell), Vector2.one,
                        Layout.IsWalkable(cell) ? floor : wallColor, 0);
                }
            }
        }

        public Vector3 CellToWorld(Vector2Int cell) => transform.TransformPoint(CellToLocal(cell));

        private Vector2 CellToLocal(Vector2Int cell) =>
            new Vector2(cell.x - (Layout.Width - 1) / 2f, cell.y - (Layout.Height - 1) / 2f);
    }
}
