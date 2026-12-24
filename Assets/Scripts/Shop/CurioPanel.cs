using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>
    /// A closer look at one curio: its text, and what can be done with it before the shop opens,
    /// which is to identify it, or to set its price and put it up for sale. During a visit, it can be offered.
    /// </summary>
    public sealed class CurioPanel : MonoBehaviour
    {
        [Tooltip("Disabled in the scene, until a curio is looked at.")]
        [SerializeField] private PlaceholderMenu menu;

        private readonly List<(string Label, Action Do)> options = new List<(string Label, Action Do)>();
        private CurioItem curio;
        private Inventory storage;
        private Identification identification;
        private bool isPreparing;
        private string customerName;

        public event Action Closed;

        /// <summary>Raised in place of <see cref="Closed"/> when the player offers the curio to the customer.</summary>
        public event Action<CurioItem> Offered;

        public bool IsOpen => menu.enabled;

        /// <summary>What the panel tells about the curio.</summary>
        public string Text { get; private set; } = string.Empty;

        private bool OffersPrice => isPreparing && curio.IsIdentified;

        private void OnEnable()
        {
            menu.Chosen += Choose;
            menu.Adjusted += AdjustPrice;
            menu.Cancelled += Close;
        }

        private void OnDisable()
        {
            menu.Chosen -= Choose;
            menu.Adjusted -= AdjustPrice;
            menu.Cancelled -= Close;
        }

        /// <param name="isPreparationPhase">Curios can only be identified, priced and moved before the shop opens.</param>
        /// <param name="newCustomerName">The customer whom a curio for sale can be offered to. Null for nobody.</param>
        public void Open(CurioItem newCurio, Inventory newStorage, Identification newIdentification,
            bool isPreparationPhase, string newCustomerName = null)
        {
            curio = newCurio;
            storage = newStorage;
            identification = newIdentification;
            isPreparing = isPreparationPhase;
            customerName = newCustomerName;
            // The price comes first, but what to do with the curio is selected.
            Show(OffersPrice ? 1 : 0);
        }

        private void Show(int selected)
        {
            Text = Describe();
            ListOptions();
            menu.Show(curio.DisplayName, options.Select(option => option.Label), selected, Text, OffersPrice ? 0 : -1);
        }

        private void ListOptions()
        {
            options.Clear();
            if (OffersPrice)
            {
                // Choosing the price does nothing. It is adjusted instead.
                options.Add(($"Price: {curio.Price} coins", () => { }));
                if (storage.CanPutOnShelf(curio))
                    options.Add(("Put it up for sale", PutUpForSale));
            }
            else if (isPreparing && identification.CanIdentify(curio))
            {
                options.Add((IdentifyOption(), Identify));
            }
            else if (customerName != null && storage.IsShelved(curio))
            {
                options.Add(($"Offer it to {customerName}", Offer));
            }

            options.Add((storage.IsShelved(curio) ? "Leave it on the shelf" : "Leave it on the counter", Close));
            if (OffersPrice && storage.IsShelved(curio))
                options.Add(("Take it off the shelf", TakeOffShelf));
        }

        private string Describe()
        {
            if (curio.IsIdentified)
                return $"{curio.Data.Description}\n\n{curio.Data.OriginHint}\n\n{PriceText()}";
            if (!isPreparing)
                return "You cannot tell what it is.\n\nIt can be identified in the morning, before the shop opens.";
            if (!identification.CanIdentify(curio))
                return $"You cannot tell what it is.\n\nIdentifying it costs {identification.Fee} coins, more than you have.";
            return identification.IsFree
                ? "You cannot tell what it is.\n\nYou have nothing left to sell, so this one is free."
                : "You cannot tell what it is.";
        }

        private string PriceText()
        {
            string worth = $"It is worth about {curio.Data.BasePrice} coins.";
            if (storage.IsShelved(curio))
                return $"{worth} It is for sale for {curio.Price}.";
            return isPreparing && !storage.HasEmptyShelf
                ? $"{worth} Every shelf is taken, so it cannot be put up for sale."
                : worth;
        }

        private string IdentifyOption() => identification.IsFree
            ? "Identify it for free"
            : $"Identify it for {identification.Fee} coins";

        private void Choose(int option) => options[option].Do();

        private void Identify()
        {
            identification.Identify(curio);
            Show(1);
        }

        private void AdjustPrice(int step)
        {
            if (step > 0)
                curio.RaisePrice();
            else
                curio.LowerPrice();
            Show(menu.Selected);
        }

        private void PutUpForSale()
        {
            storage.PutOnShelf(curio);
            Close();
        }

        private void TakeOffShelf()
        {
            storage.TakeOffShelf(curio);
            Close();
        }

        private void Offer()
        {
            menu.enabled = false;
            Offered?.Invoke(curio);
        }

        private void Close()
        {
            menu.enabled = false;
            Closed?.Invoke();
        }
    }
}
