using System.Collections;
using System.Linq;
using EldritchShop.Shop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Game
{
    /// <summary>Runs the shop scene through the phases of a day, and the evening in the bedroom.</summary>
    public sealed class ShopDay : MonoBehaviour
    {
        [SerializeField] private ShopView shop;
        [Tooltip("Inactive in the scene, until the shop has closed.")]
        [SerializeField] private BedroomView bedroom;
        [Tooltip("Disabled in the scene, until the day begins.")]
        [SerializeField] private ShopSelection selection;
        [SerializeField] private CurioPanel curioPanel;
        [SerializeField] private DaySummary summary;
        [SerializeField] private FallingAsleep fallingAsleep;
        [SerializeField] private ScreenFade fade;
        [SerializeField] private DayBar bar;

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
            curioPanel.Closed += PutCurioBack;
            shop.CustomerArrived += DescribeAgain;
            summary.Closed += LeaveShop;

            shop.ShowCurios(flow.Storage.Shelves, flow.Storage.Unshelved);
            selection.enabled = true;
            selection.Use(shop.Spots, shop.Counter);
        }

        private void Update()
        {
            if (flow == null)
                return;

            // Looking at a curio takes no time, so that nobody comes in behind the panel.
            if (!curioPanel.IsOpen)
                flow.PassTime(Time.deltaTime);

            bool isVisit = flow.Cycle.Phase == GamePhase.CustomerInteraction;
            shop.ShowTime(flow.Hours.Now, flow.Hours.PartPassed, isVisit);
            bar.enabled = (isVisit || flow.Cycle.Phase == GamePhase.OpenShop) && !curioPanel.IsOpen;
            if (bar.enabled)
                bar.Show(flow.Hours, isVisit);
        }

        private void OnDestroy()
        {
            if (flow != null)
                flow.Cycle.PhaseChanged -= Show;
        }

        private void Show(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.OpenShop:
                    shop.SetOpen(true);
                    shop.SeeCustomerOut();
                    break;
                case GamePhase.CustomerInteraction:
                    shop.BringCustomerIn(flow.Cycle.CustomersToday - 1, flow.Day.CustomerWalkSeconds);
                    break;
                case GamePhase.Closed:
                    shop.SetOpen(false);
                    StartCoroutine(SumUpDay());
                    return;
                case GamePhase.Exploration:
                    StopAllCoroutines();
                    StopSelecting();
                    return;
            }

            // The counter leads on, so that choosing again and again leads through the day.
            selection.Select(shop.Counter);
        }

        private IEnumerator SumUpDay()
        {
            StopSelecting();
            yield return new WaitForSeconds(flow.Day.SecondsBeforeSummary);
            summary.Open(flow.Cycle.DayNumber, flow.Cycle.CustomersToday, flow.Sales);
        }

        private void LeaveShop() => StartCoroutine(GoToBedroom());

        private IEnumerator GoToBedroom()
        {
            yield return fade.FadeTo(1f);
            shop.gameObject.SetActive(false);
            bedroom.gameObject.SetActive(true);
            yield return fade.FadeTo(0f);
            selection.enabled = true;
            selection.Use(bedroom.Spots, bedroom.Bed);
        }

        private void Choose(ShopSpot spot)
        {
            if (spot.Kind == ShopSpotKind.Counter)
                UseCounter();
            else if (spot.Kind == ShopSpotKind.Bed)
                StartCoroutine(GoToSleep());
            else
                LookAt(spot.Curio);
        }

        private void UseCounter()
        {
            // While the shop is open, customers come by themselves. Someone who is still walking up cannot be sent away,
            // because the player may have meant to choose something else.
            if (flow.Cycle.Phase == GamePhase.Preparation || shop.IsCustomerAtCounter)
                flow.Advance();
        }

        private void LookAt(CurioItem curio)
        {
            StopSelecting();
            curioPanel.Open(curio, flow.Storage, flow.Identification, flow.Cycle.Phase == GamePhase.Preparation);
        }

        private void PutCurioBack()
        {
            // It looks different once it is identified, and may stand somewhere else.
            CurioItem curio = selection.Current.Curio;
            shop.ShowCurios(flow.Storage.Shelves, flow.Storage.Unshelved);
            selection.enabled = true;
            selection.Use(shop.Spots, shop.Spots.First(spot => spot.Curio == curio));
        }

        private IEnumerator GoToSleep()
        {
            StopSelecting();
            bedroom.PutOutLamp();
            yield return fallingAsleep.Play(flow.Cycle.DayNumber, InputSystem.actions.FindAction("Shop/Select", true));
            flow.Advance();
        }

        private void StopSelecting()
        {
            selection.enabled = false;
            content.text = string.Empty;
        }

        private void DescribeAgain()
        {
            if (selection.enabled)
                Describe(selection.Current);
        }

        private void Describe(ShopSpot spot) => content.text = TextFor(spot);

        private string TextFor(ShopSpot spot)
        {
            switch (spot.Kind)
            {
                case ShopSpotKind.Curio:
                    return CurioText(spot.Curio);
                case ShopSpotKind.Counter:
                    return CounterText();
                default:
                    return "Blow out the lamp and go to sleep";
            }
        }

        private string CurioText(CurioItem curio) => flow.Storage.IsShelved(curio)
            ? $"{curio.DisplayName}\nFor sale for {curio.Price} coins"
            : curio.DisplayName;

        private string CounterText()
        {
            switch (flow.Cycle.Phase)
            {
                case GamePhase.Preparation:
                    return "Open the shop";
                case GamePhase.CustomerInteraction:
                    string customer = flow.CurrentCustomer.FirstName;
                    return shop.IsCustomerAtCounter ? $"See {customer} out" : $"{customer} is coming";
                default:
                    return "Waiting for customers";
            }
        }

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(content.text))
                PlaceholderPanel.DrawBeside(content, selection.CurrentOnScreen);
        }
    }
}
