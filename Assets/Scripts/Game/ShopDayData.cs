using System;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Game
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Shop Day", fileName = "ShopDay")]
    public sealed class ShopDayData : GameData
    {
        [Header("Time")]
        [Tooltip("Such as 9.5 for half past nine.")]
        [SerializeField, Range(0f, 24f)] private float openingHour = 9f;
        [SerializeField, Range(0f, 24f)] private float closingHour = 17f;
        [Tooltip("How long an hour in the shop takes while nobody is being served.")]
        [SerializeField, Min(0.01f)] private float secondsPerHour = 2f;

        [Header("Customers")]
        [Tooltip("The hours at which customers come, one for each customer of a day.")]
        [SerializeField] private float[] arrivalHours = { 11f, 14f };
        [Tooltip("Everyone who may visit the shop. The easiest to haggle with come first.")]
        [SerializeField] private CustomerData[] customerPool = Array.Empty<CustomerData>();
        [Tooltip("How long a customer takes from the street to the counter, and back.")]
        [SerializeField, Min(0.01f)] private float customerWalkSeconds = 1.2f;

        [Header("Closing")]
        [Tooltip("Leaves time to see the shutter come down.")]
        [SerializeField, Min(0f)] private float secondsBeforeSummary = 1.2f;

        public float SecondsPerHour => secondsPerHour;
        public float CustomerWalkSeconds => customerWalkSeconds;
        public float SecondsBeforeSummary => secondsBeforeSummary;

        public override string Summary
        {
            get
            {
                if (FindProblem() != string.Empty)
                    return string.Empty;

                CustomerData[] customers = CustomersOfDay();
                var waits = new List<string>();
                float from = openingHour;
                for (int i = 0; i < customers.Length; i++)
                {
                    waits.Add($"{(arrivalHours[i] - from) * secondsPerHour:0.#} until {customers[i].FirstName}");
                    from = arrivalHours[i];
                }

                waits.Add($"{(closingHour - from) * secondsPerHour:0.#} until closing");
                float total = (closingHour - openingHour) * secondsPerHour;
                return $"A day takes {total:0.#} seconds of waiting: {string.Join(", ", waits)}.";
            }
        }

        /// <summary>The customers who come on a day, from the first to the last.</summary>
        public CustomerData[] CustomersOfDay() =>
            customerPool.OrderBy(customer => customer.HagglingStyle).Take(arrivalHours.Length).ToArray();

        public ShopHours CreateHours() =>
            new ShopHours(arrivalHours.Take(customerPool.Length).ToArray(), openingHour, closingHour);

        public override string FindProblem()
        {
            foreach (CustomerData customer in customerPool)
            {
                if (customer == null)
                    return "One of the customers in the pool is empty.";
                if (customer.FindProblem() != string.Empty)
                    return $"{customer.name}: {customer.FindProblem()}";
            }

            try
            {
                CreateHours();
                return string.Empty;
            }
            catch (ArgumentException problem)
            {
                return problem.Message;
            }
        }
    }
}
