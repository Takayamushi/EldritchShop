using EldritchShop.Shop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Game
{
    /// <summary>A placeholder that names the current phase. At night it also moves to the next one with a key.</summary>
    public sealed class PhasePanel : MonoBehaviour
    {
        [SerializeField] private GameFlow flow;
        [Tooltip("Shown in this order, one for each customer interaction of the day.")]
        [SerializeField] private CustomerData[] customers;

        private readonly GUIContent content = new GUIContent();

        private void Awake() => useGUILayout = false;

        private void OnEnable()
        {
            flow.Cycle.PhaseChanged += Describe;
            flow.Wallet.Changed += DescribeCurrentPhase;
            flow.Storage.Changed += DescribeCurrentPhase;
        }

        private void OnDisable()
        {
            flow.Cycle.PhaseChanged -= Describe;
            flow.Wallet.Changed -= DescribeCurrentPhase;
            flow.Storage.Changed -= DescribeCurrentPhase;
        }

        private void Start() => DescribeCurrentPhase();

        private void Update()
        {
            bool isPressed = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame
                || Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
            // By day, the player moves on at the counter of the shop, and in bed.
            if (isPressed && flow.Cycle.IsNight)
                flow.Advance();
        }

        private void DescribeCurrentPhase() => Describe(flow.Cycle.Phase);

        private void Describe(GamePhase phase)
        {
            DayNightCycle cycle = flow.Cycle;
            string time = cycle.IsNight ? "Night" : "Day";
            string controls = cycle.IsNight
                ? "Enter, or Start on a gamepad: continue"
                : "Mouse, or arrows and Enter, or a gamepad: use the shop";
            content.text = $"{time} {cycle.DayNumber}: {TextFor(phase)}\nCoins: {flow.Wallet.Coins}\n\n{controls}";
        }

        private string TextFor(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.Exploration:
                    return "exploring the dungeon";
                case GamePhase.RewardOverview:
                    return "reward overview";
                case GamePhase.Preparation:
                    return "preparing the shop\n"
                        + $"For sale on the shelves: {flow.Storage.Shelved.Count}, on the counter: {flow.Storage.Unshelved.Count}\n"
                        + "Choose a curio to identify it, price it or put it up for sale";
                case GamePhase.OpenShop:
                    return "the shop is open, time is running";
                case GamePhase.CustomerInteraction:
                    return "a customer is here, time has stopped\n" + CurrentCustomer();
                default:
                    return "the shop is closed";
            }
        }

        private string CurrentCustomer()
        {
            if (customers.Length == 0)
                return string.Empty;

            CustomerData customer = customers[(flow.Cycle.CustomersToday - 1) % customers.Length];
            return $"{customer.DisplayName}: \"{customer.Requests[0].Description}\"";
        }

        private void OnGUI() => PlaceholderPanel.Draw(content, Vector2.zero);
    }
}
