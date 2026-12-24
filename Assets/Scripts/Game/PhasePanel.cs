using EldritchShop.Shop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Game
{
    /// <summary>A placeholder that names the current phase and moves to the next one with a key.</summary>
    public sealed class PhasePanel : MonoBehaviour
    {
        [SerializeField] private GameFlow flow;
        [Tooltip("Shown in this order, one for each customer interaction of the day.")]
        [SerializeField] private CustomerData[] customers;

        private readonly GUIContent content = new GUIContent();
        private GUIStyle style;

        private void Awake() => useGUILayout = false;

        private void OnEnable() => flow.Cycle.PhaseChanged += Describe;

        private void OnDisable() => flow.Cycle.PhaseChanged -= Describe;

        private void Start() => Describe(flow.Cycle.Phase);

        private void Update()
        {
            bool isPressed = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame
                || Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
            if (isPressed)
                flow.Advance();
        }

        private void Describe(GamePhase phase)
        {
            DayNightCycle cycle = flow.Cycle;
            string time = cycle.IsNight ? "Night" : "Day";
            content.text = $"{time} {cycle.DayNumber}: {TextFor(phase)}\n\nEnter, or Start on a gamepad: continue";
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
                    return "preparing the shop";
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

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = false };
                style.normal.textColor = Color.white;
                style.padding = new RectOffset(12, 12, 10, 10);
            }

            // 24 pixels at 1080p.
            style.fontSize = Mathf.Max(12, Screen.height / 45);
            GUI.Box(new Rect(new Vector2(16f, 16f), style.CalcSize(content)), content, style);
        }
    }
}
