using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>Locks the view to the room the player is in, and slides it when the player changes room.</summary>
    public sealed class DungeonCamera : MonoBehaviour
    {
        [SerializeField] private DungeonMap map;
        [SerializeField] private PlayerMovement player;
        [SerializeField] private Transform view;
        [Tooltip("From the center of the room to the center of the view. Leaves space for the beat bar.")]
        [SerializeField] private Vector2 offset = new Vector2(0f, -0.6f);
        [SerializeField, Min(0.01f)] private float slideSeconds = 0.25f;

        private Vector2Int previousRoom;
        private Vector3 slideFrom;
        private float slideProgress = 1f;

        public Vector2Int Room { get; private set; }

        private void Start()
        {
            Room = map.Layout.RoomOf(map.Layout.Start);
            foreach (Vector2Int room in map.Layout.Rooms)
                map.SetRoomVisible(room, room == Room);
            view.position = PositionFor(Room);
        }

        private void LateUpdate()
        {
            Vector2Int room = map.Layout.RoomOf(player.Cell);
            if (room != Room)
                SlideTo(room);

            if (slideProgress >= 1f)
                return;

            slideProgress = Mathf.Min(1f, slideProgress + Time.deltaTime / slideSeconds);
            view.position = Vector3.Lerp(slideFrom, PositionFor(Room), Mathf.SmoothStep(0f, 1f, slideProgress));
            if (slideProgress >= 1f)
                map.SetRoomVisible(previousRoom, false);
        }

        private void SlideTo(Vector2Int room)
        {
            // Changing room again during a slide leaves the room of the slide before.
            if (slideProgress < 1f)
                map.SetRoomVisible(previousRoom, false);

            previousRoom = Room;
            Room = room;
            map.SetRoomVisible(room, true);
            slideFrom = view.position;
            slideProgress = 0f;
        }

        private Vector3 PositionFor(Vector2Int room)
        {
            Vector3 position = map.RoomCenter(room) + (Vector3)offset;
            position.z = view.position.z;
            return position;
        }
    }
}
