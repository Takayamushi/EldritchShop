using System;
using System.Collections;
using System.Collections.Generic;
using EldritchShop.Dungeon;
using EldritchShop.Shop;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EldritchShop.Game
{
    /// <summary>
    /// Runs the day and night cycle from the Main scene, which stays loaded,
    /// and loads the dungeon or shop scene beside it to fit the phase.
    /// A new game starts when this object is activated.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private string dungeonScene = "Dungeon";
        [SerializeField] private string shopScene = "Shop";
        [SerializeField] private ShopDayData day;
        [SerializeField] private MoneyData money;
        [SerializeField] private HagglingData haggling;

        private readonly List<CurioItem> lastFinds = new List<CurioItem>();
        private CustomerData[] customersOfDay;
        private string loadedScene;
        private bool isDayTest;
        private GameSave pendingSave;
        private DungeonRun run;

        public DayNightCycle Cycle { get; } = new DayNightCycle();

        public Inventory Storage { get; } = new Inventory();

        public Wallet Wallet { get; } = new Wallet();

        public Identification Identification { get; private set; }

        public ShopDayData Day => day;

        public ShopHours Hours { get; private set; }

        public DaySales Sales { get; } = new DaySales();

        /// <summary>What the player brought back from the latest night.</summary>
        public IReadOnlyList<CurioItem> LastFinds => lastFinds;

        public bool IsAnotherCustomerComing => Cycle.CustomersToday < customersOfDay.Length;

        /// <summary>The customer who came in last. Only during the day, once someone has come.</summary>
        public CustomerData CurrentCustomer => customersOfDay[Cycle.CustomersToday - 1];

        /// <summary>The haggling with the customer who came in last. Null until someone has come.</summary>
        public Haggling Haggling { get; private set; }

        /// <summary>What the customer who came in last is looking for.</summary>
        public CustomerRequest CurrentRequest => CurrentCustomer.Requests[0];

        /// <summary>The request of the customer in the shop, in their own words. Empty until the player has heard it.</summary>
        public string HeardRequest { get; private set; } = string.Empty;

        public event Action RequestHeard;

        /// <summary>Raised in place of the night while only the day is tested.</summary>
        public event Action DayTestEnded;

        /// <summary>True from the change of phase until its scene is ready.</summary>
        public bool IsLoading { get; private set; }

        private void Awake()
        {
            customersOfDay = day.CustomersOfDay();
            Hours = day.CreateHours();
            Cycle.PhaseChanged += StartDayIn;
            Cycle.PhaseChanged += ShowSceneFor;
            Cycle.PhaseChanged += SaveMorning;
            Identification = new Identification(Storage, Wallet, money.IdentificationFee);
            if (pendingSave != null)
                Restore(pendingSave);
            else
                StartNewGame();
        }

        private void Start()
        {
            ShowSceneFor(Cycle.Phase);
            SaveMorning(Cycle.Phase);
        }

        /// <summary>
        /// Makes the next activation continue a saved game, instead of starting a new one.
        /// Call this before the object is activated.
        /// </summary>
        public void ContinueFrom(GameSave save) => pendingSave = save;

        /// <summary>
        /// Goes on to the second morning, as if the player had brought curios back from the first night.
        /// Falling asleep then ends the test. Call this right after a new game has been activated.
        /// </summary>
        public void BeginDayTest(IEnumerable<CurioData> finds)
        {
            isDayTest = true;
            Store(finds);
            Cycle.SkipToNextMorning();
        }

        /// <summary>Call this once the customer has said everything.</summary>
        public void HearRequest()
        {
            HeardRequest = CurrentRequest.Reminder;
            RequestHeard?.Invoke();
        }

        /// <summary>The curio leaves the shop, and the player gets the coins.</summary>
        public void Sell(CurioItem curio, int price)
        {
            Storage.Remove(curio);
            Wallet.Earn(price);
            Sales.Add(price);
        }

        /// <summary>
        /// Lets time pass in the open shop. At the right hours, customers come in and the shop closes.
        /// </summary>
        public void PassTime(float seconds)
        {
            if (Cycle.IsTimeRunning && Hours.Pass(seconds / day.SecondsPerHour, Cycle.CustomersToday))
                Advance();
        }

        /// <summary>
        /// Takes the usual next step. In the open shop, that skips the time until the next customer comes,
        /// or until the shop closes.
        /// </summary>
        public void Advance()
        {
            if (IsLoading)
                return;

            switch (Cycle.Phase)
            {
                case GamePhase.Exploration:
                    EndNight();
                    break;
                case GamePhase.RewardOverview:
                    Cycle.WakeUp();
                    break;
                case GamePhase.Preparation:
                    Cycle.OpenShop();
                    break;
                case GamePhase.OpenShop:
                    HeardRequest = string.Empty;
                    Hours.Skip(Cycle.CustomersToday);
                    if (IsAnotherCustomerComing)
                    {
                        CustomerData next = customersOfDay[Cycle.CustomersToday];
                        Haggling = new Haggling(haggling, next.HagglingStyle, UnityEngine.Random.value);
                        Cycle.ReceiveCustomer();
                    }
                    else
                    {
                        Cycle.CloseShop();
                    }

                    break;
                case GamePhase.CustomerInteraction:
                    Cycle.SeeCustomerOut();
                    break;
                case GamePhase.Closed:
                    Cycle.GoToSleep();
                    break;
                default:
                    throw new InvalidOperationException($"No step follows {Cycle.Phase}.");
            }
        }

        /// <summary>Stores the finds before the phase changes, so that everyone who hears of the change can read them.</summary>
        private void EndNight()
        {
            run.Stop();
            Store(run.FoundCurios);
            Cycle.EndExploration();
        }

        private void Store(IEnumerable<CurioData> finds)
        {
            lastFinds.Clear();
            foreach (CurioData curio in finds)
            {
                CurioItem item = CreateItem(curio);
                lastFinds.Add(item);
                Storage.Add(item);
            }
        }

        private void StartNewGame()
        {
            Wallet.Earn(money.StartingCoins);
            foreach (CurioData curio in money.StartingCurios)
            {
                CurioItem item = CreateItem(curio);
                item.Identify();
                Storage.Add(item);
                Storage.PutOnShelf(item);
            }
        }

        /// <summary>Brings back the morning of a saved day, with the coins and the curios of the player.</summary>
        private void Restore(GameSave save)
        {
            Cycle.ResumeMorning(save.day);
            Wallet.Earn(save.coins);
            foreach (SavedCurio saved in save.curios)
            {
                CurioItem item = CreateItem(money.FindCurio(saved.curio));
                if (saved.identified)
                    item.Identify();
                item.SetPrice(saved.price);
                Storage.Add(item);
                if (saved.shelf >= 0)
                    Storage.PlaceOnShelf(item, saved.shelf);
            }

            foreach (string name in save.collected)
                Storage.MarkCollected(money.FindCurio(name));
        }

        /// <summary>Saves the morning of each day, so that the game can be continued from there.</summary>
        private void SaveMorning(GamePhase phase)
        {
            if (phase != GamePhase.Preparation || isDayTest)
                return;
            SaveFile.Write(GameSave.Capture(Cycle.DayNumber, Wallet.Coins, Storage, money.AllCurios));
        }

        private CurioItem CreateItem(CurioData curio) => new CurioItem(curio, money.PriceStep, money.HighestPrice);

        private void StartDayIn(GamePhase phase)
        {
            if (phase != GamePhase.Preparation)
                return;
            Hours.StartDay();
            Sales.StartDay();
        }

        private void ShowSceneFor(GamePhase phase)
        {
            if (isDayTest && Cycle.IsNight)
            {
                DayTestEnded?.Invoke();
                return;
            }

            string scene = Cycle.IsNight ? dungeonScene : shopScene;
            if (scene != loadedScene)
                StartCoroutine(SwitchTo(scene));
        }

        private IEnumerator SwitchTo(string scene)
        {
            IsLoading = true;
            string previous = loadedScene;
            loadedScene = scene;

            if (previous != null)
                yield return SceneManager.UnloadSceneAsync(previous);

            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(scene));

            if (scene == dungeonScene)
            {
                run = FindFirstObjectByType<DungeonRun>();
                run.Ended += EndNight;
                run.RemoveCurios(Storage.HasCollected);
            }
            else
            {
                FindFirstObjectByType<ShopDay>().Begin(this);
            }

            IsLoading = false;
        }
    }
}
