using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>Locks the view to the room the player is in, and slides it when the player changes room.</summary>
    public sealed class DungeonCamera : MonoBehaviour
    {
        [SerializeField] private DungeonMap map;
        [SerializeField] private PlayerMovement player;
        [SerializeField] private Transform view;
        [SerializeField] private LookAndSoundData look;

        private Vector2Int previousRoom;
        private Vector3 slideFrom;
        private float slideProgress = 1f;

        public Vector2Int Room { get; private set; }

        private void Start()
        {
            Room = map.Layout.RoomOf(player.Cell);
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

            slideProgress = Mathf.Min(1f, slideProgress + Time.deltaTime / look.CameraSlideSeconds);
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
            Vector3 position = map.RoomCenter(room) + (Vector3)look.CameraOffset;
            position.z = view.position.z;
            return position;
        }
    }
}
