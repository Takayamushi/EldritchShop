using System;
using System.Collections.Generic;
using EldritchShop.Game;
using NUnit.Framework;

namespace EldritchShop.Tests
{
    public sealed class DayNightCycleTests
    {
        [Test]
        public void ANewGameStartsOnTheFirstNight()
        {
            var cycle = new DayNightCycle();

            Assert.That(cycle.Phase, Is.EqualTo(GamePhase.Exploration));
            Assert.That(cycle.IsNight, Is.True);
            Assert.That(cycle.DayNumber, Is.EqualTo(1));
        }

        [Test]
        public void OneNightAndDayLeadIntoTheNextNight()
        {
            var cycle = new DayNightCycle();
            var phases = new List<GamePhase>();
            cycle.PhaseChanged += phases.Add;

            PlayUntilOpen(cycle);
            cycle.ReceiveCustomer();
            cycle.SeeCustomerOut();
            cycle.ReceiveCustomer();
            cycle.SeeCustomerOut();
            cycle.CloseShop();
            Assert.That(cycle.DayNumber, Is.EqualTo(1));
            Assert.That(cycle.CustomersToday, Is.EqualTo(2));
            cycle.GoToSleep();

            Assert.That(phases, Is.EqualTo(new[]
            {
                GamePhase.RewardOverview, GamePhase.Preparation, GamePhase.OpenShop,
                GamePhase.CustomerInteraction, GamePhase.OpenShop,
                GamePhase.CustomerInteraction, GamePhase.OpenShop,
                GamePhase.Closed, GamePhase.Exploration
            }));
            Assert.That(cycle.DayNumber, Is.EqualTo(2));
        }

        [Test]
        public void TimeRunsOnlyWhileTheShopIsOpen()
        {
            var cycle = new DayNightCycle();
            Assert.That(cycle.IsTimeRunning, Is.False);

            PlayUntilOpen(cycle);
            Assert.That(cycle.IsTimeRunning, Is.True);

            cycle.ReceiveCustomer();
            Assert.That(cycle.IsTimeRunning, Is.False);

            cycle.SeeCustomerOut();
            Assert.That(cycle.IsTimeRunning, Is.True);
        }

        [Test]
        public void CustomersAreCountedAnewEachDay()
        {
            var cycle = new DayNightCycle();
            PlayUntilOpen(cycle);
            cycle.ReceiveCustomer();
            cycle.SeeCustomerOut();
            cycle.CloseShop();
            cycle.GoToSleep();
            PlayUntilOpen(cycle);

            Assert.That(cycle.CustomersToday, Is.Zero);
        }

        [Test]
        public void AStepOutOfOrderIsRefused()
        {
            var cycle = new DayNightCycle();

            Assert.That(() => cycle.OpenShop(), Throws.InstanceOf<InvalidOperationException>());
            Assert.That(() => cycle.GoToSleep(), Throws.InstanceOf<InvalidOperationException>());

            PlayUntilOpen(cycle);
            cycle.ReceiveCustomer();
            Assert.That(() => cycle.CloseShop(), Throws.InstanceOf<InvalidOperationException>());
            Assert.That(cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
        }

        private static void PlayUntilOpen(DayNightCycle cycle)
        {
            cycle.EndExploration();
            cycle.WakeUp();
            cycle.OpenShop();
        }
    }
}
