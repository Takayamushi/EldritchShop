using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Game
{
    /// <summary>A placeholder that names the current phase. At night it also moves to the next one with a key.</summary>
    public sealed class PhasePanel : MonoBehaviour
    {
        private const int LineLength = 54;

        [SerializeField] private GameFlow flow;

        private readonly GUIContent content = new GUIContent();

        public string Text => content.text;

        private void Awake() => useGUILayout = false;

        private void OnEnable()
        {
            flow.Cycle.PhaseChanged += Describe;
            flow.Wallet.Changed += DescribeCurrentPhase;
            flow.Storage.Changed += DescribeCurrentPhase;
            flow.RequestHeard += DescribeCurrentPhase;
        }

        private void OnDisable()
        {
            flow.Cycle.PhaseChanged -= Describe;
            flow.Wallet.Changed -= DescribeCurrentPhase;
            flow.Storage.Changed -= DescribeCurrentPhase;
            flow.RequestHeard -= DescribeCurrentPhase;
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
                    return "a customer is here, time has stopped" + HeardRequest();
                default:
                    return "the shop is closed";
            }
        }

        private string HeardRequest() => flow.HeardRequest.Length == 0
            ? string.Empty
            : "\n" + Wrap($"{flow.CurrentCustomer.FirstName}: \u201c{flow.HeardRequest}\u201d");

        /// <summary>Breaks a long text into lines, so that the panel stays clear of the time of day.</summary>
        private static string Wrap(string text)
        {
            var wrapped = new StringBuilder();
            int length = 0;
            foreach (string word in text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
            {
                if (length > 0)
                {
                    bool isFull = length + 1 + word.Length > LineLength;
                    wrapped.Append(isFull ? '\n' : ' ');
                    length = isFull ? 0 : length + 1;
                }

                wrapped.Append(word);
                length += word.Length;
            }

            return wrapped.ToString();
        }

        private void OnGUI() => PlaceholderPanel.Draw(content, Vector2.zero);
    }
}
