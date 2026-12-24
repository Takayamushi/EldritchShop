using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        [Tooltip("Everyone who may visit the shop. The easiest to haggle with come first.")]
        [SerializeField] private CustomerData[] customerPool = Array.Empty<CustomerData>();
        [Tooltip("The hours at which customers come, one for each customer of a day. The shop is open from 9 to 17.")]
        [SerializeField] private float[] arrivalHours = { 11f, 14f };
        [Tooltip("How long an hour in the shop takes while nobody is being served.")]
        [SerializeField, Min(0.01f)] private float secondsPerHour = 5f;
        [Tooltip("On the shelves when a new game starts, already identified.")]
        [SerializeField] private CurioData[] startingCurios;
        [Tooltip("Coins at the start of a new game. Enough to identify every curio of the first night.")]
        [SerializeField, Min(0)] private int startingCoins = 15;
        [Tooltip("Coins to identify one curio.")]
        [SerializeField, Min(1)] private int identificationFee = 5;

        private readonly List<CurioItem> lastFinds = new List<CurioItem>();
        private CustomerData[] customersOfDay;
        private string loadedScene;
        private bool isDayTest;
        private DungeonRun run;

        public DayNightCycle Cycle { get; } = new DayNightCycle();

        public Inventory Storage { get; } = new Inventory();

        public Wallet Wallet { get; } = new Wallet();

        public Identification Identification { get; private set; }

        public ShopHours Hours { get; private set; }

        public DaySales Sales { get; } = new DaySales();

        /// <summary>What the player brought back from the latest night.</summary>
        public IReadOnlyList<CurioItem> LastFinds => lastFinds;

        public bool IsAnotherCustomerComing => Cycle.CustomersToday < customersOfDay.Length;

        /// <summary>The customer who came in last. Only during the day, once someone has come.</summary>
        public CustomerData CurrentCustomer => customersOfDay[Cycle.CustomersToday - 1];

        /// <summary>Raised in place of the night while only the day is tested.</summary>
        public event Action DayTestEnded;

        /// <summary>True from the change of phase until its scene is ready.</summary>
        public bool IsLoading { get; private set; }

        private void Awake()
        {
            customersOfDay = customerPool.OrderBy(customer => customer.HagglingStyle).Take(arrivalHours.Length).ToArray();
            Hours = new ShopHours(arrivalHours.Take(customersOfDay.Length).ToArray());
            Cycle.PhaseChanged += StartDayIn;
            Cycle.PhaseChanged += ShowSceneFor;
            Wallet.Earn(startingCoins);
            Identification = new Identification(Storage, Wallet, identificationFee);
            foreach (CurioData curio in startingCurios)
            {
                var item = new CurioItem(curio);
                item.Identify();
                Storage.Add(item);
                Storage.PutOnShelf(item);
            }
        }

        private void Start() => ShowSceneFor(Cycle.Phase);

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

        /// <summary>
        /// Lets time pass in the open shop. At the right hours, customers come in and the shop closes.
        /// </summary>
        public void PassTime(float seconds)
        {
            if (Cycle.IsTimeRunning && Hours.Pass(seconds / secondsPerHour, Cycle.CustomersToday))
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
                    Hours.Skip(Cycle.CustomersToday);
                    if (IsAnotherCustomerComing)
                        Cycle.ReceiveCustomer();
                    else
                        Cycle.CloseShop();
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
                var item = new CurioItem(curio);
                lastFinds.Add(item);
                Storage.Add(item);
            }
        }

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
