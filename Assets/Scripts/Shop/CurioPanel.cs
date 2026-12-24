using System;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>A closer look at one curio: its text, or the offer to identify it.</summary>
    public sealed class CurioPanel : MonoBehaviour
    {
        private const string PutBack = "Put it back";

        [Tooltip("Disabled in the scene, until a curio is looked at.")]
        [SerializeField] private PlaceholderMenu menu;

        private CurioItem curio;
        private Identification identification;
        private bool isPreparing;

        public event Action Closed;

        public bool IsOpen => menu.enabled;

        /// <summary>What the panel tells about the curio.</summary>
        public string Text { get; private set; } = string.Empty;

        private bool OffersIdentification => isPreparing && identification.CanIdentify(curio);

        private void OnEnable()
        {
            menu.Chosen += Choose;
            menu.Cancelled += Close;
        }

        private void OnDisable()
        {
            menu.Chosen -= Choose;
            menu.Cancelled -= Close;
        }

        /// <param name="isPreparationPhase">Curios can only be identified before the shop opens.</param>
        public void Open(CurioItem newCurio, Identification newIdentification, bool isPreparationPhase)
        {
            curio = newCurio;
            identification = newIdentification;
            isPreparing = isPreparationPhase;
            Show();
        }

        private void Show()
        {
            Text = Describe();
            string[] options = OffersIdentification ? new[] { IdentifyOption(), PutBack } : new[] { PutBack };
            menu.Show(curio.DisplayName, options, newText: Text);
        }

        private string Describe()
        {
            if (curio.IsIdentified)
                return $"{curio.Data.Description}\n\n{curio.Data.OriginHint}";
            if (!isPreparing)
                return "You cannot tell what it is.\n\nIt can be identified in the morning, before the shop opens.";
            if (!identification.CanIdentify(curio))
                return $"You cannot tell what it is.\n\nIdentifying it costs {identification.Fee} coins, more than you have.";
            return identification.IsFree
                ? "You cannot tell what it is.\n\nYou have nothing left to sell, so this one is free."
                : "You cannot tell what it is.";
        }

        private string IdentifyOption() => identification.IsFree
            ? "Identify it for free"
            : $"Identify it for {identification.Fee} coins";

        private void Choose(int option)
        {
            if (OffersIdentification && option == 0)
            {
                identification.Identify(curio);
                Show();
            }
            else
            {
                Close();
            }
        }

        private void Close()
        {
            menu.enabled = false;
            Closed?.Invoke();
        }
    }
}
