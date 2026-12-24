#if UNITY_EDITOR
using System;
using System.Collections;
using EldritchShop.Dungeon;
using EldritchShop.Rhythm;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    [Category("Rhythm")]
    public sealed class RhythmTestRoomTests : SilentTests
    {
        private const string ScenePath = "Assets/Scenes/Test/RhythmTestRoom.unity";

        private BeatClock clock;
        private PlayerMovement player;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            clock = UnityEngine.Object.FindFirstObjectByType<BeatClock>();
            player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
            yield return WaitForBeat(1);
        }

        [UnityTest]
        public IEnumerator OnBeatMovesExactlyOneTile()
        {
            Vector2Int start = player.Cell;
            Vector3 startPosition = player.transform.position;

            MoveAttempt attempt = player.TryMove(Vector2Int.right, RealtimeOfNearestBeat());
            Assert.That(attempt.Result, Is.EqualTo(MoveResult.Moved));
            Assert.That(player.Cell, Is.EqualTo(start + Vector2Int.right));

            yield return new WaitForSeconds(0.3f);
            Assert.That(Vector3.Distance(player.transform.position, startPosition + Vector3.right),
                Is.LessThan(0.001f));
        }

        [UnityTest]
        public IEnumerator OffBeatDoesNotMove()
        {
            Vector2Int start = player.Cell;

            double halfBeat = clock.Map.SecondsPerBeat / 2;
            MoveAttempt attempt = player.TryMove(Vector2Int.right, RealtimeOfNearestBeat() - halfBeat * 0.9);

            Assert.That(attempt.Result, Is.EqualTo(MoveResult.OffBeat));
            Assert.That(player.Cell, Is.EqualTo(start));
            yield break;
        }

        [UnityTest]
        public IEnumerator OneBeatAllowsOneMove()
        {
            double beat = RealtimeOfNearestBeat();

            Assert.That(player.TryMove(Vector2Int.right, beat).Result, Is.EqualTo(MoveResult.Moved));
            Assert.That(player.TryMove(Vector2Int.right, beat).Result, Is.EqualTo(MoveResult.BeatAlreadyUsed));
            yield break;
        }

        [UnityTest]
        public IEnumerator WallsStopThePlayer()
        {
            int moves = 0;
            for (int i = 0; i < 20; i++)
            {
                MoveAttempt attempt = player.TryMove(Vector2Int.left, RealtimeOfNearestBeat());
                if (attempt.Result == MoveResult.Blocked)
                {
                    Assert.That(moves, Is.GreaterThan(0));
                    yield break;
                }

                Assert.That(attempt.Result, Is.EqualTo(MoveResult.Moved));
                moves++;
                yield return WaitForBeat(attempt.Judgement.Beat + 1);
            }

            Assert.Fail("The player never reached a wall.");
        }

        [UnityTest]
        public IEnumerator ClockStaysInStepWithTheAudio()
        {
            const int sampleRate = 44100;
            AudioClip clip = AudioClip.Create("Silent track", sampleRate * 30, 1, sampleRate, false);
            clock.Play(clip, new BeatMap(137, 0.1));
            AudioSource source = clock.GetComponent<AudioSource>();

            yield return new WaitForSecondsRealtime(8f);

            // The playback position moves in steps of one audio buffer, so allow for that.
            double audioBeat = clock.Map.BeatAt((double)source.timeSamples / sampleRate);
            double difference = Math.Abs(clock.CurrentBeat - audioBeat) * clock.Map.SecondsPerBeat;
            UnityEngine.Object.Destroy(clip);
            Assert.That(difference, Is.LessThan(0.05));
        }

        private double RealtimeOfNearestBeat()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            return now - clock.Judge(now).Offset;
        }

        private IEnumerator WaitForBeat(int beat)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (clock.CurrentBeat < beat)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The beat clock is not running.");
                yield return null;
            }
        }
    }
}
#endif
