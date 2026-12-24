using System;
using System.Collections.Generic;
using EldritchShop.Rhythm;
using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>One night's visit to a dungeon. It ends when the player dies or reaches the exit.</summary>
    public sealed class DungeonRun : MonoBehaviour
    {
        [SerializeField] private DungeonMap map;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private BeatClock clock;

        private readonly List<CurioData> foundCurios = new List<CurioData>();
        private Vector2Int room;

        public event Action<CurioData> CurioFound;

        public event Action Ended;

        /// <summary>The player went through a door.</summary>
        public event Action RoomLeft;

        /// <summary>The player keeps these however the visit ends.</summary>
        public IReadOnlyList<CurioData> FoundCurios => foundCurios;

        private void OnEnable()
        {
            health.Died += End;
            movement.MoveAttempted += CheckTile;
        }

        private void OnDisable()
        {
            health.Died -= End;
            movement.MoveAttempted -= CheckTile;
        }

        private void Start() => room = map.Layout.RoomOf(movement.Cell);

        /// <summary>Starts the visit in another room than usual. Call it before the first frame.</summary>
        /// <param name="cellInRoom">Counted from the bottom left of the room.</param>
        public void StartIn(Vector2Int startRoom, Vector2Int cellInRoom) =>
            movement.PlaceAt(startRoom * map.Layout.RoomSize + cellInRoom);

        /// <summary>Leaves out curios, such as those that the player collected on an earlier night.</summary>
        public void RemoveCurios(Predicate<CurioData> shouldRemove) => map.RemoveCurios(shouldRemove);

        /// <summary>The player can no longer move or get hurt, and the beat stops.</summary>
        public void Stop()
        {
            movement.enabled = false;
            health.enabled = false;
            clock.Stop();
        }

        private void CheckTile(MoveAttempt attempt)
        {
            if (attempt.Result != MoveResult.Moved)
                return;

            CurioData curio = map.TakeCurio(movement.Cell);
            if (curio != null)
            {
                foundCurios.Add(curio);
                CurioFound?.Invoke(curio);
            }

            if (map.Layout.TileAt(movement.Cell) == DungeonTile.Exit)
                End();

            Vector2Int newRoom = map.Layout.RoomOf(movement.Cell);
            if (newRoom != room)
            {
                room = newRoom;
                RoomLeft?.Invoke();
            }
        }

        private void End() => Ended?.Invoke();
    }
}
