---
title: Cooking
date: 2026-12-13T18:00:00Z
summary: v0.9.8.4a: food buffs stack (75% of their time per extra dish, up to two hours) and !auto use. Before that, v0.9.8: recipes that make more than one at a time (Golden Leaf, Raw Chicken Leg) now do, with their recipes from the game's data; gates in place of dungeons
categories: Items, Skills
---
`!train cooking`
:   Increasing cooking level unlocks more food to cook.

`!cook [item name] [amount]`
`!prepare [item name] [amount]`
:   Changes training to cooking and cooks a specific item, which is added to your inventory. A full valid item name must be specified in order to be cooked, and only one item will be cooked unless an amount is specified. When the name is not found, the game only suggests things Cooking can make.

When you train cooking during a gate (dungeon) or raid, you will receive cooking EXP upon defeating the guardian.

You can use fish and gathering resources to cook into consumable items. There are cooked (for successful dishes) and burnt (unsuccessful) variants of the dishes.

A few recipes make more than one at a time: one Gold Nugget makes several Golden Leaves, and one Raw Chicken several Raw Chicken Legs. Asking for an amount counts what comes out, so `!cook golden leaf 10` uses only what those ten need. The recipes show how many one cook gives:

{{recipe:Golden Leaf}}

{{recipe:Raw Chicken Leg}}

Some of the consumable items gives status effects to your character.

## Burning

A dish with a burnt variant can fail. At the dish's own level you get it right about one time in five; every level above it helps: about 57% at 50 levels above, 80% at 100 levels above, and every time from about 185 levels above. The two feasts (Leviathans Royal Stew and Poseidons Guardian Feast) start at one time in two and never burn from about 75 levels above. Dishes without a burnt variant never fail.

Cooking levels earn skill points too: in the **Artisan** tree, Steady Hands burns fewer meals, Thrifty now and then uses up nothing and Second Helping now and then gives you one more. See [[Skill trees]].

## Recipes

All ingredients below require 1 of each unless noted otherwise.

All burnt dishes have a vendor price of 1.

### Levels 1 to 100

{{recipes:cooking|levels=1-100}}

### Levels 101 to 300

{{recipes:cooking|levels=101-300}}

### Levels 301 to 999

{{recipes:cooking|levels=301-999}}

