using System;

namespace EldritchShop.Game
{
    public enum GamePhase
    {
        Exploration,
        RewardOverview,
        Preparation,
        OpenShop,
        CustomerInteraction,
        Closed
    }

    /// <summary>
    /// The order of the phases of a day and the night after it. A new game starts in the morning.
    /// Each step is only allowed from the phase that it follows.
    /// </summary>
    public sealed class DayNightCycle
    {
        /// <summary>Raised after the phase has changed, with the new phase.</summary>
        public event Action<GamePhase> PhaseChanged;

        public GamePhase Phase { get; private set; } = GamePhase.Preparation;

        /// <summary>Counts from 1. Day 1 comes first, then night 1, then day 2.</summary>
        public int DayNumber { get; private set; } = 1;

        /// <summary>Customers who came in today, including one who is still in the shop.</summary>
        public int CustomersToday { get; private set; }

        public bool IsNight => Phase == GamePhase.Exploration || Phase == GamePhase.RewardOverview;

        /// <summary>The time of day passes only while the shop is open and nobody is being served.</summary>
        public bool IsTimeRunning => Phase == GamePhase.OpenShop;

        /// <summary>Ends the exploration, whether the player left the dungeon or died.</summary>
        public void EndExploration() => Move(GamePhase.Exploration, GamePhase.RewardOverview);

        public void WakeUp()
        {
            Require(GamePhase.RewardOverview);
            StartDay();
        }

        /// <summary>Leaves out the rest of the day and the night after it, for tests of the day alone.</summary>
        public void SkipToNextMorning()
        {
            Require(GamePhase.Preparation);
            StartDay();
        }

        /// <summary>
        /// Takes up a saved game at the start of a day, or of the night after it.
        /// Only for a new cycle. It raises no event.
        /// </summary>
        public void Resume(int dayNumber, bool isNight)
        {
            if (Phase != GamePhase.Preparation || DayNumber != 1)
                throw new InvalidOperationException("Only a new game can take up a saved one.");
            if (dayNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(dayNumber));
            DayNumber = dayNumber;
            Phase = isNight ? GamePhase.Exploration : GamePhase.Preparation;
        }

        public void OpenShop() => Move(GamePhase.Preparation, GamePhase.OpenShop);

        public void ReceiveCustomer()
        {
            Require(GamePhase.OpenShop);
            CustomersToday++;
            Enter(GamePhase.CustomerInteraction);
        }

        public void SeeCustomerOut() => Move(GamePhase.CustomerInteraction, GamePhase.OpenShop);

        public void CloseShop() => Move(GamePhase.OpenShop, GamePhase.Closed);

        public void GoToSleep() => Move(GamePhase.Closed, GamePhase.Exploration);

        private void StartDay()
        {
            DayNumber++;
            CustomersToday = 0;
            Enter(GamePhase.Preparation);
        }

        private void Move(GamePhase from, GamePhase to)
        {
            Require(from);
            Enter(to);
        }

        private void Require(GamePhase expected)
        {
            if (Phase != expected)
                throw new InvalidOperationException($"This step follows {expected}, but the phase is {Phase}.");
        }

        private void Enter(GamePhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
