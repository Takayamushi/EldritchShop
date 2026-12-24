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
        [SerializeField, Min(0)] private int customersPerDay = 2;
        [Tooltip("On the shelves when a new game starts, already identified.")]
        [SerializeField] private CurioData[] startingCurios;
        [Tooltip("Coins at the start of a new game. Enough to identify every curio of the first night.")]
        [SerializeField, Min(0)] private int startingCoins = 15;
        [Tooltip("Coins to identify one curio.")]
        [SerializeField, Min(1)] private int identificationFee = 5;

        private readonly List<CurioItem> lastFinds = new List<CurioItem>();
        private string loadedScene;
        private bool isDayTest;
        private DungeonRun run;

        public DayNightCycle Cycle { get; } = new DayNightCycle();

        public Inventory Storage { get; } = new Inventory();

        public Wallet Wallet { get; } = new Wallet();

        public Identification Identification { get; private set; }

        /// <summary>What the player brought back from the latest night.</summary>
        public IReadOnlyList<CurioItem> LastFinds => lastFinds;

        public bool IsAnotherCustomerComing => Cycle.CustomersToday < customersPerDay;

        /// <summary>Raised in place of the night while only the day is tested.</summary>
        public event Action DayTestEnded;

        /// <summary>True from the change of phase until its scene is ready.</summary>
        public bool IsLoading { get; private set; }

        private void Awake()
        {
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
        /// Takes the usual next step. A stand-in for what will end each phase,
        /// such as a customer coming in.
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
                case GamePhase.OpenShop when IsAnotherCustomerComing:
                    Cycle.ReceiveCustomer();
                    break;
                case GamePhase.OpenShop:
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
