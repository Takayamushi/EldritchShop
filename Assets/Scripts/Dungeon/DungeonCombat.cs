using System;
using System.Collections.Generic;
using EldritchShop.Rhythm;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Gives the enemies of the player's room their turns, and eliminates them. A move on the beat does that when it
    /// brings the player onto a strike tile right beside an enemy, or from a strike tile straight into one.
    /// Hears of each move before PlayerHealth does, so an eliminated enemy cannot hurt anymore.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class DungeonCombat : MonoBehaviour
    {
        // Between beats, enemies arrive before the earliest input that counts for the next beat.
        private const float SlideInBeats = 0.25f;

        [SerializeField] private DungeonMap map;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private BeatClock clock;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private readonly List<Enemy> struck = new List<Enemy>();
        private AudioSource source;
        private AudioClip strikeSound;
        private Vector2Int playerCell;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;

            // A bright note that falls away.
            strikeSound = PlaceholderSound.Create("Strike", 0.35f, time =>
                Math.Sin(2 * Math.PI * (1100 - 1200 * time) * time) * Math.Exp(-time * 12) * 0.8);
        }

        private void OnEnable()
        {
            movement.MoveAttempted += HandleMove;
            clock.BeatReached += HandleBeat;
            clock.MiddleReached += HandleMiddle;
        }

        private void OnDisable()
        {
            movement.MoveAttempted -= HandleMove;
            clock.BeatReached -= HandleBeat;
            clock.MiddleReached -= HandleMiddle;
        }

        private void Start()
        {
            playerCell = movement.Cell;
            ShowWhatComesNext();
        }

        private void OnDestroy() => Destroy(strikeSound);

        private void HandleMove(MoveAttempt attempt)
        {
            if (attempt.Result != MoveResult.Moved)
                return;

            Vector2Int from = playerCell;
            playerCell = movement.Cell;
            if (map.Layout.RoomOf(from) != map.Layout.RoomOf(playerCell))
            {
                foreach (Enemy enemy in map.Enemies)
                {
                    if (IsInPlayersRoom(enemy))
                        enemy.StartOver();
                }
            }

            Strike(from);
            ShowWhatComesNext();
        }

        private void HandleBeat(int beat)
        {
            foreach (Enemy enemy in map.Enemies)
            {
                if (IsInPlayersRoom(enemy))
                    enemy.Bounce();
            }
        }

        private void HandleMiddle(int beat)
        {
            foreach (Enemy enemy in map.Enemies)
            {
                if (IsInPlayersRoom(enemy))
                    enemy.TakeTurn(playerCell, SlideInBeats * (float)clock.Map.SecondsPerBeat);
            }

            ShowWhatComesNext();
        }

        private void Strike(Vector2Int from)
        {
            struck.Clear();
            foreach (Enemy enemy in map.Enemies)
            {
                if (map.Layout.Strikes(from, playerCell, enemy.Cell))
                    struck.Add(enemy);
            }

            foreach (Enemy enemy in struck)
            {
                map.RemoveEnemy(enemy);
                enemy.Vanish();
            }

            if (struck.Count > 0)
                source.PlayOneShot(strikeSound, volume);
        }

        private void ShowWhatComesNext()
        {
            map.LightStrikeTiles();
            foreach (Enemy enemy in map.Enemies)
            {
                if (IsInPlayersRoom(enemy))
                    enemy.LookAhead(playerCell);
            }
        }

        private bool IsInPlayersRoom(Enemy enemy) =>
            map.Layout.RoomOf(enemy.Cell) == map.Layout.RoomOf(playerCell);
    }
}
