# Phase 15 — Settlement Market and Trade

## Scope
This phase adds a deterministic local market foundation for the first settlement. It is not yet a multi-region economy or a fully autonomous trading civilization.

## Implemented
- Tradable goods: food, water and wood.
- Settlement treasury with abstract currency units.
- Market inventories with reference prices and target stock.
- Scarcity/surplus price adjustment, clamped to prevent runaway values.
- Buy and sell transactions between market inventory and camp inventory.
- Atomic validation: failed trades do not partially change stock, treasury or camp inventory.
- Seller-side price discount to represent a market spread.
- Bounded transaction history with simulation-time timestamps.
- Market state and transaction history included in local save format v6.
- Public simulation APIs BuyFromMarket and SellToMarket for later UI/God Mode integration.

## Design constraints
- Currency is abstract and has no real-world denomination.
- Initial market stock and treasury are prototype defaults, not balanced gameplay.
- Market does not yet generate goods, levy taxes, pay wages, run merchants, connect settlements or simulate transport costs.
- No autonomous NPC trading is claimed.
- Food/water purchases respect camp storage capacity; wood currently has no separate storage limit.

## Acceptance tests authored
- Successful buy transfers stock and treasury consistently.
- Failed buy leaves all state unchanged.
- Successful sale transfers goods and credits treasury.
- Scarcity increases price; surplus decreases price.
- Invalid quantity and storage overflow are rejected.

## Integration
The market is created with the human simulation, exposed through HumanSimulationSystem.Market, and persisted in HumanSaveSystem format version 6. Existing formats 1–5 remain accepted; absent market data is initialized with safe defaults.

## Validation status
Source and EditMode tests are committed. Unity compilation and test execution have not been performed in this environment.
