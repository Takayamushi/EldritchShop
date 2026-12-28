#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    public sealed class ShopTests : SilentTests
    {
        // The options of an identified curio on the counter, before the shop opens. The price comes first.
        private const int PutUpForSale = 1;
        private const int LeaveOnCounter = 2;

        // The options at the end of a conversation.
        private const int LookAround = 0;
        private const int SeeOut = 1;

        // The options while haggling.
        private const int AskForMore = 0;
        private const int TakeOffer = 1;
        private const int PutItBack = 2;

        private readonly List<CurioData> createdCurios = new List<CurioData>();
        private readonly List<InputDevice> devices = new List<InputDevice>();
        private GameFlow flow;
        private ShopView shop;
        private BedroomView bedroom;
        private ShopSelection selection;
        private ShopDay day;
        private FallingAsleep fallingAsleep;
        private CurioPanel panel;
        private PlaceholderMenu panelMenu;
        private DaySummary summary;
        private PlaceholderMenu summaryMenu;
        private ShopClock clock;
        private StreetView street;
        private DayBar bar;
        private ConversationBox conversation;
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
        [Category("Shop")]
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
            Assert.That(CurioSpots().Any(spot => spot.Area.Overlaps(opening)), Is.False,
                "A curio stands where customers do.");

            CloseTheShop();
            yield return null;
            Assert.That(camera.transform.position, Is.EqualTo(position));
            yield return GoToBedroom();
            Assert.That(camera.transform.position, Is.EqualTo(position));
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TheUsualChoicesLeadThroughTheDay()
        {
            EnterShop();
            AssertTheShopShows(GamePhase.Preparation);

            selection.Choose();
            yield return null;
            AssertTheShopShows(GamePhase.OpenShop);

            for (int customer = 1; customer <= CustomersADay; customer++)
            {
                // Customers come by themselves, so choosing the counter while waiting does nothing.
                selection.Choose();
                yield return null;
                AssertTheShopShows(GamePhase.OpenShop);
                Assert.That(day.Text, Is.EqualTo("Waiting for customers"));

                flow.Advance();
                yield return WaitForTheCustomer();
                AssertTheShopShows(GamePhase.CustomerInteraction);
                Assert.That(flow.Cycle.CustomersToday, Is.EqualTo(customer));

                SeeTheCustomerOut();
                yield return null;
                AssertTheShopShows(GamePhase.OpenShop);
            }

            flow.Advance();
            yield return null;
            AssertTheShopShows(GamePhase.Closed);
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TheDayRunsByItselfAndTheCustomersComeInTurn()
        {
            EnterShop();
            CustomerData[] customers = flow.Day.CustomersOfDay();
            selection.Choose();
            Time.timeScale = 20f;

            for (int i = 0; i < customers.Length; i++)
            {
                yield return WaitUntil(() => flow.Cycle.Phase == GamePhase.CustomerInteraction, "Nobody came.");
                Assert.That(flow.Hours.Now, Is.EqualTo(Arrival(i)));
                Assert.That(flow.CurrentCustomer, Is.SameAs(customers[i]));
                Assert.That(flow.Cycle.CustomersToday, Is.EqualTo(i + 1));
                yield return WaitForTheCustomer();
                Time.timeScale = 20f;

                // Long enough for the next one to come, if this one did not hold up the day.
                yield return new WaitForSeconds(DaySeconds);
                Assert.That(flow.Cycle.CustomersToday, Is.EqualTo(i + 1));
                SeeTheCustomerOut();
                Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            }

            yield return WaitUntil(() => flow.Cycle.Phase == GamePhase.Closed, "The shop did not close.");
            Assert.That(flow.Hours.Now, Is.EqualTo(flow.Hours.Closing));
            Assert.That(flow.Cycle.CustomersToday, Is.EqualTo(customers.Length));
            Assert.That(shop.IsOpen, Is.False);
            yield return WaitUntil(() => summary.IsOpen, "The day was not summed up.");
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TimeStandsStillDuringAVisit()
        {
            EnterShop();
            selection.Choose();
            yield return null;
            Assert.That(clock.IsStopped, Is.False);

            flow.Advance();
            float arrival = Arrival(0);
            Time.timeScale = 20f;
            // Longer than the rest of the day takes.
            yield return new WaitForSeconds(2f * DaySeconds);

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
            Assert.That(flow.Hours.Now, Is.EqualTo(arrival));
            Assert.That(clock.IsStopped, Is.True);

            SeeTheCustomerOut();
            yield return WaitUntil(() => flow.Hours.Now > arrival, "Time did not go on.");
            Assert.That(clock.IsStopped, Is.False);
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TimeStandsStillWhileACurioPanelIsOpen()
        {
            EnterShop();
            selection.Choose();
            LookAt(flow.Storage.Shelved[0]);
            float hour = flow.Hours.Now;

            Time.timeScale = 20f;
            // Long enough for the first customer's hour to come.
            yield return new WaitForSeconds(DaySeconds);

            Assert.That(panel.IsOpen, Is.True);
            Assert.That(flow.Hours.Now, Is.EqualTo(hour));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            // The clock only dims for a visit.
            Assert.That(clock.IsStopped, Is.False);

            panelMenu.Choose(0);
            yield return WaitUntil(() => flow.Hours.Now > hour, "Time did not go on.");
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator ACustomerStillWalkingUpCannotBeSentAway()
        {
            EnterShop();
            selection.Choose();
            flow.Advance();
            Assert.That(shop.IsCustomerAtCounter, Is.False);
            string customer = flow.CurrentCustomer.FirstName;
            Assert.That(day.Text, Is.EqualTo($"{customer} is coming"));

            selection.Choose();
            yield return null;
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
            Assert.That(shop.HasCustomer, Is.True);
            Assert.That(conversation.IsOpen, Is.False);

            yield return WaitForTheCustomer();
            SeeTheCustomerOut();

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(shop.HasCustomer, Is.False);
            Assert.That(day.Text, Is.EqualTo("Waiting for customers"));
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TheClockAndTheSkyFollowTheTimeOfDay()
        {
            EnterShop();
            yield return null;
            AssertTheClockShows(flow.Hours.Opening);
            Color morning = street.SkyColor;

            // Opens the shop, and skips to the first customer.
            flow.Advance();
            flow.Advance();
            yield return null;
            AssertTheClockShows(Arrival(0));
            Color noon = street.SkyColor;
            Assert.That(noon, Is.Not.EqualTo(morning));

            // Sees them out, and skips to the second customer. The clock goes round after twelve.
            flow.Advance();
            flow.Advance();
            yield return null;
            AssertTheClockShows(Arrival(1));

            flow.Advance();
            flow.Advance();
            yield return null;
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));
            AssertTheClockShows(flow.Hours.Closing);
            Assert.That(street.SkyColor.b, Is.LessThan(noon.b), "The evening sky is still blue.");
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TheDaySummaryShowsTheDayAndLeadsToTheBedroom()
        {
            EnterShop();
            // Nothing can be sold in the game yet.
            flow.Sales.Add(20);
            flow.Sales.Add(45);
            CloseTheShop();
            Assert.That(summary.IsOpen, Is.False, "There is no time to see the shutter come down.");

            Time.timeScale = 10f;
            yield return WaitUntil(() => summary.IsOpen, "The day was not summed up.");
            Assert.That(summary.Text, Is.EqualTo($"Customers: {CustomersADay}\nCurios sold: 2\nCoins earned: 65"));
            Assert.That(summaryMenu.Options, Is.EqualTo(new[] { "Go to the bedroom" }));
            Assert.That(selection.enabled, Is.False);
            Assert.That(bedroom.gameObject.activeInHierarchy, Is.False);

            summaryMenu.Choose(0);
            Assert.That(summary.IsOpen, Is.False);
            yield return WaitUntil(() => selection.enabled, "The bedroom did not show.");

            Assert.That(bedroom.gameObject.activeInHierarchy, Is.True);
            Assert.That(shop.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator ClosingLeadsToTheBedroom()
        {
            EnterShop();
            CloseTheShop();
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
        [Category("Shop")]
        public IEnumerator ChoosingTheBedStartsTheNight()
        {
            EnterShop();
            CloseTheShop();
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
        [Category("Curios")]
        public IEnumerator OnlyCuriosAndTheCounterCanBeSelected()
        {
            EnterShop();
            CurioItem[] finds = BringHome("CrackedAsson");

            // A new game leaves shelves empty.
            Assert.That(shop.Spots.Count(spot => spot.Kind == ShopSpotKind.Counter), Is.EqualTo(1));
            Assert.That(CurioSpots().Select(spot => spot.Curio), Is.EqualTo(flow.Storage.Shelved.Concat(finds)));
            Assert.That(shop.Spots.Count, Is.EqualTo(CurioSpots().Length + 1));
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator ChoosingACurioOnAShelfOpensItsText()
        {
            EnterShop();
            CurioItem curio = flow.Storage.Shelved[0];

            LookAt(curio);

            Assert.That(panel.IsOpen, Is.True);
            Assert.That(panel.Text, Does.Contain(curio.Data.Description));
            Assert.That(panel.Text, Does.Contain(curio.Data.OriginHint));
            Assert.That(selection.enabled, Is.False);
            Assert.That(panelMenu.Options,
                Is.EqualTo(new[] { $"Price: {curio.Price} coins", "Leave it on the shelf", "Take it off the shelf" }));

            panelMenu.Choose(1);

            Assert.That(panel.IsOpen, Is.False);
            Assert.That(selection.enabled, Is.True);
            Assert.That(selection.Current.Curio, Is.SameAs(curio));
            Assert.That(flow.Storage.IsShelved(curio), Is.True);
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator AnUnidentifiedCurioGivesNothingAway()
        {
            EnterShop();
            CurioItem find = BringHome("CrackedAsson")[0];
            string[] secrets = { find.Data.DisplayName, find.Data.Description, find.Data.OriginHint };

            selection.Select(SpotOf(find));
            foreach (string secret in secrets)
                Assert.That(day.Text, Does.Not.Contain(secret));

            selection.Choose();

            Assert.That(panel.IsOpen, Is.True);
            foreach (string secret in secrets)
            {
                Assert.That(panel.Text, Does.Not.Contain(secret));
                Assert.That(day.Text, Does.Not.Contain(secret));
                foreach (string option in panelMenu.Options)
                    Assert.That(option, Does.Not.Contain(secret));
            }

            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator TheStartingCoinsIdentifyEveryCurioOfTheFirstNight()
        {
            EnterShop();
            CurioItem[] finds = BringHome("HearthKeepersSpoon", "LeshysMossCharm", "CrackedAsson");

            foreach (CurioItem find in finds)
            {
                LookAt(find);
                int coins = flow.Wallet.Coins;

                panelMenu.Choose(0);

                Assert.That(find.IsIdentified, Is.True);
                Assert.That(flow.Wallet.Coins, Is.EqualTo(coins - flow.Identification.Fee));
                Assert.That(panel.IsOpen, Is.True);
                Assert.That(panel.Text, Does.Contain(find.Data.Description));

                panelMenu.Choose(LeaveOnCounter);
                Assert.That(panel.IsOpen, Is.False);
                Assert.That(selection.Current.Kind, Is.EqualTo(ShopSpotKind.Curio));
                Assert.That(selection.Current.Curio, Is.SameAs(find));
                Assert.That(day.Text, Is.EqualTo(find.Data.DisplayName));
                yield return null;
            }
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator WithoutCoinsButWithSomethingToSellNothingCanBeIdentified()
        {
            EnterShop();
            CurioItem find = BringHome("CrackedAsson")[0];
            flow.Wallet.Pay(flow.Wallet.Coins);

            LookAt(find);

            Assert.That(panel.IsOpen, Is.True);
            Assert.That(panelMenu.Options, Is.EqualTo(new[] { "Leave it on the counter" }));
            Assert.That(find.IsIdentified, Is.False);
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator NothingCanBeIdentifiedOnceTheShopIsOpen()
        {
            EnterShop();
            CurioItem find = BringHome("CrackedAsson")[0];
            selection.Choose();
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            int coins = flow.Wallet.Coins;

            LookAt(find);

            Assert.That(panel.IsOpen, Is.True);
            Assert.That(panelMenu.Options, Is.EqualTo(new[] { "Leave it on the counter" }));
            panelMenu.Choose(0);
            Assert.That(find.IsIdentified, Is.False);
            Assert.That(flow.Wallet.Coins, Is.EqualTo(coins));
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator TheStartingCuriosStandOnShelvesOnBothSides()
        {
            EnterShop();

            Rect opening = shop.Counter.Area;
            ShopSpot[] curios = CurioSpots();
            Assert.That(curios.Select(spot => spot.Curio), Is.EqualTo(flow.Storage.Curios));
            Assert.That(curios.Count(spot => spot.Area.xMax <= opening.xMin), Is.EqualTo(1));
            Assert.That(curios.Count(spot => spot.Area.xMin >= opening.xMax), Is.EqualTo(1));
            foreach (ShopSpot curio in curios)
            {
                Assert.That(curio.Area.yMin, Is.GreaterThan(opening.yMin), "A curio lies on the counter.");
                selection.Select(curio);
                Assert.That(day.Text,
                    Is.EqualTo($"{curio.Curio.Data.DisplayName}\nFor sale for {curio.Curio.Data.BasePrice} coins"));
            }

            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator NewFindsLieOnTheCounterUnidentified()
        {
            EnterShop();

            CurioItem[] finds = CreateCurios(3);
            shop.ShowCurios(flow.Storage.Shelves, finds);

            ShopSpot[] onCounter = CurioSpots().Where(spot => spot.Area.yMax < shop.Counter.Area.yMin).ToArray();
            Assert.That(onCounter.Select(spot => spot.Curio), Is.EqualTo(finds));
            AssertNothingOverlaps(CurioSpots());
            selection.Select(onCounter[1]);
            Assert.That(day.Text, Is.EqualTo("Unidentified curio"));
            yield return null;
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator EverySpotCanBeReachedWithTheArrowKeys()
        {
            EnterShop();
            var directions = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

            foreach ((int shelvedCount, int counterCount) in new[] { (0, 0), (2, 0), (2, 3), (0, 3), (1, 4), (6, 3) })
            {
                shop.ShowCurios(CreateCurios(shelvedCount), CreateCurios(counterCount));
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
                Assert.That(missed, Is.Empty, $"With {shelvedCount} curios on shelves and {counterCount} on the counter.");
            }

            yield return null;
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator AGamepadAndAMouseCanUseTheShop()
        {
            EnterShop();
            (Gamepad gamepad, Mouse mouse) = AddAGamepadAndAMouse();
            yield return WaitFrames(2);

            // Nothing lies above the counter.
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadUp));
            Assert.That(selection.Current, Is.SameAs(shop.Counter));
            yield return Send(gamepad, new GamepadState());

            yield return Send(gamepad, new GamepadState(GamepadButton.DpadLeft));
            Assert.That(selection.Current.Curio, Is.SameAs(flow.Storage.Shelved[0]), "The d-pad did not select the curio.");
            yield return Send(gamepad, new GamepadState());

            selection.Select(shop.Counter);
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            yield return Send(gamepad, new GamepadState());

            ShopSpot rightCurio = CurioSpots().First(spot => spot.Area.center.x > 0f);
            yield return Send(mouse, MouseAt(rightCurio.Area.center));
            Assert.That(selection.Current, Is.SameAs(rightCurio));

            var nothing = new Vector2(0f, -4.5f);
            Assert.That(shop.Spots.All(spot => !spot.Contains(nothing)));
            yield return Send(mouse, MouseAt(nothing));
            yield return Send(mouse, MouseAt(nothing).WithButton(MouseButton.Left));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(selection.Current, Is.SameAs(rightCurio));
            yield return Send(mouse, MouseAt(nothing));

            flow.Advance();
            yield return WaitForTheCustomer();
            yield return WaitFrames(2);
            // A click anywhere goes on to the next line.
            for (int line = 1; line < flow.CurrentRequest.Lines.Count; line++)
            {
                yield return Send(mouse, MouseAt(nothing).WithButton(MouseButton.Left));
                yield return Send(mouse, MouseAt(nothing));
                Assert.That(conversation.Text, Is.EqualTo(flow.CurrentRequest.Lines[line]));
            }

            Rect option = conversation.OptionOnScreen(SeeOut);
            var onSeeOut = new Vector2(option.center.x, Screen.height - option.center.y);
            yield return Send(mouse, new MouseState { position = onSeeOut });
            yield return Send(mouse, new MouseState { position = onSeeOut }.WithButton(MouseButton.Left));
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(flow.Cycle.CustomersToday, Is.EqualTo(1));
            Assert.That(shop.HasCustomer, Is.False);
            yield return Send(mouse, new MouseState { position = onSeeOut });
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator AGamepadAndAMouseCanLookAtACurio()
        {
            EnterShop();
            (Gamepad gamepad, Mouse mouse) = AddAGamepadAndAMouse();
            yield return WaitFrames(2);
            CurioItem find = BringHome("CrackedAsson")[0];
            selection.Select(SpotOf(find));

            // The press that opens the panel does not identify the curio as well.
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            Assert.That(panel.IsOpen, Is.True);
            Assert.That(find.IsIdentified, Is.False);
            yield return Send(gamepad, new GamepadState());

            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            Assert.That(find.IsIdentified, Is.True);
            Assert.That(panel.IsOpen, Is.True);
            yield return Send(gamepad, new GamepadState());

            yield return Send(gamepad, new GamepadState(GamepadButton.East));
            yield return WaitFrames(3);
            Assert.That(panel.IsOpen, Is.False);
            Assert.That(selection.enabled, Is.True);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            yield return Send(gamepad, new GamepadState());

            Vector2 curio = SpotOf(find).Area.center;
            yield return Send(mouse, MouseAt(curio));
            yield return Send(mouse, MouseAt(curio).WithButton(MouseButton.Left));
            Assert.That(panel.IsOpen, Is.True);
            yield return Send(mouse, MouseAt(curio));

            // The press that closes the panel does not open it again.
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadDown));
            yield return Send(gamepad, new GamepadState());
            Assert.That(panelMenu.Selected, Is.EqualTo(LeaveOnCounter));
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            yield return WaitFrames(3);
            Assert.That(panel.IsOpen, Is.False);
            Assert.That(selection.enabled, Is.True);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            yield return Send(gamepad, new GamepadState());
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator AnIdentifiedCurioIsPricedAndPutUpForSale()
        {
            EnterShop();
            CurioItem find = BringHome("CrackedAsson")[0];
            find.Identify();

            LookAt(find);
            Assert.That(panel.Text, Does.Contain($"{find.Data.BasePrice} coins"));
            Assert.That(panelMenu.Options,
                Is.EqualTo(new[] { $"Price: {find.Price} coins", "Put it up for sale", "Leave it on the counter" }));
            Assert.That(panelMenu.Selected, Is.EqualTo(PutUpForSale));

            var expected = new CurioItem(find.Data);
            expected.RaisePrice();
            expected.RaisePrice();
            expected.LowerPrice();
            panelMenu.Adjust(1);
            panelMenu.Adjust(1);
            panelMenu.Adjust(-1);
            Assert.That(panelMenu.Options[0], Is.EqualTo($"Price: {expected.Price} coins"));
            Assert.That(panelMenu.Selected, Is.EqualTo(PutUpForSale), "Pricing changed the selected option.");
            panelMenu.Choose(PutUpForSale);

            Assert.That(panel.IsOpen, Is.False);
            Assert.That(flow.Storage.Shelved, Does.Contain(find));
            Assert.That(find.Price, Is.EqualTo(expected.Price));
            Assert.That(selection.Current.Curio, Is.SameAs(find));
            Assert.That(selection.Current.Area.yMin, Is.GreaterThan(shop.Counter.Area.yMin), "It is still on the counter.");
            Assert.That(day.Text, Is.EqualTo($"{find.Data.DisplayName}\nFor sale for {expected.Price} coins"));
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator ACurioTakenOffItsShelfLeavesTheOthersInPlace()
        {
            EnterShop();
            CurioItem taken = flow.Storage.Shelved[0];
            CurioItem other = flow.Storage.Shelved[1];
            Rect place = SpotOf(taken).Area;
            Rect otherPlace = SpotOf(other).Area;

            LookAt(taken);
            panelMenu.Choose(2);

            Assert.That(flow.Storage.Unshelved, Is.EqualTo(new[] { taken }));
            Assert.That(SpotOf(taken).Area.yMax, Is.LessThan(shop.Counter.Area.yMin), "It is not on the counter.");
            Assert.That(SpotOf(other).Area, Is.EqualTo(otherPlace));
            Assert.That(day.Text, Is.EqualTo(taken.Data.DisplayName));

            LookAt(taken);
            panelMenu.Choose(PutUpForSale);
            Assert.That(SpotOf(taken).Area, Is.EqualTo(place));
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator WithEveryShelfTakenNothingMoreGoesUpForSale()
        {
            EnterShop();
            int free = Inventory.ShelfCount - flow.Storage.Shelved.Count;
            CurioItem[] finds = BringHome(Enumerable.Repeat("CrackedAsson", free + 1).ToArray());
            foreach (CurioItem find in finds)
                find.Identify();
            for (int i = 0; i < free; i++)
            {
                LookAt(finds[i]);
                panelMenu.Choose(PutUpForSale);
            }

            LookAt(finds[free]);

            Assert.That(flow.Storage.Shelved.Count, Is.EqualTo(Inventory.ShelfCount));
            Assert.That(panelMenu.Options,
                Is.EqualTo(new[] { $"Price: {finds[free].Price} coins", "Leave it on the counter" }));
            Assert.That(panel.Text, Does.Contain("Every shelf is taken"));
            AssertNothingOverlaps(CurioSpots());
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator NothingIsPricedOrMovedOnceTheShopIsOpen()
        {
            EnterShop();
            CurioItem shelved = flow.Storage.Shelved[0];
            CurioItem find = BringHome("CrackedAsson")[0];
            find.Identify();
            selection.Choose();
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));

            LookAt(shelved);
            Assert.That(panelMenu.Options, Is.EqualTo(new[] { "Leave it on the shelf" }));
            Assert.That(panel.Text, Does.Contain($"for sale for {shelved.Price}"));
            panelMenu.Choose(0);

            LookAt(find);
            Assert.That(panelMenu.Options, Is.EqualTo(new[] { "Leave it on the counter" }));
            yield return null;
        }

        [UnityTest]
        [Category("Curios")]
        public IEnumerator AGamepadAndAMouseCanSetAPrice()
        {
            EnterShop();
            (Gamepad gamepad, Mouse mouse) = AddAGamepadAndAMouse();
            yield return WaitFrames(2);
            CurioItem curio = flow.Storage.Shelved[0];
            var money = AssetDatabase.LoadAssetAtPath<MoneyData>("Assets/Data/Settings/Money.asset");
            var expected = new CurioItem(curio.Data, money.PriceStep, money.HighestPrice);
            int start = curio.Price;
            LookAt(curio);
            yield return WaitFrames(2);

            // Left and right only count while the price is selected.
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadRight));
            yield return Send(gamepad, new GamepadState());
            Assert.That(curio.Price, Is.EqualTo(start));

            yield return Send(gamepad, new GamepadState(GamepadButton.DpadUp));
            yield return Send(gamepad, new GamepadState());
            Assert.That(panelMenu.Selected, Is.Zero);
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadRight));
            yield return Send(gamepad, new GamepadState());
            expected.RaisePrice();
            Assert.That(curio.Price, Is.EqualTo(expected.Price));
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadLeft));
            yield return Send(gamepad, new GamepadState());
            expected.LowerPrice();
            Assert.That(curio.Price, Is.EqualTo(expected.Price));

            // Holding the direction keeps going.
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadRight));
            yield return new WaitForSecondsRealtime(1f);
            yield return Send(gamepad, new GamepadState());
            Assert.That(curio.Price, Is.GreaterThan(start + 2 * money.PriceStep));

            // Choosing the price itself neither changes it nor closes the panel.
            int price = curio.Price;
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            yield return Send(gamepad, new GamepadState());
            Assert.That(panel.IsOpen, Is.True);
            Assert.That(curio.Price, Is.EqualTo(price));

            // The price is the first option from the top.
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadDown));
            yield return Send(gamepad, new GamepadState());
            var right = new Vector2(0.6f * Screen.width, Screen.height);
            while (panelMenu.Selected != 0)
            {
                right.y -= 0.03f * Screen.height;
                Assert.That(right.y, Is.Positive, "The mouse did not find the price.");
                yield return Send(mouse, new MouseState { position = right });
            }

            var left = new Vector2(0.4f * Screen.width, right.y);
            yield return Send(mouse, new MouseState { position = right }.WithButton(MouseButton.Left));
            yield return Send(mouse, new MouseState { position = right });
            Assert.That(curio.Price, Is.EqualTo(price + money.PriceStep));
            yield return Send(mouse, new MouseState { position = left }.WithButton(MouseButton.Left));
            yield return Send(mouse, new MouseState { position = left });
            Assert.That(curio.Price, Is.EqualTo(price));
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TheDayBarShowsTheTimeLeftInTheOpenShop()
        {
            EnterShop();
            yield return null;
            Assert.That(bar.enabled, Is.False, "The bar shows before the shop opens.");

            selection.Choose();
            yield return null;
            Assert.That(bar.enabled, Is.True);
            Assert.That(bar.IsStopped, Is.False);
            // Rounded up to the next half hour, such as "8 h until closing".
            int minutes = Mathf.CeilToInt((flow.Hours.Closing - flow.Hours.Opening) * 2f) * 30;
            string left = minutes < 60 ? $"{minutes} min"
                : minutes % 60 == 0 ? $"{minutes / 60} h"
                : $"{minutes / 60} h {minutes % 60} min";
            Assert.That(bar.RemainingText, Is.EqualTo($"{left} until closing"));
            int opening = Mathf.RoundToInt(flow.Hours.Opening * 60f);
            Assert.That(bar.TimeText, Is.EqualTo($"{opening / 60}:{opening % 60:00}"));
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TheDayBarStandsStillDuringAVisit()
        {
            EnterShop();
            selection.Choose();
            flow.Advance();
            yield return null;
            Assert.That(bar.enabled, Is.True);
            Assert.That(bar.IsStopped, Is.True);
            Assert.That(bar.TimeText, Is.EqualTo("Time stands still"));
            string remaining = bar.RemainingText;

            Time.timeScale = 20f;
            yield return new WaitForSeconds(DaySeconds);

            Assert.That(bar.RemainingText, Is.EqualTo(remaining));
        }

        [UnityTest]
        [Category("Shop")]
        public IEnumerator TheDayBarIsHiddenBehindACurioPanelAndOnceTheShopIsClosed()
        {
            EnterShop();
            selection.Choose();
            LookAt(flow.Storage.Shelved[0]);
            yield return null;
            Assert.That(bar.enabled, Is.False, "The bar shows over the curio panel.");

            panelMenu.Choose(0);
            yield return null;
            Assert.That(bar.enabled, Is.True);

            while (flow.Cycle.Phase != GamePhase.Closed)
                flow.Advance();
            yield return null;
            Assert.That(bar.enabled, Is.False, "The bar shows after closing.");
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator ACustomerSaysEveryLineBeforeThePlayerChooses()
        {
            EnterShop();
            yield return MeetTheFirstCustomer();
            CustomerData customer = flow.CurrentCustomer;
            IReadOnlyList<string> lines = flow.CurrentRequest.Lines;

            Assert.That(conversation.IsOpen, Is.True);
            Assert.That(conversation.Speaker, Is.EqualTo(customer.DisplayName));
            for (int i = 0; i < lines.Count; i++)
            {
                Assert.That(conversation.Text, Is.EqualTo(lines[i]));
                Assert.That(conversation.IsAtLastLine, Is.EqualTo(i == lines.Count - 1));
                Assert.That(selection.enabled, Is.False);
                conversation.GoOn();
            }

            Assert.That(conversation.Text, Is.EqualTo(lines[lines.Count - 1]));
            Assert.That(conversation.Options,
                Is.EqualTo(new[] { "Look around the shop", $"See {customer.FirstName} out" }));
            Assert.That(conversation.Selected, Is.EqualTo(LookAround));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator LookingAroundKeepsTheCustomerInTheShop()
        {
            EnterShop();
            yield return MeetTheFirstCustomer();
            string reminder = flow.CurrentRequest.Reminder;
            Assert.That(flow.HeardRequest, Is.Empty);

            HearTheCustomerOut();
            conversation.Choose(LookAround);

            Assert.That(conversation.IsOpen, Is.False);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
            Assert.That(selection.enabled, Is.True);
            Assert.That(selection.Current, Is.SameAs(shop.Counter));
            Assert.That(day.Text, Is.EqualTo($"Talk to {flow.CurrentCustomer.FirstName}"));
            Assert.That(flow.HeardRequest, Is.EqualTo(reminder));
            // The panel breaks a long line.
            Assert.That(Object.FindFirstObjectByType<PhasePanel>().Text.Replace('\n', ' '), Does.Contain(reminder));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator TalkingAgainRepeatsOnlyTheLastLine()
        {
            EnterShop();
            yield return MeetTheFirstCustomer();
            HearTheCustomerOut();
            conversation.Choose(LookAround);

            selection.Choose();

            Assert.That(conversation.IsOpen, Is.True);
            Assert.That(conversation.Text, Is.EqualTo(flow.CurrentRequest.Reminder));
            Assert.That(conversation.IsAtLastLine, Is.True);
            Assert.That(conversation.Selected, Is.EqualTo(SeeOut));
            Assert.That(selection.enabled, Is.False);

            conversation.Choose(conversation.Selected);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(shop.HasCustomer, Is.False);
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator ACustomerWaitsForTheCurioPanelToCloseBeforeSpeaking()
        {
            EnterShop();
            flow.Advance();
            flow.Advance();
            LookAt(flow.Storage.Shelved[0]);

            yield return WaitForTheCustomer();
            Assert.That(panel.IsOpen, Is.True);
            Assert.That(conversation.IsOpen, Is.False);

            panelMenu.Choose(0);
            Assert.That(conversation.IsOpen, Is.True);
            Assert.That(conversation.Text, Is.EqualTo(flow.CurrentRequest.Lines[0]));
            Assert.That(selection.enabled, Is.False);
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator AGamepadCanHoldAConversation()
        {
            EnterShop();
            (Gamepad gamepad, Mouse _) = AddAGamepadAndAMouse();
            yield return MeetTheFirstCustomer();
            yield return WaitFrames(2);

            // Before the last line, there is nothing to choose between.
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadRight));
            yield return Send(gamepad, new GamepadState());
            Assert.That(conversation.Selected, Is.EqualTo(LookAround));

            for (int line = 1; line < flow.CurrentRequest.Lines.Count; line++)
            {
                yield return Send(gamepad, new GamepadState(GamepadButton.South));
                Assert.That(conversation.Text, Is.EqualTo(flow.CurrentRequest.Lines[line]));
                Assert.That(conversation.IsOpen, Is.True);
                yield return Send(gamepad, new GamepadState());
            }

            // The press that looks around does not talk to the customer again.
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            Assert.That(conversation.IsOpen, Is.False);
            yield return Send(gamepad, new GamepadState());

            // The press that talks again does not choose an option as well.
            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            Assert.That(conversation.IsOpen, Is.True);
            yield return Send(gamepad, new GamepadState());

            yield return Send(gamepad, new GamepadState(GamepadButton.DpadLeft));
            Assert.That(conversation.Selected, Is.EqualTo(LookAround));
            yield return Send(gamepad, new GamepadState());
            yield return Send(gamepad, new GamepadState(GamepadButton.DpadRight));
            Assert.That(conversation.Selected, Is.EqualTo(SeeOut));
            yield return Send(gamepad, new GamepadState());

            yield return Send(gamepad, new GamepadState(GamepadButton.South));
            yield return WaitFrames(3);
            Assert.That(conversation.IsOpen, Is.False);
            Assert.That(panel.IsOpen, Is.False);
            Assert.That(shop.HasCustomer, Is.False);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(flow.Cycle.CustomersToday, Is.EqualTo(1));
            yield return Send(gamepad, new GamepadState());
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator TheNextCustomerHasTheirOwnLines()
        {
            EnterShop();
            yield return MeetTheFirstCustomer();
            IReadOnlyList<string> first = flow.CurrentRequest.Lines;
            SeeTheCustomerOut();

            flow.Advance();
            Assert.That(flow.HeardRequest, Is.Empty);
            yield return WaitForTheCustomer();

            Assert.That(conversation.Speaker, Is.EqualTo(flow.CurrentCustomer.DisplayName));
            Assert.That(conversation.Text, Is.EqualTo(flow.CurrentRequest.Lines[0]));
            Assert.That(flow.CurrentRequest.Lines, Is.Not.EqualTo(first));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator ACurioCanOnlyBeOfferedOnceTheRequestIsHeard()
        {
            EnterShop();
            CurioItem curio = flow.Storage.Shelved[0];
            var keep = new[] { "Leave it on the shelf" };
            selection.Choose();

            // Nobody is there.
            LookAt(curio);
            Assert.That(panelMenu.Options, Is.EqualTo(keep));
            panelMenu.Choose(0);

            // The customer is still walking up, and has not said anything.
            flow.Advance();
            LookAt(curio);
            Assert.That(panelMenu.Options, Is.EqualTo(keep));
            yield return WaitForTheCustomer();
            panelMenu.Choose(0);

            HearTheCustomerOut();
            conversation.Choose(LookAround);
            LookAt(curio);
            Assert.That(panelMenu.Options,
                Is.EqualTo(new[] { $"Offer it to {flow.CurrentCustomer.FirstName}", "Leave it on the shelf" }));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator AWrongCurioIsTurnedDownAndAnotherCanBeOffered()
        {
            EnterShop();
            yield return MeetTheFirstCustomerAndLookAround();
            CurioItem wrong = StartingCurio(false);
            var figure = Object.FindFirstObjectByType<CustomerFigure>();

            Offer(wrong);

            Assert.That(conversation.Text, Is.EqualTo(flow.CurrentRequest.WrongCurioLine));
            Assert.That(figure.Mood, Is.EqualTo(CustomerMood.Displeased));
            Assert.That(conversation.MostPatience, Is.Zero);
            Assert.That(flow.Storage.IsShelved(wrong), Is.True);
            Assert.That(conversation.Options,
                Is.EqualTo(new[] { "Look around the shop", $"See {flow.CurrentCustomer.FirstName} out" }));

            conversation.Choose(LookAround);
            Assert.That(figure.Mood, Is.EqualTo(CustomerMood.Neutral));
            Assert.That(selection.Current.Curio, Is.SameAs(wrong));

            Offer(StartingCurio(true));
            Assert.That(conversation.Text, Does.Contain(flow.CurrentRequest.RightCurioLine));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator TakingTheOfferSellsTheCurio()
        {
            EnterShop();
            yield return MeetTheFirstCustomerAndLookAround();
            CurioItem curio = StartingCurio(true);

            Offer(curio);

            Haggling haggling = flow.Haggling;
            int offer = haggling.Offer;
            Assert.That(conversation.Text, Does.Contain(flow.CurrentRequest.RightCurioLine));
            Assert.That(conversation.Text, Does.Contain(flow.CurrentCustomer.OfferLine(offer)));
            Assert.That(conversation.Options,
                Is.EqualTo(new[] { $"Ask for {haggling.HighestAsk} coins", $"Take {offer} coins", "Put it back" }));
            Assert.That(conversation.MostPatience, Is.EqualTo(haggling.MostPatience));
            Assert.That(conversation.Patience, Is.EqualTo(haggling.MostPatience));
            int coins = flow.Wallet.Coins;

            conversation.Choose(TakeOffer);

            Assert.That(flow.Wallet.Coins, Is.EqualTo(coins + offer));
            Assert.That(flow.Sales.CuriosSold, Is.EqualTo(1));
            Assert.That(flow.Sales.CoinsEarned, Is.EqualTo(offer));
            Assert.That(flow.Storage.Curios, Has.No.Member(curio));
            Assert.That(shop.Spots.Select(spot => spot.Curio), Has.No.Member(curio));
            Assert.That(conversation.Text, Is.EqualTo(flow.CurrentCustomer.SoldLine(offer)));
            Assert.That(conversation.Options, Is.EqualTo(new[] { "Goodbye" }));

            float hour = flow.Hours.Now;
            conversation.Choose(0);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(shop.HasCustomer, Is.False);
            Time.timeScale = 20f;
            yield return WaitUntil(() => flow.Hours.Now > hour, "Time did not go on.");
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator AskingForALittleMoreThanTheOfferIsAgreedTo()
        {
            EnterShop();
            yield return MeetTheFirstCustomerAndLookAround();
            Offer(StartingCurio(true));
            int lowest = flow.Haggling.Offer + 1;
            int highest = flow.Haggling.HighestAsk;

            conversation.Adjust(1);
            Assert.That(conversation.Options[AskForMore], Is.EqualTo($"Ask for {highest} coins"));
            // More steps than there are coins to go down.
            for (int i = 0; i < highest; i++)
                conversation.Adjust(-1);
            Assert.That(conversation.Options[AskForMore], Is.EqualTo($"Ask for {lowest} coins"));
            int coins = flow.Wallet.Coins;

            conversation.Choose(AskForMore);

            Assert.That(flow.Wallet.Coins, Is.EqualTo(coins + lowest));
            Assert.That(conversation.Text, Is.EqualTo(flow.CurrentCustomer.SoldLine(lowest)));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator ACustomerAskedForFarTooMuchLosesPatienceAndLeaves()
        {
            EnterShop();
            CustomerRequest request = flow.Day.CustomersOfDay()[0].Requests[0];
            CurioItem curio = flow.Storage.Shelved.First(item => request.IsFulfilledBy(item.Data));
            while (curio.Price < 10 * curio.Data.BasePrice)
                curio.RaisePrice();
            yield return MeetTheFirstCustomerAndLookAround();
            Offer(curio);
            Haggling haggling = flow.Haggling;
            int coins = flow.Wallet.Coins;

            int asked = 0;
            for (int i = 0; i < haggling.MostPatience && conversation.Options.Count > 1; i++)
            {
                asked = haggling.HighestAsk;
                conversation.Choose(AskForMore);
            }

            Assert.That(conversation.Options, Is.EqualTo(new[] { "Goodbye" }));
            Assert.That(conversation.Text,
                Is.EqualTo(flow.CurrentCustomer.OutOfPatienceLine(asked, haggling.Offer)));
            Assert.That(conversation.Patience, Is.Zero);
            Assert.That(flow.Storage.IsShelved(curio), Is.True);
            Assert.That(flow.Wallet.Coins, Is.EqualTo(coins));
            Assert.That(flow.Sales.CuriosSold, Is.Zero);

            conversation.Choose(0);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.OpenShop));
            Assert.That(shop.HasCustomer, Is.False);
            Assert.That(SpotOf(curio).Curio, Is.SameAs(curio));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator TheSecondCustomerIsHarderThanTheFirstAndRefusesTheFirstPrice()
        {
            EnterShop();
            yield return MeetTheFirstCustomerAndLookAround();
            Offer(StartingCurio(true));
            int firstPatience = flow.Haggling.MostPatience;
            conversation.Choose(PutItBack);
            flow.Advance();
            flow.Advance();
            yield return WaitForTheCustomer();
            HearTheCustomerOut();
            conversation.Choose(LookAround);
            CurioItem curio = StartingCurio(true);
            Offer(curio);
            Haggling haggling = flow.Haggling;
            Assert.That(haggling.MostPatience, Is.LessThan(firstPatience));
            int coins = flow.Wallet.Coins;

            // One coin less than the shelf price leaves the offer room to rise below it.
            conversation.Adjust(-1);
            int asked = conversation.Price;
            conversation.Choose(AskForMore);

            Assert.That(conversation.Patience, Is.EqualTo(haggling.MostPatience - 1));
            Assert.That(flow.Wallet.Coins, Is.EqualTo(coins));
            // The price may be fair or too much, depending on how generous this visit is.
            Assert.That(conversation.Text,
                Is.EqualTo(flow.CurrentCustomer.FirstPriceLine(asked, haggling.Offer))
                    .Or.EqualTo(flow.CurrentCustomer.TooMuchLine(asked, haggling.Offer)));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator ACurioPutBackIsNotSold()
        {
            EnterShop();
            yield return MeetTheFirstCustomerAndLookAround();
            CurioItem curio = StartingCurio(true);
            Offer(curio);
            int coins = flow.Wallet.Coins;

            conversation.Choose(PutItBack);

            Assert.That(conversation.IsOpen, Is.False);
            Assert.That(selection.enabled, Is.True);
            Assert.That(selection.Current.Curio, Is.SameAs(curio));
            Assert.That(flow.Storage.IsShelved(curio), Is.True);
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
            Assert.That(shop.HasCustomer, Is.True);
            Assert.That(flow.Wallet.Coins, Is.EqualTo(coins));
            Assert.That(flow.Sales.CuriosSold, Is.Zero);
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator AGamepadCanHaggle()
        {
            EnterShop();
            (Gamepad gamepad, Mouse _) = AddAGamepadAndAMouse();
            yield return MeetTheFirstCustomerAndLookAround();
            Offer(StartingCurio(true));
            int highest = flow.Haggling.HighestAsk;
            yield return WaitFrames(2);
            Assert.That(conversation.Selected, Is.EqualTo(TakeOffer), "A held key must not ask for a price.");

            // The price bar lies above the offer.
            yield return Press(gamepad, GamepadButton.DpadUp);
            Assert.That(conversation.Selected, Is.EqualTo(AskForMore));

            yield return Press(gamepad, GamepadButton.DpadLeft);
            Assert.That(conversation.Selected, Is.EqualTo(AskForMore));
            Assert.That(conversation.Price, Is.EqualTo(highest - 1));
            Assert.That(conversation.Options[AskForMore], Is.EqualTo($"Ask for {highest - 1} coins"));

            yield return Press(gamepad, GamepadButton.DpadRight);
            Assert.That(conversation.Price, Is.EqualTo(highest));

            yield return Press(gamepad, GamepadButton.DpadDown);
            Assert.That(conversation.Selected, Is.EqualTo(TakeOffer));

            // Left and right are only for the price.
            yield return Press(gamepad, GamepadButton.DpadRight);
            yield return Press(gamepad, GamepadButton.DpadLeft);
            Assert.That(conversation.Selected, Is.EqualTo(TakeOffer));
            Assert.That(conversation.Price, Is.EqualTo(highest));

            yield return Press(gamepad, GamepadButton.DpadDown);
            Assert.That(conversation.Selected, Is.EqualTo(PutItBack));
        }

        [UnityTest]
        [Category("Customers")]
        public IEnumerator AMouseCanSetThePriceOnTheBarAndAskForIt()
        {
            EnterShop();
            (Gamepad _, Mouse mouse) = AddAGamepadAndAMouse();
            yield return MeetTheFirstCustomerAndLookAround();
            Offer(StartingCurio(true));
            int lowest = flow.Haggling.Offer + 1;
            int highest = flow.Haggling.HighestAsk;
            yield return WaitFrames(2);
            Rect track = conversation.TrackOnScreen();
            var start = new Vector2(track.xMin + 1f, Screen.height - track.center.y);
            var end = new Vector2(track.xMax - 1f, start.y);

            // A click on the track sets the price, and holding drags it. Neither asks for it.
            yield return Send(mouse, new MouseState { position = start });
            yield return Send(mouse, new MouseState { position = start }.WithButton(MouseButton.Left));
            Assert.That(conversation.Price, Is.EqualTo(lowest));
            yield return Send(mouse, new MouseState { position = end }.WithButton(MouseButton.Left));
            Assert.That(conversation.Price, Is.EqualTo(highest));
            yield return Send(mouse, new MouseState { position = start }.WithButton(MouseButton.Left));
            yield return Send(mouse, new MouseState { position = start });
            Assert.That(conversation.Price, Is.EqualTo(lowest));
            Assert.That(flow.Sales.CuriosSold, Is.Zero);
            int coins = flow.Wallet.Coins;

            Rect ask = conversation.AskOnScreen();
            var onAsk = new Vector2(ask.center.x, Screen.height - ask.center.y);
            yield return Send(mouse, new MouseState { position = onAsk });
            yield return Send(mouse, new MouseState { position = onAsk }.WithButton(MouseButton.Left));
            yield return Send(mouse, new MouseState { position = onAsk });

            Assert.That(flow.Wallet.Coins, Is.EqualTo(coins + lowest));
        }

        private static IEnumerator Press(Gamepad gamepad, GamepadButton button)
        {
            yield return Send(gamepad, new GamepadState(button));
            yield return Send(gamepad, new GamepadState());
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
            panel = Object.FindFirstObjectByType<CurioPanel>();
            panelMenu = panel.GetComponent<PlaceholderMenu>();
            summary = Object.FindFirstObjectByType<DaySummary>();
            summaryMenu = summary.GetComponent<PlaceholderMenu>();
            clock = Object.FindFirstObjectByType<ShopClock>();
            street = Object.FindFirstObjectByType<StreetView>();
            bar = Object.FindFirstObjectByType<DayBar>(FindObjectsInactive.Include);
            conversation = Object.FindFirstObjectByType<ConversationBox>(FindObjectsInactive.Include);
        }

        /// <summary>Adds unidentified curios to the storage, and lays them out as after a night.</summary>
        private CurioItem[] BringHome(params string[] assetNames)
        {
            CurioItem[] finds = assetNames
                .Select(assetName => new CurioItem(
                    AssetDatabase.LoadAssetAtPath<CurioData>($"Assets/Data/Curios/{assetName}.asset")))
                .ToArray();
            foreach (CurioItem find in finds)
                flow.Storage.Add(find);
            shop.ShowCurios(flow.Storage.Shelves, flow.Storage.Unshelved);
            selection.Use(shop.Spots, shop.Counter);
            return finds;
        }

        private ShopSpot SpotOf(CurioItem curio) => shop.Spots.First(spot => spot.Curio == curio);

        private void LookAt(CurioItem curio)
        {
            selection.Select(SpotOf(curio));
            selection.Choose();
        }

        private (Gamepad, Mouse) AddAGamepadAndAMouse()
        {
            // Tests run in batch mode, where the game never has the focus.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var gamepad = InputSystem.AddDevice<Gamepad>();
            devices.Add(gamepad);
            var mouse = InputSystem.AddDevice<Mouse>();
            devices.Add(mouse);
            return (gamepad, mouse);
        }

        /// <summary>Goes on, after closing, past the summary until the player can select the bed.</summary>
        private IEnumerator GoToBedroom()
        {
            Time.timeScale = 10f;
            yield return WaitUntil(() => summary.IsOpen, "The day was not summed up.");
            summaryMenu.Choose(0);
            yield return WaitUntil(() => selection.enabled, "The bedroom did not show.");
            Time.timeScale = timeScale;
        }

        /// <summary>Opens the shop, and waits for the first customer.</summary>
        private IEnumerator MeetTheFirstCustomer()
        {
            flow.Advance();
            flow.Advance();
            yield return WaitForTheCustomer();
        }

        private void HearTheCustomerOut()
        {
            Assert.That(conversation.IsOpen, Is.True, "The customer does not speak.");
            while (!conversation.IsAtLastLine)
                conversation.GoOn();
        }

        private IEnumerator MeetTheFirstCustomerAndLookAround()
        {
            yield return MeetTheFirstCustomer();
            HearTheCustomerOut();
            conversation.Choose(LookAround);
        }

        /// <param name="isWanted">Whether the customer who is in the shop is looking for it.</param>
        private CurioItem StartingCurio(bool isWanted) =>
            flow.Storage.Shelved.First(curio => flow.CurrentRequest.IsFulfilledBy(curio.Data) == isWanted);

        private void Offer(CurioItem curio)
        {
            LookAt(curio);
            panelMenu.Choose(0);
        }

        private void SeeTheCustomerOut()
        {
            HearTheCustomerOut();
            conversation.Choose(SeeOut);
        }

        /// <summary>Waits until the coming customer stands at the counter. Time stands still meanwhile.</summary>
        private IEnumerator WaitForTheCustomer()
        {
            Time.timeScale = 10f;
            yield return WaitUntil(() => shop.IsCustomerAtCounter, "The customer did not reach the counter.");
            Time.timeScale = timeScale;
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, string failure)
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), failure);
                yield return null;
            }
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

        private void CloseTheShop()
        {
            // Opening, two steps for each customer, and closing.
            for (int i = 0; i < 2 + 2 * CustomersADay; i++)
                flow.Advance();
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Closed));
        }

        private int CustomersADay => flow.Day.CustomersOfDay().Length;

        /// <summary>How long a whole day of waiting takes.</summary>
        private float DaySeconds => (flow.Hours.Closing - flow.Hours.Opening) * flow.Day.SecondsPerHour;

        /// <param name="number">Counts the customers of a day, from 0.</param>
        private float Arrival(int number)
        {
            ShopHours hours = flow.Day.CreateHours();
            hours.Skip(number);
            return hours.Now;
        }

        /// <summary>The clock goes round after twelve.</summary>
        private void AssertTheClockShows(float hour) =>
            Assert.That(Mathf.DeltaAngle(clock.ShownHour * 30f, hour * 30f), Is.EqualTo(0f).Within(0.3f),
                $"The clock shows {clock.ShownHour} instead of {hour}.");

        private void AssertTheShopShows(GamePhase phase)
        {
            Assert.That(flow.Cycle.Phase, Is.EqualTo(phase));
            Assert.That(shop.IsOpen, Is.EqualTo(phase != GamePhase.Preparation && phase != GamePhase.Closed),
                $"In {phase}.");
            Assert.That(shop.HasCustomer, Is.EqualTo(phase == GamePhase.CustomerInteraction), $"In {phase}.");
            if (phase != GamePhase.Closed)
                Assert.That(selection.Current, Is.SameAs(shop.Counter));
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
