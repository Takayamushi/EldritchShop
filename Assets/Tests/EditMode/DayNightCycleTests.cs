using System;
using System.Collections.Generic;
using EldritchShop.Game;
using NUnit.Framework;

namespace EldritchShop.Tests
{
    [Category("Shop")]
    public sealed class DayNightCycleTests
    {
        [Test]
        public void ANewGameStartsOnTheFirstMorning()
        {
            var cycle = new DayNightCycle();

            Assert.That(cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(cycle.IsNight, Is.False);
            Assert.That(cycle.DayNumber, Is.EqualTo(1));
        }

        [Test]
        public void OneDayAndNightLeadIntoTheNextDay()
        {
            var cycle = new DayNightCycle();
            var phases = new List<GamePhase>();
            cycle.PhaseChanged += phases.Add;

            cycle.OpenShop();
            cycle.ReceiveCustomer();
            cycle.SeeCustomerOut();
            cycle.ReceiveCustomer();
            cycle.SeeCustomerOut();
            cycle.CloseShop();
            Assert.That(cycle.CustomersToday, Is.EqualTo(2));
            cycle.GoToSleep();
            Assert.That(cycle.IsNight, Is.True);
            Assert.That(cycle.DayNumber, Is.EqualTo(1));
            cycle.EndExploration();
            Assert.That(cycle.DayNumber, Is.EqualTo(1));
            cycle.WakeUp();

            Assert.That(phases, Is.EqualTo(new[]
            {
                GamePhase.OpenShop,
                GamePhase.CustomerInteraction, GamePhase.OpenShop,
                GamePhase.CustomerInteraction, GamePhase.OpenShop,
                GamePhase.Closed, GamePhase.Exploration,
                GamePhase.RewardOverview, GamePhase.Preparation
            }));
            Assert.That(cycle.DayNumber, Is.EqualTo(2));
        }

        [Test]
        public void AMorningCanLeadStraightToTheNext()
        {
            var cycle = new DayNightCycle();

            cycle.SkipToNextMorning();
            Assert.That(cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(cycle.DayNumber, Is.EqualTo(2));

            cycle.OpenShop();
            Assert.That(cycle.SkipToNextMorning, Throws.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void TimeRunsOnlyWhileTheShopIsOpen()
        {
            var cycle = new DayNightCycle();
            Assert.That(cycle.IsTimeRunning, Is.False);

            cycle.OpenShop();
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
            cycle.OpenShop();
            cycle.ReceiveCustomer();
            cycle.SeeCustomerOut();
            cycle.CloseShop();
            cycle.GoToSleep();
            cycle.EndExploration();
            cycle.WakeUp();

            Assert.That(cycle.CustomersToday, Is.Zero);
        }

        [Test]
        public void AStepOutOfOrderIsRefused()
        {
            var cycle = new DayNightCycle();

            Assert.That(() => cycle.EndExploration(), Throws.InstanceOf<InvalidOperationException>());
            Assert.That(() => cycle.WakeUp(), Throws.InstanceOf<InvalidOperationException>());
            Assert.That(() => cycle.GoToSleep(), Throws.InstanceOf<InvalidOperationException>());
            Assert.That(cycle.DayNumber, Is.EqualTo(1));

            cycle.OpenShop();
            cycle.ReceiveCustomer();
            Assert.That(() => cycle.CloseShop(), Throws.InstanceOf<InvalidOperationException>());
            Assert.That(cycle.Phase, Is.EqualTo(GamePhase.CustomerInteraction));
        }
    }
}
