using System;
using System.Collections;
using EldritchShop.Dungeon;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EldritchShop.Game
{
    /// <summary>
    /// Runs the day and night cycle from the Main scene, which stays loaded,
    /// and loads the dungeon or shop scene beside it to fit the phase.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private string dungeonScene = "Dungeon";
        [SerializeField] private string shopScene = "Shop";
        [SerializeField, Min(0)] private int customersPerDay = 2;

        private string loadedScene;
        private DungeonRun run;

        public DayNightCycle Cycle { get; } = new DayNightCycle();

        /// <summary>True from the change of phase until its scene is ready.</summary>
        public bool IsLoading { get; private set; }

        private void Awake() => Cycle.PhaseChanged += EnterPhase;

        private void Start() => ShowSceneFor(Cycle.Phase);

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
                    Cycle.EndExploration();
                    break;
                case GamePhase.RewardOverview:
                    Cycle.WakeUp();
                    break;
                case GamePhase.Preparation:
                    Cycle.OpenShop();
                    break;
                case GamePhase.OpenShop when Cycle.CustomersToday < customersPerDay:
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

        private void EnterPhase(GamePhase phase)
        {
            if (phase == GamePhase.RewardOverview)
                run.Stop();
            ShowSceneFor(phase);
        }

        private void ShowSceneFor(GamePhase phase)
        {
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
                run.Ended += Cycle.EndExploration;
            }

            IsLoading = false;
        }
    }
}
