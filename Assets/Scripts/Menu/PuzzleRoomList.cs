using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Menu
{
    /// <summary>A puzzle room that can be played on its own.</summary>
    [Serializable]
    public sealed class PuzzleRoomEntry
    {
        [SerializeField] private string displayName;
        [Tooltip("The dungeon scene that holds the room.")]
        [SerializeField] private string scene;
        [Tooltip("The position of the room on the grid of rooms.")]
        [SerializeField] private Vector2Int room;
        [Tooltip("The door tile the player starts on, counted from the bottom left of the room.")]
        [SerializeField] private Vector2Int entrance;

        public string DisplayName => displayName;
        public string Scene => scene;
        public Vector2Int Room => room;
        public Vector2Int Entrance => entrance;
    }

    /// <summary>The rooms to pick from in the Puzzle Room Tester. Add each new puzzle room here.</summary>
    [CreateAssetMenu(menuName = "Eldritch Shop/Puzzle Room List")]
    public sealed class PuzzleRoomList : ScriptableObject
    {
        [SerializeField] private PuzzleRoomEntry[] rooms = Array.Empty<PuzzleRoomEntry>();

        public IReadOnlyList<PuzzleRoomEntry> Rooms => rooms;
    }
}
