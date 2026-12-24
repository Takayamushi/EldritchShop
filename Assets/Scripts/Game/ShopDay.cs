using System.Collections;
using EldritchShop.Shop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Game
{
    /// <summary>Runs the shop scene through the phases of a day, until the player goes to sleep.</summary>
    public sealed class ShopDay : MonoBehaviour
    {
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 1f);

        [SerializeField] private ShopView shop;
        [Tooltip("Disabled in the scene, until the day begins.")]
        [SerializeField] private ShopSelection selection;
        [SerializeField] private FallingAsleep fallingAsleep;

        private readonly GUIContent content = new GUIContent();
        private GameFlow flow;

        /// <summary>Tells what the selected spot is or does. Empty while nothing can be selected.</summary>
        public string Text => content.text;

        private void Awake() => useGUILayout = false;

        public void Begin(GameFlow newFlow)
        {
            flow = newFlow;
            flow.Cycle.PhaseChanged += Show;
            selection.Selected += Describe;
            selection.Chosen += Choose;

            shop.ShowCurios(flow.Storage.Curios);
            selection.enabled = true;
            Show(flow.Cycle.Phase);
        }

        private void OnDestroy()
        {
            if (flow != null)
                flow.Cycle.PhaseChanged -= Show;
        }

        /// <summary>Selects the spot that leads on, so that choosing again and again leads through the day.</summary>
        private void Show(GamePhase phase)
        {
            if (flow.Cycle.IsNight)
            {
                StopSelecting();
                return;
            }

            bool isEvening = phase == GamePhase.Closed;
            shop.SetEvening(isEvening);
            selection.Select(isEvening ? shop.Bed : shop.Door);
        }

        private void Choose(ShopSpot spot)
        {
            bool isEvening = flow.Cycle.Phase == GamePhase.Closed;
            if (spot.Kind == ShopSpotKind.Door && !isEvening)
                flow.Advance();
            else if (spot.Kind == ShopSpotKind.Bed && isEvening)
                StartCoroutine(GoToSleep());
        }

        private IEnumerator GoToSleep()
        {
            StopSelecting();
            shop.PutOutLamp();
            yield return fallingAsleep.Play(flow.Cycle.DayNumber, InputSystem.actions.FindAction("Shop/Select", true));
            flow.Advance();
        }

        private void StopSelecting()
        {
            selection.enabled = false;
            content.text = string.Empty;
        }

        private void Describe(ShopSpot spot) => content.text = TextFor(spot);

        private string TextFor(ShopSpot spot)
        {
            switch (spot.Kind)
            {
                case ShopSpotKind.Shelf:
                    return "An empty shelf";
                case ShopSpotKind.Curio:
                    return spot.Curio.DisplayName;
                case ShopSpotKind.Door:
                    return DoorText();
                default:
                    return flow.Cycle.Phase == GamePhase.Closed
                        ? "Blow out the lamp and go to sleep"
                        : "Your bed. It is too early to sleep.";
            }
        }

        private string DoorText()
        {
            switch (flow.Cycle.Phase)
            {
                case GamePhase.Preparation:
                    return "Open the shop";
                case GamePhase.OpenShop:
                    return flow.IsAnotherCustomerComing ? "Wait for a customer" : "Close the shop";
                case GamePhase.CustomerInteraction:
                    return "See the customer out";
                default:
                    return "The door is locked for the night";
            }
        }

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(content.text))
                PlaceholderPanel.Draw(content, BottomCenter);
        }
    }
}
