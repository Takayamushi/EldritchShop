using System;
using System.Collections.Generic;

namespace EldritchShop.Game
{
    /// <summary>
    /// The time of day in the shop, from opening to closing. It halts at every arrival of a customer,
    /// so that none is missed however fast it passes.
    /// </summary>
    public sealed class ShopHours
    {
        public const float Opening = 9f;
        public const float Closing = 17f;

        private readonly IReadOnlyList<float> arrivals;

        /// <param name="arrivals">The hours at which customers come, from the first to the last.</param>
        public ShopHours(IReadOnlyList<float> arrivals)
        {
            float previous = Opening;
            foreach (float arrival in arrivals)
            {
                if (arrival < previous || arrival > Closing)
                    throw new ArgumentException("Customers come in order, between opening and closing.", nameof(arrivals));
                previous = arrival;
            }

            this.arrivals = arrivals;
        }

        /// <summary>Such as 9.5 for half past nine.</summary>
        public float Now { get; private set; } = Opening;

        public void StartDay() => Now = Opening;

        /// <param name="customersToday">Customers who have already come.</param>
        /// <returns>True once the next customer comes, or once the shop closes after the last one.</returns>
        public bool Pass(float hours, int customersToday)
        {
            float next = NextStop(customersToday);
            Now = Math.Min(Now + hours, next);
            return Now >= next;
        }

        /// <summary>Goes straight to the next arrival, or to closing time after the last one.</summary>
        public void Skip(int customersToday) => Now = NextStop(customersToday);

        private float NextStop(int customersToday) =>
            customersToday < arrivals.Count ? arrivals[customersToday] : Closing;
    }
}
