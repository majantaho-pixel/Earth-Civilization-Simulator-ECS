using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    public enum MarketGood { Food, Water, Wood }

    [Serializable]
    public sealed class MarketStock
    {
        public MarketGood good;
        [Min(0f)] public float quantity;
        [Min(0.01f)] public float referencePrice;
        [Min(0f)] public float targetStock;
    }

    [Serializable]
    public sealed class MarketTransaction
    {
        public string id;
        public MarketGood good;
        public bool playerBought;
        public float quantity;
        public float unitPrice;
        public float total;
        public double gameSeconds;
    }

    /// <summary>
    /// Local settlement market prototype. All prices use abstract currency units.
    /// Trades are atomic: either stock, treasury and camp inventory all change, or none do.
    /// </summary>
    [Serializable]
    public sealed class MarketEconomy
    {
        public float treasury = 500f;
        public List<MarketStock> stocks = new List<MarketStock>();
        public List<MarketTransaction> transactions = new List<MarketTransaction>();
        public int transactionLimit = 100;

        public MarketEconomy()
        {
            EnsureInitialized();
        }

        public IReadOnlyList<MarketTransaction> Transactions { get { EnsureInitialized(); return transactions; } }

        public void EnsureInitialized()
        {
            if (stocks == null) stocks = new List<MarketStock>();
            if (transactions == null) transactions = new List<MarketTransaction>();
            AddDefault(MarketGood.Food, 1000f, 1f, 250f);
            AddDefault(MarketGood.Water, 1000f, 0.5f, 250f);
            AddDefault(MarketGood.Wood, 500f, 2f, 150f);
            treasury = Mathf.Max(0f, treasury);
        }

        public float GetUnitPrice(MarketGood good)
        {
            MarketStock stock = FindStock(good);
            if (stock == null) return 0f;
            float ratio = stock.targetStock <= 0f ? 1f : stock.quantity / stock.targetStock;
            // Scarcity raises prices; surplus discounts them. Clamp prevents runaway prices.
            float multiplier = Mathf.Clamp(1.5f - ratio * 0.5f, 0.5f, 3f);
            return Mathf.Max(0.01f, stock.referencePrice * multiplier);
        }

        public bool TryBuy(MarketGood good, float quantity, HumanResourcePool camp, double gameSeconds, out string reason)
        {
            reason = string.Empty;
            if (!ValidTrade(quantity) || camp == null) { reason = "Invalid quantity or missing camp inventory."; return false; }
            MarketStock stock = FindStock(good);
            if (stock == null || stock.quantity < quantity) { reason = "The market does not have enough stock."; return false; }
            float unitPrice = GetUnitPrice(good);
            float total = unitPrice * quantity;
            if (treasury < total) { reason = "The settlement treasury cannot afford this trade."; return false; }
            if (!CanAddToCamp(good, quantity, camp)) { reason = "Camp storage capacity would be exceeded."; return false; }

            stock.quantity -= quantity;
            treasury -= total;
            AddToCamp(good, quantity, camp);
            Record(good, true, quantity, unitPrice, total, gameSeconds);
            return true;
        }

        public bool TrySell(MarketGood good, float quantity, HumanResourcePool camp, double gameSeconds, out string reason)
        {
            reason = string.Empty;
            if (!ValidTrade(quantity) || camp == null) { reason = "Invalid quantity or missing camp inventory."; return false; }
            MarketStock stock = FindStock(good);
            if (stock == null) { reason = "This good is not traded at the market."; return false; }
            if (GetCampQuantity(good, camp) < quantity) { reason = "The camp does not have enough stock to sell."; return false; }

            float unitPrice = GetUnitPrice(good) * 0.9f;
            float total = unitPrice * quantity;
            RemoveFromCamp(good, quantity, camp);
            stock.quantity += quantity;
            treasury += total;
            Record(good, false, quantity, unitPrice, total, gameSeconds);
            return true;
        }

        private void AddDefault(MarketGood good, float quantity, float price, float target)
        {
            if (FindStock(good) != null) return;
            stocks.Add(new MarketStock { good = good, quantity = quantity, referencePrice = price, targetStock = target });
        }

        private MarketStock FindStock(MarketGood good)
        {
            if (stocks == null) return null;
            for (int i = 0; i < stocks.Count; i++)
                if (stocks[i] != null && stocks[i].good == good) return stocks[i];
            return null;
        }

        private static bool ValidTrade(float quantity) =>
            !float.IsNaN(quantity) && !float.IsInfinity(quantity) && quantity > 0f;

        private static float GetCampQuantity(MarketGood good, HumanResourcePool camp)
        {
            switch (good)
            {
                case MarketGood.Food: return camp.food;
                case MarketGood.Water: return camp.water;
                case MarketGood.Wood: return camp.wood;
                default: return 0f;
            }
        }

        private static bool CanAddToCamp(MarketGood good, float amount, HumanResourcePool camp)
        {
            switch (good)
            {
                case MarketGood.Food: return camp.food + amount <= camp.foodCapacity;
                case MarketGood.Water: return camp.water + amount <= camp.waterCapacity;
                case MarketGood.Wood: return true;
                default: return false;
            }
        }

        private static void AddToCamp(MarketGood good, float amount, HumanResourcePool camp)
        {
            switch (good)
            {
                case MarketGood.Food: camp.food += amount; break;
                case MarketGood.Water: camp.water += amount; break;
                case MarketGood.Wood: camp.wood += amount; break;
            }
        }

        private static void RemoveFromCamp(MarketGood good, float amount, HumanResourcePool camp)
        {
            switch (good)
            {
                case MarketGood.Food: camp.food -= amount; break;
                case MarketGood.Water: camp.water -= amount; break;
                case MarketGood.Wood: camp.wood -= amount; break;
            }
        }

        private void Record(MarketGood good, bool bought, float quantity, float unitPrice, float total, double gameSeconds)
        {
            transactions.Add(new MarketTransaction
            {
                id = Guid.NewGuid().ToString("N"), good = good, playerBought = bought,
                quantity = quantity, unitPrice = unitPrice, total = total, gameSeconds = gameSeconds
            });
            int limit = Mathf.Max(1, transactionLimit);
            while (transactions.Count > limit) transactions.RemoveAt(0);
        }
    }
}
