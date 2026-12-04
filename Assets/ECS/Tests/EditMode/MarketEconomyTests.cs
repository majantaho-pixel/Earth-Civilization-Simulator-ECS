using NUnit.Framework;
using ECS.Humans;
namespace ECS.Tests
{
    public sealed class MarketEconomyTests
    {
        [Test] public void BuyTransfersGoodsAndCurrencyAtomically()
        {
            var market = new MarketEconomy();
            var camp = new HumanResourcePool { food = 10f, foodCapacity = 100f };
            float initialTreasury = market.treasury; string reason;
            Assert.IsTrue(market.TryBuy(MarketGood.Food, 20f, camp, 3600d, out reason));
            Assert.AreEqual(30f, camp.food, 0.001f);
            Assert.Less(market.treasury, initialTreasury);
            Assert.AreEqual(1, market.Transactions.Count);
            Assert.IsTrue(market.Transactions[0].playerBought);
        }
        [Test] public void FailedBuyDoesNotPartiallyMutateState()
        {
            var market = new MarketEconomy { treasury = 0f };
            var camp = new HumanResourcePool { food = 10f };
            float stockBefore = market.stocks[0].quantity; string reason;
            Assert.IsFalse(market.TryBuy(MarketGood.Food, 10f, camp, 0d, out reason));
            Assert.AreEqual(10f, camp.food);
            Assert.AreEqual(stockBefore, market.stocks[0].quantity);
            Assert.AreEqual(0f, market.treasury);
            Assert.AreEqual(0, market.Transactions.Count);
        }
        [Test] public void SellPaysSettlementAndReturnsGoodsToMarket()
        {
            var market = new MarketEconomy();
            var camp = new HumanResourcePool { wood = 25f };
            float stockBefore = market.stocks[2].quantity; string reason;
            Assert.IsTrue(market.TrySell(MarketGood.Wood, 5f, camp, 7200d, out reason));
            Assert.AreEqual(20f, camp.wood);
            Assert.AreEqual(stockBefore + 5f, market.stocks[2].quantity);
            Assert.Greater(market.treasury, 500f);
        }
        [Test] public void ScarcityRaisesPriceAndSurplusLowersIt()
        {
            var market = new MarketEconomy(); MarketStock food = market.stocks[0];
            food.quantity = food.targetStock;
            float balanced = market.GetUnitPrice(MarketGood.Food);
            food.quantity = 0f; float scarce = market.GetUnitPrice(MarketGood.Food);
            food.quantity = food.targetStock * 2f; float surplus = market.GetUnitPrice(MarketGood.Food);
            Assert.Greater(scarce, balanced); Assert.Less(surplus, balanced);
        }
        [Test] public void TradeRejectsInvalidQuantitiesAndStorageOverflow()
        {
            var market = new MarketEconomy();
            var camp = new HumanResourcePool { food = 95f, foodCapacity = 100f };
            string reason;
            Assert.IsFalse(market.TryBuy(MarketGood.Food, 10f, camp, 0d, out reason));
            Assert.IsFalse(market.TrySell(MarketGood.Wood, float.NaN, camp, 0d, out reason));
            Assert.AreEqual(0, market.Transactions.Count);
        }
    }
}