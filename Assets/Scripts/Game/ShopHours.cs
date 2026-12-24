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
        private readonly IReadOnlyList<float> arrivals;

        /// <param name="arrivals">The hours at which customers come, from the first to the last.</param>
        /// <param name="opening">Such as 9.5 for half past nine.</param>
        public ShopHours(IReadOnlyList<float> arrivals, float opening = 9f, float closing = 17f)
        {
            if (closing <= opening)
                throw new ArgumentException("The shop has to close after it opens.");

            float previous = opening;
            foreach (float arrival in arrivals)
            {
                if (arrival < previous || arrival > closing)
                    throw new ArgumentException("Customers have to come in order, between opening and closing.");
                previous = arrival;
            }

            this.arrivals = arrivals;
            Opening = opening;
            Closing = closing;
            Now = opening;
        }

        public float Opening { get; }

        public float Closing { get; }

        public float Now { get; private set; }

        /// <summary>How much of the day is over, from 0 to 1.</summary>
        public float PartPassed => (Now - Opening) / (Closing - Opening);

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
