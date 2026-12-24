using System;
using UnityEngine;

namespace EldritchShop.Game
{
    /// <summary>Sums up the day once the shop has closed, until the player goes on.</summary>
    public sealed class DaySummary : MonoBehaviour
    {
        [Tooltip("Disabled in the scene, until the shop has closed.")]
        [SerializeField] private PlaceholderMenu menu;

        public event Action Closed;

        public bool IsOpen => menu.enabled;

        public string Text { get; private set; } = string.Empty;

        private void OnEnable() => menu.Chosen += Close;

        private void OnDisable() => menu.Chosen -= Close;

        public void Open(int dayNumber, int customers, DaySales sales)
        {
            Text = $"Customers: {customers}\nCurios sold: {sales.CuriosSold}\nCoins earned: {sales.CoinsEarned}";
            menu.Show($"The end of day {dayNumber}", new[] { "Go to the bedroom" }, 0, Text);
        }

        private void Close(int option)
        {
            menu.enabled = false;
            Closed?.Invoke();
        }
    }
}
