using System;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>One night's visit to a dungeon. It ends when the player dies or reaches the exit.</summary>
    public sealed class DungeonRun : MonoBehaviour
    {
        [SerializeField] private DungeonMap map;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerHealth health;

        public event Action Ended;

        private void OnEnable()
        {
            health.Died += End;
            movement.MoveAttempted += CheckExit;
        }

        private void OnDisable()
        {
            health.Died -= End;
            movement.MoveAttempted -= CheckExit;
        }

        /// <summary>The player can no longer move or get hurt.</summary>
        public void Stop()
        {
            movement.enabled = false;
            health.enabled = false;
        }

        private void CheckExit(MoveAttempt attempt)
        {
            if (attempt.Result == MoveResult.Moved && map.Layout.TileAt(movement.Cell) == DungeonTile.Exit)
                End();
        }

        private void End() => Ended?.Invoke();
    }
}
