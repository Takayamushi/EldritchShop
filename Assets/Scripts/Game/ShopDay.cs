using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Shop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Game
{
    /// <summary>Runs the shop scene through the phases of a day, and the evening in the bedroom.</summary>
    public sealed class ShopDay : MonoBehaviour
    {
        // The options at the end of a conversation.
        private const int LookAround = 0;
        private const int SeeOut = 1;

        // The options while haggling.
        private const int AskForMore = 0;
        private const int TakeOffer = 1;
        private const int NoOption = -1;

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
        [Tooltip("Disabled in the scene, until a customer speaks.")]
        [SerializeField] private ConversationBox conversation;

        private readonly GUIContent content = new GUIContent();
        private readonly List<Action> answers = new List<Action>();
        private GameFlow flow;

        // What the player is about to ask for while haggling.
        private int price;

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
            curioPanel.Offered += Offer;
            shop.CustomerArrived += Greet;
            conversation.Chosen += Answer;
            conversation.Adjusted += AdjustPrice;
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
            // While the shop is open, customers come by themselves. Someone who is still walking up cannot be spoken to.
            if (flow.Cycle.Phase == GamePhase.Preparation)
                flow.Advance();
            else if (shop.IsCustomerAtCounter)
                Talk(new[] { flow.CurrentRequest.Reminder }, SeeOut);
        }

        /// <summary>Lets a customer who has just come to the counter speak.</summary>
        private void Greet()
        {
            // The customer waits until the player has put the curio back.
            if (!curioPanel.IsOpen)
                Talk(flow.CurrentRequest.Lines, LookAround);
        }

        /// <summary>Lets the customer say what they are looking for.</summary>
        private void Talk(IEnumerable<string> lines, int selected) => Say(lines, selected, LookAroundOption(null), SeeOutOption());

        private (string, Action) LookAroundOption(CurioItem selected) => ("Look around the shop", () =>
        {
            flow.HearRequest();
            ReturnToShop(selected);
        });

        private (string, Action) SeeOutOption() => ($"See {flow.CurrentCustomer.FirstName} out", () =>
        {
            flow.HearRequest();
            SeeCustomerOut();
        });

        private void Say(IEnumerable<string> lines, int selected, params (string Label, Action Do)[] options) =>
            Say(lines, selected, NoOption, options);

        /// <param name="priceOption">The option that sets the price to ask for, or -1 for none.</param>
        private void Say(IEnumerable<string> lines, int selected, int priceOption, params (string Label, Action Do)[] options)
        {
            StopSelecting();
            answers.Clear();
            answers.AddRange(options.Select(option => option.Do));
            conversation.Open(flow.CurrentCustomer.DisplayName, lines, options.Select(option => option.Label), selected,
                priceOption);
        }

        private void Answer(int option) => answers[option]();

        private void LookAt(CurioItem curio)
        {
            StopSelecting();
            bool canOffer = shop.IsCustomerAtCounter && flow.HeardRequest.Length > 0;
            curioPanel.Open(curio, flow.Storage, flow.Identification, flow.Cycle.Phase == GamePhase.Preparation,
                canOffer ? flow.CurrentCustomer.FirstName : null);
        }

        private void PutCurioBack()
        {
            // It looks different once it is identified, and may stand somewhere else.
            ReturnToShop(selection.Current.Curio);

            if (shop.IsCustomerAtCounter && flow.HeardRequest.Length == 0)
                Greet();
        }

        /// <summary>Lets the player select again, with every curio in its place.</summary>
        /// <param name="selected">The curio that is selected at first. Null for the counter.</param>
        private void ReturnToShop(CurioItem selected)
        {
            conversation.Close();
            shop.ShowMood(CustomerMood.Neutral);
            LayOutCurios(selected);
        }

        private void LayOutCurios(CurioItem selected)
        {
            shop.ShowCurios(flow.Storage.Shelves, flow.Storage.Unshelved);
            selection.enabled = true;
            selection.Use(shop.Spots, selected == null ? shop.Counter : shop.Spots.First(spot => spot.Curio == selected));
        }

        /// <summary>The customer leaves in the mood they are in.</summary>
        private void SeeCustomerOut()
        {
            conversation.Close();
            LayOutCurios(null);
            flow.Advance();
        }

        private void Offer(CurioItem curio)
        {
            shop.ShowCurios(flow.Storage.Shelves, flow.Storage.Unshelved, curio);
            CustomerRequest request = flow.CurrentRequest;
            if (!request.IsFulfilledBy(curio.Data))
            {
                shop.ShowMood(CustomerMood.Displeased);
                Say(new[] { request.WrongCurioLine }, 0, LookAroundOption(curio), SeeOutOption());
                return;
            }

            flow.Haggling.Begin(curio);
            shop.ShowMood(CustomerMood.Pleased);
            Haggle($"{request.RightCurioLine} {flow.CurrentCustomer.OfferLine(flow.Haggling.Offer)}", TakeOffer);
        }

        /// <summary>Lets the player take the offer, ask for more or keep the curio.</summary>
        private void Haggle(string line, int selected)
        {
            Haggling haggling = flow.Haggling;
            (string, Action) take = ($"Take {haggling.Offer} coins", () => Sell(haggling.Offer));
            (string, Action) putBack = ("Put it back", () => ReturnToShop(haggling.Curio));
            if (haggling.CanAsk)
            {
                price = haggling.HighestAsk;
                Say(new[] { line }, selected, AskForMore, (AskOption(), Ask), take, putBack);
                ShowPrice();
            }
            else
            {
                Say(new[] { line }, 0, take, putBack);
            }

            conversation.ShowPatience(haggling.Patience, haggling.MostPatience);
        }

        private string AskOption() => $"Ask for {price} coins";

        private void AdjustPrice(int step)
        {
            price = Mathf.Clamp(price + step, flow.Haggling.Offer + 1, flow.Haggling.HighestAsk);
            ShowPrice();
        }

        private void ShowPrice() =>
            conversation.ShowPrice(AskOption(), flow.Haggling.Offer, price, flow.Haggling.HighestAsk);

        private void Ask()
        {
            Haggling haggling = flow.Haggling;
            HagglingAnswer answer = haggling.Ask(price);
            if (answer == HagglingAnswer.Agreed)
            {
                Sell(price);
                return;
            }

            shop.ShowMood(CustomerMood.Displeased);
            if (answer != HagglingAnswer.OutOfPatience)
            {
                CustomerData customer = flow.CurrentCustomer;
                string line = answer == HagglingAnswer.RefusedFirstPrice
                    ? customer.FirstPriceLine(price, haggling.Offer)
                    : customer.TooMuchLine(price, haggling.Offer);
                Haggle(line, AskForMore);
                return;
            }

            Say(new[] { flow.CurrentCustomer.OutOfPatienceLine(price, haggling.Offer) }, 0, ("Goodbye", SeeCustomerOut));
            conversation.ShowPatience(haggling.Patience, haggling.MostPatience);
        }

        private void Sell(int coins)
        {
            flow.Sell(flow.Haggling.Curio, coins);
            shop.ShowCurios(flow.Storage.Shelves, flow.Storage.Unshelved);
            shop.ShowMood(CustomerMood.Pleased);
            Say(new[] { flow.CurrentCustomer.SoldLine(coins) }, 0, ("Goodbye", SeeCustomerOut));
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
                    return shop.IsCustomerAtCounter ? $"Talk to {customer}" : $"{customer} is coming";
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