Bananas and mangoes only grow on the [[Mangrove]] island; Mackerel, Tuna, Marlin, Anglerfish, Giant Squid and Sea Serpent are only caught [at sea](/wiki/Fishing#fish-from-the-sea).

### Resources

These are cooked to go into other dishes (their recipes are in the lists above):

| Item | Burnt Dish | Ingredient In |
|---|---|---|
| Flour | None | Bread, Banana Bread, Apple Pie, Mango Tart, Prings, Chocolate Chip Cookies, Leviathans Royal Stew, Poseidons Guardian Feast |
| Bread | Burned Bread | Ham Sandwich, Grilled Cheese |
| Spice Mix | None | Skewers, Leviathans Royal Stew, Poseidons Guardian Feast |
| Butter | None | Ham Sandwich, Grilled Cheese, Apple Pie, Mango Tart, Chocolate Chip Cookies, Leviathans Royal Stew |
| Ham | None | Ham Sandwich, Grilled Cheese |
| Roasted Chicken | Burned Chicken | Poseidons Guardian Feast |
| Cheese | None | Grilled Cheese, Poseidons Guardian Feast |
| Raw Chicken Leg | None | Cooked Chicken Leg |
| Roast Beef | Burned Beef | Leviathans Royal Stew |
| Chocolate | None | Hot Chocolate, Chocolate Chip Cookies, Banana Split |
| Red Wine | None | Leviathans Royal Stew |
| Golden Leaf | None | Poseidons Guardian Feast |

### Dishes

The Heals column is the share of your maximum health a dish gives back when you eat it. A burnt dish heals far less (a burnt fish a fifth of the fish, most other burnt dishes 2%).

| Dish | Heals | Burnt Dish |
|---|---|---|
| Sprat | 3% | Burned Sprat |
| Shrimp | 4% | Burned Shrimp |
| Mackerel | 7% | Burned Mackerel |
| Red Sea Bass | 6% | Burned Red Sea Bass |
| Mango Smoothie | 7% | None |
| Bass | 8% | Burned Bass |
| Banana Bread | 9% | Burned Banana Bread |
| Ham Sandwich | 8% | None |
| Tuna | 11% | Burned Tuna |
| Perch | 10% | Burned Perch |
| Roasted Pork | 12% | Burned Pork |
| Salmon | 12% | Burned Salmon |
| Mango Salsa | 10% | None |
| Crab | 15% | Burned Crab |
| Cooked Chicken Leg | 10% | Burned Chicken Leg |
| Grilled Cheese | 9% | Burned Grilled Cheese |
| Marlin | 20% | Burned Marlin |
| Lobster | 20% | Burned Lobster |
| Apple Pie | 14% | Burned Apple Pie |
| Mango Tart | 13% | Burned Mango Tart |
| Blue Lobster | 25% | Burned Blue Lobster |
| Steak | 18% | Burned Steak |
| Anglerfish | 28% | Burned Anglerfish |
| Swordfish | 25% | Burned Swordfish |
| Skewers | 11% | Burned Skewers |
| Banana Split | 15% | None |
| Prings | 20% | None |
| Puffer Fish | 30% | Burned Puffer Fish |
| Hot Chocolate | 5% | None |
| Octopus | 35% | Burned Octopus |
| Chocolate Chip Cookies | 7% | Burned Chocolate Chip Cookies |
| Giant Squid | 38% | Burned Giant Squid |
| Manta Ray | 40% | Burned Manta Ray |
| Kraken | 45% | Burned Kraken |
| Sea Serpent | 48% | Burned Sea Serpent |
| Leviathans Royal Stew | 50% | Muddled Leviathan Broth |
| Poseidons Guardian Feast | 65% | Ruined Guardian Delight |

## Status effects

All food items recover some Health Points. Some consumable items give temporary effects to your character. Eat or drink one with `!use <item name>` (also `!eat`, `!drink` and `!consume`).

`!status`
`!effects`
:   Displays the current status effects on your character and how long they last.

`!auto use <dish> [count]`
:   Eats the next one each time the last one's effect runs out, up to 50. `!auto use stop` ends it. See [[Commands#Auto use|Auto use]].

Food buffs stack: eat the same dish while its effect runs and 75% of its time is added, up to two hours. A weaker dish does not replace a stronger buff that runs (it still heals); eat it again within 30 seconds to swap to it anyway.

| Level Req | Dish | Effect | Duration [minutes + seconds] |
|---|---|---|---|
| 15 | Mackerel | +5% Movement Speed | 1m 30s |
| 15 (Gathering) | Suuuuper Juicy Mango | +10% Movement Speed, +10% Attack Speed | 5m |
| 40 | Mango Smoothie | +5% Movement Speed | 2m |
| 60 | Banana Bread | +5% Attack Speed | 2m |
| 60 | Tuna | +6% Strength | 2m |
| 80 | Roasted Pork | +6% Defense | 2m 30s |
| 100 | Salmon | +5% Strength | 1m 30s |
| 110 | Mango Salsa | +5% Hit Chance | 2m |
| 130 | Crab | +5% Defense | 1m 30s |
| 150 | Grilled Cheese | +5% Defense | 1m 40s |
| 150 | Marlin | +8% Attack Speed | 2m 30s |
| 170 | Lobster | +7% Attack Power | 2m |
| 180 | Roast Beef | +7% Strength | 3m |
| 200 | Apple Pie | +5% Magic Power | 2m 30s |
| 200 | Mango Tart | +6% Dodge | 2m 30s |
| 220 | Blue Lobster | +8% Magic Power | 2m |
| 250 | Steak | +8% Strength | 3m 20s |
| 260 | Anglerfish | +10% Magic Power | 3m 20s |
| 280 | Swordfish | +10% Attack Speed | 3m |
| 300 | Skewers | +6% Attack Speed | 2m 20s |
| 320 | Banana Split | +8% Attack Speed | 3m |
| 350 | Prings | +10% Critical Hit Chance | 1m |
| 350 | Puffer Fish | +10% Dodge | 2m 30s |
| 420 | Hot Chocolate | +5% Hit Chance | 2m |
| 420 | Octopus | +12% Magic Power | 4m |
| 450 | Chocolate Chip Cookies | +10% Critical Hit Chance | 2m |
| 450 | Giant Squid | +12% Dodge | 3m 20s |
| 500 | Manta Ray | +10% Movement Speed | 4m |
| 500 | Red Wine | -5% Hit Chance, +5% Strength | 3m |
| 700 | Kraken | +12% Experience Gain | 5m |
| 800 | Sea Serpent | +14% Experience Gain | 5m |
| 900 | Leviathans Royal Stew | +15% Defense, +15% Strength | 6m |
| 999 | Poseidons Guardian Feast | +20% Magic Power, +20% Attack Power, +20% Healing Power | 10m |

See also: [[Fishing]], [[Farming]], [[Resources#gathering|Gathering]], [[Alchemy]]
