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
        private BedroomView bedroom;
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
        public IEnumerator TheSellerLooksOutBetweenTheShelves()
        {
            EnterShop();
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position;

            // The shop is laid out for a wide screen, whatever the size of the test runner's window.
            camera.aspect = 16f / 9f;
            foreach (ShopSpot spot in shop.Spots)
            {
                foreach (Vector2 corner in spot.Corners)
                {
                    Vector3 seen = camera.WorldToViewportPoint(corner);
                    Assert.That(seen.x, Is.InRange(0f, 1f), $"The corner {corner} is out of view.");
                    Assert.That(seen.y, Is.InRange(0f, 1f), $"The corner {corner} is out of view.");
                }
            }

            camera.ResetAspect();

            Rect opening = shop.Counter.Area;
            Assert.That(shop.Spots, Does.Contain(shop.Counter));
            // A customer comes to the counter, straight ahead of the player.
            Assert.That(opening.center.x, Is.EqualTo(0f).Within(0.001f));
            ShopSpot[] shelves = shop.Spots.Where(spot => spot.Kind == ShopSpotKind.Shelf).ToArray();
            int left = shelves.Count(spot => spot.Area.xMax <= opening.xMin);
            int right = shelves.Count(spot => spot.Area.xMin >= opening.xMax);
            Assert.That(left, Is.GreaterThan(0), "There are no shelves on the left.");
            Assert.That(right, Is.EqualTo(left));
            Assert.That(shelves.Any(spot => spot.Area.Overlaps(opening)), Is.False, "A shelf stands where customers do.");

            ChooseUntilClosed();
            yield return null;
            Assert.That(camera.transform.position, Is.EqualTo(position));
            yield return GoToBedroom();
            Assert.That(camera.transform.position, Is.EqualTo(position));
        }

        [UnityTest]
        public IEnumerator TheUsualChoicesLeadThroughTheDay()
        {
            EnterShop();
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

                GamePhase phase = phases[i];
                Assert.That(flow.Cycle.Phase, Is.EqualTo(phase));
                Assert.That(shop.IsOpen,
                    Is.EqualTo(phase != GamePhase.Preparation && phase != GamePhase.Closed), $"In {phase}.");
                Assert.That(shop.HasCustomer, Is.EqualTo(phase == GamePhase.CustomerInteraction), $"In {phase}.");
                if (phase != GamePhase.Closed)
                    Assert.That(selection.Current, Is.SameAs(shop.Counter));
            }
        }

        [UnityTest]
        public IEnumerator ClosingLeadsToTheBedroom()
        {
            EnterShop();
            ChooseUntilClosed();
            Assert.That(selection.enabled, Is.False);
            yield return null;
            Assert.That(selection.enabled, Is.False);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));

            yield return GoToBedroom();

            Assert.That(bedroom.gameObject.activeInHierarchy, Is.True);
            Assert.That(shop.gameObject.activeInHierarchy, Is.False);
            Assert.That(bedroom.IsLampLit, Is.True);
            Assert.That(selection.Current, Is.SameAs(bedroom.Bed));
            Assert.That(selection.enabled, Is.True);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));
        }

        [UnityTest]
        public IEnumerator ChoosingTheBedStartsTheNight()
        {
            EnterShop();
            ChooseUntilClosed();
            yield return GoToBedroom();

            selection.Choose();
            yield return null;
            Assert.That(selection.enabled, Is.False);
            Assert.That(bedroom.IsLampLit, Is.False);
            Assert.That(fallingAsleep.Line, Is.Not.Empty);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));

            Time.timeScale = 10f;
            float deadline = Time.realtimeSinceStartup + 30f;
            while (flow.Cycle.Phase != GamePhase.Exploration || flow.IsLoading)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The player did not fall asleep.");
                yield return null;
            }

            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(1));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Dungeon"));
        }

        [UnityTest]
        public IEnumerator ChoosingAShelfDoesNothing()
        {
            EnterShop();

            selection.Select(shop.Spots.First(spot => spot.Kind == ShopSpotKind.Shelf));
            selection.Choose();
            yield return WaitFrames(3);

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(selection.enabled, Is.True);
            Assert.That(fallingAsleep.Line, Is.Empty);
        }

        [UnityTest]
        public IEnumerator TheStartingCuriosStandOnShelvesOnBothSides()
        {
            EnterShop();

            Assert.That(CurioSpots(), Is.Empty, "A curio lies on the counter.");
            ShopSpot[] filled = shop.Spots.Where(spot => spot.Kind == ShopSpotKind.Shelf && spot.Curio != null).ToArray();
            Assert.That(filled.Select(spot => spot.Curio), Is.EqualTo(flow.Storage.Curios));
            Assert.That(filled.Count(spot => spot.Area.center.x < 0f), Is.EqualTo(1));
            Assert.That(filled.Count(spot => spot.Area.center.x > 0f), Is.EqualTo(1));
            foreach (ShopSpot shelf in filled)
            {
                selection.Select(shelf);
                Assert.That(day.Text, Is.EqualTo(shelf.Curio.Data.DisplayName));
            }

            selection.Select(shop.Spots.First(spot => spot.Kind == ShopSpotKind.Shelf && spot.Curio == null));
            Assert.That(day.Text, Is.EqualTo("An empty shelf"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewFindsLieOnTheCounterUnidentified()
        {
            EnterShop();

            CurioItem[] finds = CreateCurios(3);
            shop.ShowCurios(flow.Storage.Shelved, finds);

            ShopSpot[] curios = CurioSpots();
            Assert.That(curios.Select(spot => spot.Curio), Is.EqualTo(finds));
            AssertNothingOverlaps(curios);
            selection.Select(curios[1]);
            Assert.That(day.Text, Is.EqualTo("Unidentified curio"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverySpotCanBeReachedWithTheArrowKeys()
        {
            EnterShop();
            var directions = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

            foreach (int curioCount in new[] { 0, 3 })
            {
                shop.ShowCurios(flow.Storage.Shelved, CreateCurios(curioCount));
                var reached = new HashSet<ShopSpot> { shop.Counter };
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

            yield return null;
        }

        [UnityTest]
        public IEnumerator AGamepadAndAMouseCanUseTheShop()
        {
            // Tests run in batch mode, where the game never has the focus.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            EnterShop();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            devices.Add(gamepad);
            var mouse = InputSystem.AddDevice<Mouse>();
            devices.Add(mouse);
            yield return WaitFrames(2);

            // Nothing lies above the counter.
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadUp));
            Assert.That(selection.Current, Is.SameAs(shop.Counter));
            yield return Send(gamepad, new GamepadState());

            yield return Send(gamepad, new GamepadState(GamepadButton.DpadLeft));
            Assert.That(selection.Current.Kind, Is.EqualTo(ShopSpotKind.Shelf), "The d-pad did not move the selection.");
            yield return Send(gamepad, new GamepadState());

            selection.Select(shop.Counter);
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            yield return Send(gamepad, new GamepadState());

            ShopSpot rightShelf = shop.Spots.First(spot =>
                spot.Kind == ShopSpotKind.Shelf && spot.Area.center.x > 0f);
            yield return Send(mouse, MouseAt(rightShelf.Area.center));
            Assert.That(selection.Current, Is.SameAs(rightShelf));

            var nothing = new Vector2(0f, -4.5f);
            Assert.That(shop.Spots.All(spot => !spot.Contains(nothing)));
            yield return Send(mouse, MouseAt(nothing));
            yield return Send(mouse, MouseAt(nothing).WithButton(MouseButton.Left));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(selection.Current, Is.SameAs(rightShelf));
            yield return Send(mouse, MouseAt(nothing));

            yield return Send(mouse, MouseAt(shop.Counter.Area.center));
            yield return Send(mouse, MouseAt(shop.Counter.Area.center).WithButton(MouseButton.Left));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
            yield return Send(mouse, MouseAt(shop.Counter.Area.center));
        }

        /// <summary>Finds the objects of the shop, where a new game starts.</summary>
        private void EnterShop()
        {
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            shop = Object.FindFirstObjectByType<ShopView>();
            selection = Object.FindFirstObjectByType<ShopSelection>();
            day = Object.FindFirstObjectByType<ShopDay>();
            fallingAsleep = Object.FindFirstObjectByType<FallingAsleep>();
            bedroom = Object.FindFirstObjectByType<BedroomView>(FindObjectsInactive.Include);
        }

        /// <summary>Waits, after closing, until the player can select the bed.</summary>
        private IEnumerator GoToBedroom()
        {
            Time.timeScale = 10f;
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!selection.enabled)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The bedroom did not show.");
                yield return null;
            }

            Time.timeScale = timeScale;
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

        private ShopSpot[] CurioSpots() => shop.Spots.Where(spot => spot.Kind == ShopSpotKind.Curio).ToArray();

        private void AssertNothingOverlaps(ShopSpot[] curios)
        {
            for (int i = 0; i < curios.Length; i++)
            {
                for (int j = i + 1; j < curios.Length; j++)
                    Assert.That(curios[i].Area.Overlaps(curios[j].Area), Is.False, "Two curios overlap.");

                foreach (ShopSpot spot in shop.Spots.Where(spot => spot.Kind != ShopSpotKind.Curio))
                    Assert.That(curios[i].Area.Overlaps(spot.Area), Is.False, $"A curio overlaps a {spot.Kind}.");
            }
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
