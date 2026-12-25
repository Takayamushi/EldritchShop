#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using EldritchShop.Dungeon;
using EldritchShop.Game;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    /// <summary>
    /// Not a check of a change: plays one day and one night at the game's own speed and records them to
    /// Recordings/playthrough.mp4. It only runs when asked for, and needs a visible Game view.
    /// </summary>
    [Explicit]
    [Category("Video")]
    public sealed class PlaythroughVideo
    {
        private const int Width = 1920;
        private const int Height = 1080;

        private Keyboard keyboard;
        private VideoRecorder recorder;
        private GameFlow flow;
        private InputSettings.BackgroundBehavior backgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode editorInputBehavior;
        private bool runInBackground;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            backgroundBehavior = InputSystem.settings.backgroundBehavior;
            editorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            runInBackground = Application.runInBackground;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            keyboard = InputSystem.AddDevice<Keyboard>();
            // A new game, whatever the player has saved.
            EldritchShop.Game.SaveFile.FolderOverride =
                System.IO.Path.Combine(Application.temporaryCachePath, "video-save");
            System.IO.Directory.CreateDirectory(EldritchShop.Game.SaveFile.FolderOverride);
            System.IO.File.Delete(EldritchShop.Game.SaveFile.FilePath);

            EditorApplication.ExecuteMenuItem("Window/General/Game");
            PlayModeWindow.SetCustomRenderingResolution(Width, Height, "Playthrough video");
            yield return Pause(1f);

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Main.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
        }

        [TearDown]
        public void Restore()
        {
            // Also after a failure, so that the video shows what happened.
            if (recorder != null)
                recorder.Finish();
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBehavior;
            Application.runInBackground = runInBackground;
            EldritchShop.Game.SaveFile.FolderOverride = null;
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator RecordOneDayAndNight()
        {
            recorder = VideoRecorder.Record(System.IO.Path.GetFullPath("Recordings/playthrough.mp4"), Width, Height);
            yield return Pause(2.5f);
            yield return Press(Key.Enter);
            flow = Object.FindFirstObjectByType<GameFlow>();
            yield return WaitUntil(() => !flow.IsLoading);

            yield return Day();
            yield return Night();

            // The next morning, with the finds on the counter.
            yield return Pause(4f);
            yield return Press(Key.Enter);
            yield return WaitUntil(() => flow.Cycle.Phase == GamePhase.Preparation && !flow.IsLoading);
            yield return Pause(5f);
        }

        private IEnumerator Day()
        {
            var shop = Object.FindFirstObjectByType<ShopView>();
            var selection = Object.FindFirstObjectByType<ShopSelection>();
            var panel = Object.FindFirstObjectByType<CurioPanel>();
            var conversation = Object.FindFirstObjectByType<ConversationBox>();
            var summary = Object.FindFirstObjectByType<DaySummary>();
            yield return Pause(4f);

            // A closer look at one of the curios for sale.
            yield return Press(Key.LeftArrow);
            if (selection.Current.Kind != ShopSpotKind.Curio)
                selection.Select(shop.Spots.First(spot => spot.Kind == ShopSpotKind.Curio));
            yield return Pause(1.5f);
            yield return Press(Key.Enter);
            Assert.That(panel.IsOpen, Is.True);
            yield return Pause(6f);
            yield return Press(Key.Enter);
            yield return Pause(1f);
            yield return Press(Key.RightArrow);
            if (selection.Current != shop.Counter)
                selection.Select(shop.Counter);
            yield return Pause(1.5f);
            yield return Press(Key.Enter);

            int customers = flow.Day.CustomersOfDay().Length;
            for (int customer = 0; customer < customers; customer++)
            {
                yield return WaitUntil(() => conversation.IsOpen);
                yield return HearOut(conversation);
                if (customer == 0)
                {
                    // Looks around first, then talks again.
                    yield return Press(Key.Enter);
                    yield return Pause(2.5f);
                    yield return Press(Key.Enter);
                    yield return Pause(3f);
                }
                else
                {
                    yield return Press(Key.RightArrow);
                    yield return Pause(1f);
                }

                yield return Press(Key.Enter);
                Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            }

            yield return WaitUntil(() => summary.IsOpen);
            yield return Pause(4f);
            yield return Press(Key.Enter);
            yield return WaitUntil(() => selection.enabled);
            yield return Pause(2.5f);
            yield return Press(Key.Enter);
            yield return WaitUntil(() => flow.Cycle.Phase == GamePhase.Exploration && !flow.IsLoading);
            yield return null;
        }

        private IEnumerator Night()
        {
            var walker = new DungeonWalker();
            var map = Object.FindFirstObjectByType<DungeonMap>();
            var health = Object.FindFirstObjectByType<PlayerHealth>();
            var puzzles = Object.FindObjectsByType<RoomPuzzle>(FindObjectsSortMode.None);
            Vector2Int size = walker.Layout.RoomSize;
            yield return walker.WaitForBeats(4);

            // The enemy on a route: waits beside the marked tile, and steps onto the enemy there.
            var routeRoom = new Vector2Int(1, 1);
            Enemy guard = map.Enemies.Single(enemy => walker.Layout.RoomOf(enemy.Cell) == routeRoom);
            yield return walker.WalkTo(routeRoom * size + new Vector2Int(5, 2));
            yield return WaitForWeakness(walker, guard);
            yield return walker.Move(Vector2Int.up);
            Assert.That(map.Enemies, Has.No.Member(guard));

            // The follower: lures it onto a marked tile.
            var followerRoom = new Vector2Int(2, 1);
            Enemy follower = map.Enemies.Single(enemy => walker.Layout.RoomOf(enemy.Cell) == followerRoom);
            yield return walker.WalkTo(followerRoom * size + new Vector2Int(3, 2));
            yield return WaitForWeakness(walker, follower);
            yield return walker.Move(follower.Cell - walker.Player.Cell);
            Assert.That(map.Enemies, Is.Empty);

            // The walker solves a puzzle as soon as it is in its room.
            foreach (RoomPuzzle puzzle in puzzles)
            {
                Vector2Int inside = puzzle.Room * size + new Vector2Int(5, 3);
                while (!puzzle.IsSolved)
                    yield return walker.StepTowards(inside);
            }

            // From the last to the first, because the way from the first to the second leads over the exit.
            for (int i = walker.Layout.CurioSpots.Count - 1; i >= 0; i--)
                yield return walker.WalkTo(walker.Layout.CurioSpots[i]);
            yield return walker.WalkTo(walker.FindTile(DungeonTile.Exit));

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.RewardOverview));
            Assert.That(puzzles.Length, Is.EqualTo(3));
            Assert.That(puzzles.All(puzzle => puzzle.IsSolved), Is.True);
            Assert.That(flow.LastFinds.Count, Is.EqualTo(3));
            Assert.That(health.Current, Is.EqualTo(health.Max));
        }

        private static IEnumerator WaitForWeakness(DungeonWalker walker, Enemy enemy)
        {
            for (int beats = 0; !enemy.IsWeak; beats++)
            {
                Assert.That(beats, Is.LessThan(60), "The enemy never became weak.");
                yield return walker.WaitForBeats(1);
            }
        }

        private IEnumerator HearOut(ConversationBox conversation)
        {
            while (!conversation.IsAtLastLine)
            {
                yield return Pause(ReadingSeconds(conversation.Text));
                yield return Press(Key.Enter);
            }

            yield return Pause(ReadingSeconds(conversation.Text));
        }

        private static float ReadingSeconds(string text) => 1.5f + 0.035f * text.Length;

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private static IEnumerator Pause(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 60f;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The game did not go on.");
                yield return null;
            }
        }
    }
}
#endif
