using System;
using NUnit.Framework;
using ECS.Core;

namespace ECS.Tests
{
    public sealed class SimulationClockTests
    {
        [Test]
        public void OneRealDayAdvancesOneGameYear()
        {
            var clock = new SimulationClock(3600d);
            clock.Advance(86400d);
            Assert.AreEqual(365d * 86400d, clock.ElapsedGameSeconds, 0.01d);
            Assert.AreEqual(2, clock.GetDate().Year);
            Assert.AreEqual(1, clock.GetDate().Month);
            Assert.AreEqual(1, clock.GetDate().Day);
        }

        [Test]
        public void ResultIsIndependentOfFrameChunking()
        {
            var manySmallFrames = new SimulationClock(3600d);
            var fewerLargeFrames = new SimulationClock(3600d);

            for (int i = 0; i < 10000; i++)
                manySmallFrames.Advance(0.01d);

            for (int i = 0; i < 100; i++)
                fewerLargeFrames.Advance(1d);

            Assert.AreEqual(manySmallFrames.ElapsedGameSeconds, fewerLargeFrames.ElapsedGameSeconds, 0.0001d);
        }

        [Test]
        public void PauseStopsClock()
        {
            var clock = new SimulationClock(3600d);
            clock.SetSpeedMultiplier(0f);
            clock.Advance(1000d);
            Assert.AreEqual(0d, clock.ElapsedGameSeconds);
        }

        [Test]
        public void SpeedMultiplierScalesElapsedTime()
        {
            var clock = new SimulationClock(3600d, 5f);
            clock.Advance(10d);
            Assert.AreEqual(365d * 50d, clock.ElapsedGameSeconds, 0.0001d);
        }

        [Test]
        public void TickPublishesExactBoundary()
        {
            var clock = new SimulationClock(3600d);
            double observed = -1d;
            clock.Tick += (tick, elapsed) =>
            {
                if (tick == 1) observed = elapsed;
            };
            clock.Advance(20d);
            Assert.AreEqual(3600d, observed, 0.0001d);
        }

        [Test]
        public void RestoredClockResumesAtSavedTimeAndTickBoundary()
        {
            var clock = new SimulationClock(3600d);
            clock.RestoreState(5400d, 2f);
            Assert.AreEqual(5400d, clock.ElapsedGameSeconds, 0.0001d);
            Assert.AreEqual(1L, clock.TotalTicks);
            Assert.AreEqual(2f, clock.SpeedMultiplier);

            double observed = -1d;
            clock.Tick += (tick, elapsed) => observed = elapsed;
            clock.Advance(5d);
            Assert.AreEqual(7200d, observed, 0.0001d);
        }

        [Test]
        public void RejectsInvalidTimeInputs()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationClock(0d));
            var clock = new SimulationClock(1d);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetSpeedMultiplier(-1f));
        }
    }
}