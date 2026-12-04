using NUnit.Framework;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class HumanActionExecutorTests
    {
        private static HumanAgent CreateHuman(HumanActivity activity)
        {
            return new HumanAgent
            {
                health = 100f,
                currentActivity = activity,
                needs = new HumanNeeds { hunger = 60f, thirst = 60f, fatigue = 60f, social = 60f },
                personality = new HumanPersonality { industriousness = 0.5f }
            };
        }

        [Test]
        public void SeekingFoodConsumesFiniteStockAndReducesHunger()
        {
            var human = CreateHuman(HumanActivity.SeekFood);
            var stock = new HumanResourcePool { food = 10f };
            new HumanActionExecutor().Execute(human, stock, 1f);
            Assert.AreEqual(0f, stock.food, 0.0001f);
            Assert.Less(human.needs.hunger, 60f);
        }

        [Test]
        public void SeekingWaterCannotConsumeMoreThanAvailable()
        {
            var human = CreateHuman(HumanActivity.SeekWater);
            var stock = new HumanResourcePool { water = 2f };
            new HumanActionExecutor().Execute(human, stock, 1f);
            Assert.AreEqual(0f, stock.water, 0.0001f);
            Assert.Less(human.needs.thirst, 60f);
        }

        [Test]
        public void RestReducesFatigueAndGatherAddsWood()
        {
            var executor = new HumanActionExecutor();
            var human = CreateHuman(HumanActivity.Rest);
            var stock = new HumanResourcePool();
            executor.Execute(human, stock, 1f);
            Assert.Less(human.needs.fatigue, 60f);

            human.currentActivity = HumanActivity.Gather;
            executor.Execute(human, stock, 1f);
            Assert.Greater(stock.wood, 0f);
        }

        [Test]
        public void EmptyStockNeverBecomesNegative()
        {
            var human = CreateHuman(HumanActivity.SeekFood);
            var stock = new HumanResourcePool { food = 0f };
            new HumanActionExecutor().Execute(human, stock, 1f);
            Assert.GreaterOrEqual(stock.food, 0f);
        }

        [Test]
        public void ResourceRegenerationIsAppliedOnceByExplicitWorldStep()
        {
            var stock = new HumanResourcePool { food = 10f, water = 10f };
            new HumanActionExecutor().RegenerateResources(stock, 1f);
            Assert.AreEqual(10.03f, stock.food, 0.0001f);
            Assert.AreEqual(10.05f, stock.water, 0.0001f);
        }
    }
}