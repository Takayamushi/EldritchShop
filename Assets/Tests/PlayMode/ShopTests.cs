#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Game;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    public sealed class ShopTests : SilentTests
    {
        private readonly List<CurioData> createdCurios = new List<CurioData>();
        private readonly List<InputDevice> devices = new List<InputDevice>();
        private GameFlow flow;
        private ShopView shop;
        private ShopSelection selection;
        private ShopDay day;
        private FallingAsleep fallingAsleep;
        private float timeScale;
        private InputSettings.BackgroundBehavior backgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode editorInputBehavior;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            timeScale = Time.timeScale;
            backgroundBehavior = InputSystem.settings.backgroundBehavior;
            editorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Main.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Object.FindFirstObjectByType<PlaceholderMenu>().Choose(0);
            flow = Object.FindFirstObjectByType<GameFlow>();
            yield return WaitForScene();
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = timeScale;
            foreach (InputDevice device in devices)
                InputSystem.RemoveDevice(device);
            devices.Clear();
            InputSystem.settings.backgroundBehavior = backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBehavior;

            foreach (CurioData curio in createdCurios)
                Object.Destroy(curio);
            createdCurios.Clear();
        }

        [UnityTest]
        public IEnumerator TheShopFitsInTheLockedView()
        {
            yield return EnterShop();
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position;

            // The shop is laid out for a wide screen, whatever the size of the test runner's window.
            camera.aspect = 16f / 9f;
            Rect floor = shop.Floor;
            var corners = new[]
            {
                floor.min, floor.max, new Vector2(floor.xMin, floor.yMax), new Vector2(floor.xMax, floor.yMin)
            };
            foreach (Vector2 corner in corners)
            {
                Vector3 seen = camera.WorldToViewportPoint(corner);
                Assert.That(seen.x, Is.InRange(0f, 1f), $"The corner {corner} is out of view.");
                Assert.That(seen.y, Is.InRange(0f, 1f), $"The corner {corner} is out of view.");
            }

            camera.ResetAspect();

            Assert.That(shop.Spots.Any(spot => spot.Kind == ShopSpotKind.Shelf), "There are no shelves.");
            Assert.That(shop.Spots, Does.Contain(shop.Door));
            Assert.That(shop.Spots, Does.Contain(shop.Bed));
            AssertIsOnTheFloor(shop.CustomerArea);
            foreach (ShopSpot spot in shop.Spots)
            {
                AssertIsOnTheFloor(spot.Area);
                Assert.That(spot.Area.Overlaps(shop.CustomerArea), Is.False,
                    $"A {spot.Kind} stands where customers do.");
            }

            ChooseUntilClosed();
            yield return null;
            Assert.That(camera.transform.position, Is.EqualTo(position));
        }

        [UnityTest]
        public IEnumerator TheUsualChoicesLeadThroughTheDay()
        {
            yield return EnterShop();
            var phases = new[]
            {
                GamePhase.Preparation, GamePhase.OpenShop,
                GamePhase.CustomerInteraction, GamePhase.OpenShop,
                GamePhase.CustomerInteraction, GamePhase.OpenShop,
                GamePhase.Closed
            };

            for (int i = 0; i < phases.Length; i++)
            {
                if (i > 0)
                {
                    selection.Choose();
                    yield return null;
                }

                bool isClosed = phases[i] == GamePhase.Closed;
                Assert.That(flow.Cycle.Phase, Is.EqualTo(phases[i]));
                Assert.That(selection.Current, Is.SameAs(isClosed ? shop.Bed : shop.Door));
                Assert.That(shop.IsEvening, Is.EqualTo(isClosed));
                Assert.That(shop.IsLampLit, Is.EqualTo(isClosed));
            }
        }

        [UnityTest]
        public IEnumerator ChoosingTheBedAfterClosingStartsTheNextNight()
        {
            yield return EnterShop();
            ChooseUntilClosed();

            selection.Select(shop.Bed);
            selection.Choose();
            yield return null;
            Assert.That(selection.enabled, Is.False);
            Assert.That(shop.IsLampLit, Is.False);
            Assert.That(fallingAsleep.Line, Is.Not.Empty);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));

            Time.timeScale = 10f;
            float deadline = Time.realtimeSinceStartup + 30f;
            while (flow.Cycle.Phase != GamePhase.Exploration || flow.IsLoading)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The player did not fall asleep.");
                yield return null;
            }

            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(2));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Dungeon"));
        }

        [UnityTest]
        public IEnumerator TheBedDoesNothingBeforeClosing()
        {
            yield return EnterShop();

            selection.Select(shop.Bed);
            selection.Choose();
            yield return WaitFrames(3);

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(selection.enabled, Is.True);
            Assert.That(fallingAsleep.Line, Is.Empty);
        }

        [UnityTest]
        public IEnumerator TheDoorDoesNothingAfterClosing()
        {
            yield return EnterShop();
            ChooseUntilClosed();

            selection.Select(shop.Door);
            selection.Choose();
            yield return WaitFrames(3);

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));
        }

        [UnityTest]
        public IEnumerator CuriosInStorageLieOnTheTableUnidentified()
        {
            CurioItem[] items = CreateCurios(3);
            foreach (CurioItem item in items)
                flow.Storage.Add(item);
            yield return EnterShop();

            ShopSpot[] curios = shop.Spots.Where(spot => spot.Kind == ShopSpotKind.Curio).ToArray();
            Assert.That(curios.Select(spot => spot.Curio), Is.EqualTo(items));
            for (int i = 0; i < curios.Length; i++)
            {
                AssertIsOnTheFloor(curios[i].Area);
                for (int j = i + 1; j < curios.Length; j++)
                    Assert.That(curios[i].Area.Overlaps(curios[j].Area), Is.False, "Two curios overlap.");
            }

            selection.Select(curios[1]);
            Assert.That(day.Text, Is.EqualTo("Unidentified curio"));
        }

        [UnityTest]
        public IEnumerator EverySpotCanBeReachedWithTheArrowKeys()
        {
            yield return EnterShop();
            var directions = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

            foreach (int curioCount in new[] { 0, 3 })
            {
                shop.ShowCurios(CreateCurios(curioCount));
                var reached = new HashSet<ShopSpot> { shop.Door };
                var open = new Queue<ShopSpot>(reached);
                while (open.Count > 0)
                {
                    ShopSpot current = open.Dequeue();
                    foreach (Vector2 direction in directions)
                    {
                        ShopSpot next = SpotNavigation.Next(shop.Spots, current, direction);
                        if (reached.Add(next))
                            open.Enqueue(next);
                    }
                }

                string missed = string.Join(", ", shop.Spots.Where(spot => !reached.Contains(spot))
                    .Select(spot => $"{spot.Kind} at {spot.Area.center}"));
                Assert.That(missed, Is.Empty, $"With {curioCount} curios.");
            }
        }

        [UnityTest]
        public IEnumerator AGamepadAndAMouseCanUseTheShop()
        {
            // Tests run in batch mode, where the game never has the focus.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return EnterShop();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            devices.Add(gamepad);
            var mouse = InputSystem.AddDevice<Mouse>();
            devices.Add(mouse);
            yield return WaitFrames(2);

            yield return Send(gamepad, new GamepadState(GamepadButton.DpadUp));
            Assert.That(selection.Current, Is.Not.SameAs(shop.Door), "The d-pad did not move the selection.");
            yield return Send(gamepad, new GamepadState());

            selection.Select(shop.Door);
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            yield return Send(gamepad, new GamepadState());

            yield return Send(mouse, MouseAt(shop.Bed.Area.center));
            Assert.That(selection.Current, Is.SameAs(shop.Bed));

            var emptyFloor = new Vector2(3.5f, -3f);
            Assert.That(shop.SpotAt(emptyFloor), Is.Null);
            yield return Send(mouse, MouseAt(emptyFloor));
            yield return Send(mouse, MouseAt(emptyFloor).WithButton(MouseButton.Left));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(selection.Current, Is.SameAs(shop.Bed));
            yield return Send(mouse, MouseAt(emptyFloor));

            yield return Send(mouse, MouseAt(shop.Door.Area.center));
            yield return Send(mouse, MouseAt(shop.Door.Area.center).WithButton(MouseButton.Left));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
            yield return Send(mouse, MouseAt(shop.Door.Area.center));
        }

        /// <summary>Ends the first night and stops on the morning after it.</summary>
        private IEnumerator EnterShop()
        {
            flow.Advance();
            yield return WaitForScene();
            flow.Advance();
            yield return WaitForScene();

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            shop = Object.FindFirstObjectByType<ShopView>();
            selection = Object.FindFirstObjectByType<ShopSelection>();
            day = Object.FindFirstObjectByType<ShopDay>();
            fallingAsleep = Object.FindFirstObjectByType<FallingAsleep>();
        }

        private IEnumerator WaitForScene()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            do
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The scene did not load.");
                yield return null;
            }
            while (flow.IsLoading);
        }

        private void ChooseUntilClosed()
        {
            // A day has six choices before the shop is closed.
            for (int i = 0; i < 6; i++)
                selection.Choose();
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));
        }

        private CurioItem[] CreateCurios(int count)
        {
            var items = new CurioItem[count];
            for (int i = 0; i < count; i++)
            {
                var data = ScriptableObject.CreateInstance<CurioData>();
                createdCurios.Add(data);
                items[i] = new CurioItem(data);
            }

            return items;
        }

        private void AssertIsOnTheFloor(Rect area)
        {
            const float tolerance = 0.001f;
            Rect floor = shop.Floor;
            bool isInside = area.xMin >= floor.xMin - tolerance && area.xMax <= floor.xMax + tolerance
                && area.yMin >= floor.yMin - tolerance && area.yMax <= floor.yMax + tolerance;
            Assert.That(isInside, $"{area} is not on the floor {floor}.");
        }

        private static MouseState MouseAt(Vector2 position) =>
            new MouseState { position = Camera.main.WorldToScreenPoint(position) };

        private static IEnumerator Send<TState>(InputDevice device, TState state)
            where TState : struct, IInputStateTypeInfo
        {
            InputSystem.QueueStateEvent(device, state);
            yield return WaitFrames(2);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }
    }
}
#endif
