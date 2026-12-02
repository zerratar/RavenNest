---
title: Resources
date: 2026-12-02T15:40:00Z
summary: Brought up to v0.9.7: how gathering works (waits, island levels, village, Gathering tree), new gems, sea fish, Flax, bananas and mangoes, Sugar and Cinnamon, Linen and Leather, uses checked against the recipes; fixed Vial and the tome item names
categories: Items, Resources, Skills
---
**Resources** are items that are used for making [weapons](/wiki/Weapons), [armor](/wiki/Armor) and consumable items. Most resources can be obtained by training the [mining](/wiki/Mining), [woodcutting](/wiki/Woodcutting), [farming](/wiki/Farming), [fishing](/wiki/Fishing), or [gathering](/wiki/Resources#gathering) skills. A higher level opens more resources and makes every find a little likelier. Some resources must be [crafted](/wiki/Crafting), [cooked](/wiki/Cooking), or [brewed](/wiki/Alchemy) from other resources.

## How gathering works

- Every resource asks for a level in its skill. Lower level resources are still found at higher levels.
- After you find something, the same item cannot be found again until its wait is over. The skill pages show the wait of every item. Targeting an item (`!chop`, `!mine`, `!fish`, `!farm` or `!gather` with its name) goes for that item first, and the others come while it waits.
- Woodcutting, Mining, Fishing and Farming also add wood, ore, fish and wheat to your stream's [[Village|village]].
- Your Woodcutting, Mining, Fishing, Farming and Gathering levels earn skill points too, and the **Gathering** tree spends them on finds that are likelier, come round sooner, come in twos now and then, and more for the village. See [[Skill trees]].
- A gatherer [[Battle pets|battle pet]] out with you finds more too.
- Keep an eye out while you gather: now and then a find is something odd.

## Islands

Every island asks for a level in the skill you gather there:

| Island | Gathering level |
|---|---|
| Home | 1 |
| Away | 50 |
| Ironhill | 100 |
| Kyo | 200 |
| Heim | 300 |
| Atria | 500 |
| Eldara | 700 |
| Mangrove (the banana island) | Any, once your stream has opened it |

## Coins

Coins are acquired by selling items to the [Vendor](/wiki/Vendor), or on the [Marketplace](/wiki/Marketplace). They can be used to buy items from the marketplace, automatically join [dungeons](/wiki/Dungeons) and [raids](/wiki/Raids), remove the cooldown on [enchanting](/wiki/Enchanting), and give your skill points back (`!respec`, see [[Skill trees]]).

`!value <item name>`
:   Checks the number of coins you will receive for selling the item to the vendor.

`!vendor <item name> [amount]`
:   Sells the specified number of items to the vendor. Only one will be sold unless an amount is specified.

`!coins`
:   This command checks the current amount of coins in your inventory. Also `!gold`, `!res` and `!resources`.

## Mining

`!train mining`
:   [Mining](/wiki/Mining) yields raw ore resources for [crafting](/wiki/Crafting), and raw gems. The Mining level dictates what ores can be mined. Any ore can be gained from any of the mining locations as long as the character has the required level. Lower level ores will still be mined at higher levels.

`!mine [item name]`
:   Changes the character's training to Mining and prioritizes a specific ore to mine more of. Other ores will only be mined during the prioritized ore's cooldown time.

| Level Req | Item | Vendor Price | Ingredient In |
|---|---|---|---|
| 1 | Copper Ore | 1 | Bronze Bar |
| 1 | Tin Ore | 1 | Bronze Bar |
| 10 | Sapphire | 10 | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| 15 | Iron Ore | 14 | Iron Bar and Steel Bar |
| 20 | Emerald | 20 | Emerald [Ring](/wiki/Accessories) and Emerald [Amulet](/wiki/Accessories), [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| 20 | Silver | 20 | Silver Bar |
| 30 | Coal | 30 | Vial, Steel Bar, Silver Bar, Gold Bar, Mithril Bar, Adamantite Bar, Rune Bar, Dragon Bar, Abraxas Bar, Phantom Bar, Lionite Bar, Ethereum Bar, Ancient Bar, Atlarus Bar and all Elder Bars |
| 30 | Ruby | 30 | Ruby [Ring](/wiki/Accessories) and Ruby [Amulet](/wiki/Accessories), [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| 40 | Gold Nugget | 40 | Gold Bar and Golden Leaf |
| 40 | Topaz | 40 | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| 60 | Amethyst | 60 | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| 60 | Mithril Ore | 134 | Mithril Bar |
| 80 | Adamantite Ore | 187 | Adamantite Bar |
| 80 | Onyx | 80 | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| 100 | Diamond | 100 | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| 110 | Rune Ore | 260 | Rune Bar |
| 180 | Dragon Ore | 360 | Dragon Bar, Dragon [Ring](/wiki/Accessories) and Dragon [Amulet](/wiki/Accessories) |
| 250 | Eldrium | 250 | All Elder Bars |
| 350 | Abraxas Ore | 500 | Abraxas Bar |
| 450 | Phantom Ore | 700 | Phantom Bar, Phantom [Ring](/wiki/Accessories) and Phantom [Amulet](/wiki/Accessories) |
| 575 | Lionite Ore | 980 | Lionite Bar |
| 700 | Ethereum Ore | 1,370 | Ethereum Bar |
| 850 | Ancient Ore | 1,900 | Ancient Bar |
| 999 | Atlarus Ore | 2,600 | Atlarus Bar |

## Crafting

*Note: [Crafting](/wiki/Crafting) Material quantity is 1 unless specified.*

| Level Req | Item | Vendor Price | Crafting Materials | Ingredient In |
|---|---|---|---|---|
| 1 | Bronze Bar | 2 | Copper Ore, Tin Ore | Bronze [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Bronze Bar, tier 1 [class gear](/wiki/Crafting#class-gear) |
| 10 | Iron Bar | 29 | Iron Ore x2 | Iron [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Iron Bar, [boat parts](/wiki/Crafting#other-materials) |
| 15 | Steel Bar | 46 | Iron Ore, Coal | Steel [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Steel Bar, [boat parts](/wiki/Crafting#other-materials) |
| 20 | Silver Bar | 52 | Silver, Coal | Not used in recipes |
| 30 | Gold Bar | 105 | Gold Nugget, Coal x2 | Gold [Ring](/wiki/Accessories) and Gold [Amulet](/wiki/Accessories) |
| 50 | Mithril Bar | 266 | Mithril Ore, Coal x4 | Mithril [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Mithril Bar, Iron Fittings, tier 2 [class gear](/wiki/Crafting#class-gear) |
| 70 | Adamantite Bar | 385 | Adamantite Ore, Coal x6 | Adamantite [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Adamantite Bar |
| 90 | Rune Bar | 525 | Rune Ore, Coal x8 | Rune [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Rune Bar, tier 3 [class gear](/wiki/Crafting#class-gear) |
| 120 | Dragon Bar | 693 | Dragon Ore, Coal x10 | Dragon [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Dragon Bar |
| 150 | Abraxas Bar | 997 | Abraxas Ore, Coal x15 | Abraxas [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Abraxas Bar, tier 4 [class gear](/wiki/Crafting#class-gear) |
| 180 | Phantom Bar | 1,365 | Phantom Ore, Coal x20 | Phantom [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Phantom Bar |
| 220 | Lionite Bar | 1,816 | Lionite Ore, Coal x25 | Lionsbane [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Lionite Bar, tier 5 [class gear](/wiki/Crafting#class-gear) |
| 260 | Ethereum Bar | 2,383 | Ethereum Ore, Coal x30 | Ether [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Ethereum Bar |
| 300 | Ancient Bar | 3,255 | Ancient Ore, Coal x40 | Ancient [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Ancient Bar |
| 350 | Atlarus Bar | 4,305 | Atlarus Ore, Coal x50 | Atlarus [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Atlarus Bar, the Dreadforged [weapons](/wiki/Weapons), tier 6 [class gear](/wiki/Crafting#class-gear) |
| 400 | Elder Bronze Bar | 2,417 | Coal x60, Eldrium x2, Bronze Bar | Elder Bronze [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 450 | Elder Iron Bar | 3,285 | Coal x70, Eldrium x4, Iron Bar | Elder Iron [armor](/wiki/Armor) and [weapons](/wiki/Weapons), the Dreadforged [weapons](/wiki/Weapons) |
| 500 | Elder Steel Bar | 4,143 | Coal x80, Eldrium x6, Steel Bar | Elder Steel [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 550 | Elder Mithril Bar | 5,214 | Coal x90, Eldrium x8, Mithril Bar | Elder Mithril [armor](/wiki/Armor) and [weapons](/wiki/Weapons), tier 7 [class gear](/wiki/Crafting#class-gear) |
| 600 | Elder Adamantite Bar | 6,179 | Coal x100, Eldrium x10, Adamantite Bar | Elder Adamantite [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 650 | Elder Rune Bar | 7,953 | Coal x110, Eldrium x15, Rune Bar | Elder Rune [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 700 | Elder Dragon Bar | 9,757 | Coal x120, Eldrium x20, Dragon Bar | Elder Dragon [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 750 | Elder Abraxas Bar | 11,000 | Coal x130, Eldrium x25, Abraxas Bar | Elder Abraxas [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 800 | Elder Phantom Bar | 13,000 | Coal x140, Eldrium x30, Phantom Bar | Elder Phantom [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 850 | Elder Lionite Bar | 16,000 | Coal x160, Eldrium x35, Lionite Bar | Elder Lionsbane [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 900 | Elder Ethereum Bar | 18,000 | Coal x180, Eldrium x40, Ethereum Bar | Elder Ether [armor](/wiki/Armor) and [weapons](/wiki/Weapons), tier 8 [class gear](/wiki/Crafting#class-gear) |
| 950 | Elder Ancient Bar | 22,000 | Coal x200, Eldrium x50, Ancient Bar | Elder Ancient [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| 990 | Elder Atlarus Bar | 29,000 | Coal x300, Eldrium x60, Atlarus Bar | Elder Atlarus [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |

Linen (2 [Flax](/wiki/Farming)), Leather (2 Hide, found while training a combat skill) and Wood Plank (2 [Logs](/wiki/Woodcutting)) are crafted at level 1. See [[Crafting#Other materials|Crafting]] for these and the boat parts.

## Woodcutting

`!train woodcutting`
:   [Woodcutting](/wiki/Woodcutting) yields raw Wood resources, which can be used for [Crafting](/wiki/Crafting).

`!chop [item name]`
:   Changes the character's training to woodcutting and targets a specific wood to gather more of.

| Level Req | Item | Vendor Price | Ingredient In |
|---|---|---|---|
| 1 | Logs | 1 | Bronze [Staff](/wiki/Weapons#staves), Bronze [Bow](/wiki/Weapons#bows), Bronze [Spear](/wiki/Weapons), Iron Staff, Iron Bow, Iron Spear, Wood Pulp and [Wood Plank](/wiki/Crafting#other-materials) |
| 10 | Bristle Logs | 10 | Steel [Staff](/wiki/Weapons#staves), Steel [Bow](/wiki/Weapons#bows), Steel [Spear](/wiki/Weapons) |
| 15 | Glowbark Logs | 15 | Mithril [Staff](/wiki/Weapons#staves), Mithril [Bow](/wiki/Weapons#bows), Mithril [Spear](/wiki/Weapons) |
| 30 | Mystwood Logs | 30 | Adamantite [Staff](/wiki/Weapons#staves), Adamantite [Bow](/wiki/Weapons#bows), Adamantite [Spear](/wiki/Weapons), and [Boat Hull](/wiki/Crafting#other-materials) |
| 50 | Sandrift Logs | 50 | Rune [Staff](/wiki/Weapons#staves), Rune [Bow](/wiki/Weapons#bows), Rune [Spear](/wiki/Weapons) |
| 70 | Pineheart Logs | 70 | Dragon [Staff](/wiki/Weapons#staves), Dragon [Bow](/wiki/Weapons#bows), Dragon [Spear](/wiki/Weapons), and [Mast](/wiki/Crafting#other-materials) |
| 100 | Ebonshade Logs | 100 | Abraxas [Staff](/wiki/Weapons#staves), Abraxas [Bow](/wiki/Weapons#bows), Abraxas [Spear](/wiki/Weapons), and [Keel](/wiki/Crafting#other-materials) |
| 130 | Ironbark Logs | 130 | Phantom [Staff](/wiki/Weapons#staves), Phantom [Bow](/wiki/Weapons#bows), Phantom [Spear](/wiki/Weapons), and [Large Hull](/wiki/Crafting#other-materials) |
| 170 | Frostbite Logs | 170 | Lionsbane [Staff](/wiki/Weapons#staves), Lionsbane [Bow](/wiki/Weapons#bows), Lionsbane [Spear](/wiki/Weapons) |
| 200 | Dragonwood Logs | 200 | Ether [Staff](/wiki/Weapons#staves), Ether [Bow](/wiki/Weapons#bows), Ether [Spear](/wiki/Weapons) |
| 240 | Goldwillow Logs | 240 | Ancient [Staff](/wiki/Weapons#staves), Ancient [Bow](/wiki/Weapons#bows), Ancient [Spear](/wiki/Weapons) |
| 300 | Shadowoak Logs | 300 | Atlarus [Staff](/wiki/Weapons#staves), Atlarus [Bow](/wiki/Weapons#bows), Atlarus [Spear](/wiki/Weapons), and the [Dreadforged Staff](/wiki/Weapons) |
| 400 | Elderwood Logs | 400 | Elder Bronze [Staff](/wiki/Weapons#staves), Elder Bronze [Bow](/wiki/Weapons#bows), Elder Bronze [Spear](/wiki/Weapons), Elder Iron Staff, Elder Iron Bow, Elder Iron Spear, Elder Steel Staff, Elder Steel Bow, Elder Steel Spear |
| 500 | Celestial Logs | 500 | Elder Mithril [Staff](/wiki/Weapons#staves), Elder Mithril [Bow](/wiki/Weapons#bows), Elder Mithril [Spear](/wiki/Weapons), Elder Adamantite Staff, Elder Adamantite Bow, Elder Adamantite Spear |
| 650 | Ethereal Logs | 650 | Elder Rune [Staff](/wiki/Weapons#staves), Elder Rune [Bow](/wiki/Weapons#bows), Elder Rune [Spear](/wiki/Weapons), Elder Dragon Staff, Elder Dragon Bow, Elder Dragon Spear |
| 800 | Chronos Logs | 800 | Elder Abraxas [Staff](/wiki/Weapons#staves), Elder Abraxas [Bow](/wiki/Weapons#bows), Elder Abraxas [Spear](/wiki/Weapons), Elder Phantom Staff, Elder Phantom Bow, Elder Phantom Spear, Elder Ether Staff, Elder Ether Bow, Elder Ether Spear |
| 950 | Voidheart Logs | 950 | Elder Lionsbane [Staff](/wiki/Weapons#staves), Elder Lionsbane [Bow](/wiki/Weapons#bows), Elder Lionsbane [Spear](/wiki/Weapons), Elder Ancient Staff, Elder Ancient Bow, Elder Ancient Spear, Elder Atlarus Staff, Elder Atlarus Bow, Elder Atlarus Spear |

## Fishing

`!train fishing`
:   [Fishing](/wiki/Fishing) yields Fish resources, which can be used for [Cooking](/wiki/Cooking).

`!fish [item name]`
:   Changes the character's training to fishing and targets a specific fish to gather more of.

| Level Req | Item | Vendor Price | Ingredient In |
|---|---|---|---|
| 1 | Raw Sprat | 1 | Sprat |
| 5 | Raw Shrimp | 5 | Shrimp |
| 20 | Raw Red Sea Bass | 20 | Red Sea Bass |
| 50 | Raw Bass | 50 | Bass |
| 70 | Raw Perch | 70 | Perch |
| 100 | Raw Salmon | 100 | Salmon |
| 130 | Raw Crab | 130 | Crab |
| 170 | Raw Lobster | 170 | Lobster |
| 220 | Raw Blue Lobster | 220 | Blue Lobster |
| 280 | Raw Swordfish | 280 | Swordfish |
| 350 | Raw Puffer Fish | 350 | Puffer Fish |
| 420 | Raw Octopus | 420 | Octopus |
| 500 | Raw Manta Ray | 500 | Manta Ray |
| 700 | Raw Kraken | 700 | Kraken |
| 900 | Raw Leviathan | 900 | Leviathans Royal Stew |
| 999 | Raw Poseidons Guardian | 999 | Poseidons Guardian Feast |

These only bite at sea, from your own [[Boats|boat]]:

| Level Req | Item | Vendor Price | Ingredient In |
|---|---|---|---|
| 1 | Message in a Bottle | 1 | Opened with `!use bottle` |
| 15 | Raw Mackerel | 15 | Mackerel |
| 60 | Raw Tuna | 60 | Tuna |
| 150 | Raw Marlin | 150 | Marlin |
| 260 | Raw Anglerfish | 260 | Anglerfish |
| 450 | Raw Giant Squid | 450 | Giant Squid |
| 800 | Raw Sea Serpent | 800 | Sea Serpent |

## Farming

`!train farming`
:   [Farming](/wiki/Farming) yields different types of crop resources, which can be used for Cooking, and Flax for Linen.

`!farm [item name]`
:   Changes training to farming and targets a specific item to gather more of.

| Level Req | Item | Vendor Price | Ingredient In |
|---|---|---|---|
| 1 | Wheat | 1 | Flour |
| 5 | Flax | 5 | [Linen](/wiki/Crafting#other-materials) |
| 5 | Potato | 5 | Prings |
| 10 | Tomato | 10 | Mango Salsa, Leviathans Royal Stew, Poseidons Guardian Feast |
| 10 | Yeast | 10 | Bread, Cheese |
| 30 | Cumin | 30 | Spice Mix |
| 40 | Coriander | 40 | Spice Mix, Mango Salsa |
| 50 | Paprika | 50 | Spice Mix |
| 60 | Turmeric | 60 | Spice Mix |
| 70 | Apple | 70 | Apple Pie |
| 80 | Carrots | 80 | - |
| 90 | Garlic | 90 | - |
| 100 | Onion | 100 | Mango Salsa, Leviathans Royal Stew, Poseidons Guardian Feast |
| 120 | Milk | 120 | Butter, Cheese, Chocolate, Hot Chocolate, Mango Smoothie, Banana Split, Poseidons Guardian Feast |
| 140 | Eggs | 140 | Banana Bread, Mango Tart, Poseidons Guardian Feast |
| 160 | Raw Chicken | 160 | Roasted Chicken, Raw Chicken Leg |
| 200 | Raw Pork | 200 | Roasted Pork, Ham |
| 240 | Raw Meat | 240 | Roast Beef, Steak, Skewers |
| 320 | Grapes | 320 | Red Wine |
| 400 | Cacao | 400 | Chocolate |
| 800 | Truffle | 800 | - |

## Cooking

`!train cooking`
:   Increasing cooking level unlocks more food to cook.

`!cook [item name] [amount]`
`!prepare [item name] [amount]`
:   Changes training to cooking and cooks a specific item, which is added to your inventory. A full valid item name must be specified in order to be cooked, and only one item will be cooked unless an amount is specified.

| Level Req | Dish | Vendor Price | Burnt Dish | Ingredients | Ingredient In |
|---|---|---|---|---|---|
| 10 | Flour | 10 | None | [Wheat](/wiki/Farming) | Bread, Banana Bread, Apple Pie, Mango Tart, Prings, Chocolate Chip Cookies, Leviathans Royal Stew, Poseidons Guardian Feast |
| 30 | Bread | 43 | Burned Bread | [Yeast](/wiki/Farming), [Salt](/wiki/Resources#gathering), [Water](/wiki/Resources#gathering), Flour | Ham Sandwich, Grilled Cheese |
| 30 | Spice Mix | 310 | None | [Coriander](/wiki/Farming), [Cumin](/wiki/Farming), [Turmeric](/wiki/Farming), [Paprika](/wiki/Farming), [Salt](/wiki/Resources#gathering), [Black Pepper](/wiki/Resources#gathering) | Skewers, Leviathans Royal Stew, Poseidons Guardian Feast |
| 70 | Butter | 126 | None | [Milk](/wiki/Farming) | Ham Sandwich, Grilled Cheese, Apple Pie, Mango Tart, Chocolate Chip Cookies, Leviathans Royal Stew |
| 90 | Ham | 331 | None | [Raw Pork](/wiki/Farming), [Salt](/wiki/Resources#gathering), [Black Pepper](/wiki/Resources#gathering) | Ham Sandwich, Grilled Cheese |
| 100 | Roasted Chicken | 168 | Burned Chicken | [Raw Chicken](/wiki/Farming) | Poseidons Guardian Feast |
| 110 | Cheese | 157 | None | [Yeast](/wiki/Farming), [Milk](/wiki/Farming), [Salt](/wiki/Resources#gathering) | Grilled Cheese, Poseidons Guardian Feast |
| 140 | Raw Chicken Leg | 168 | None | [Raw Chicken](/wiki/Farming) | Cooked Chicken Leg |
| 180 | Roast Beef | 252 | Burned Beef | [Raw Meat](/wiki/Farming) | Leviathans Royal Stew |
| 400 | Chocolate | 651 | None | [Cacao](/wiki/Farming), [Milk](/wiki/Farming), [Sugar](/wiki/Resources#gathering) | Hot Chocolate, Chocolate Chip Cookies, Banana Split |
| 500 | Red Wine | 3,360 | None | [Grapes](/wiki/Farming) x10 | Leviathans Royal Stew |
| 850 | Golden Leaf | 892 | None | [Gold Nugget](/wiki/Mining) | Poseidons Guardian Feast |

## Gathering

`!train gathering`
:   Gathering yields different types of provisions (aka foraging), which can be used for Alchemy. Some of them can be used for Cooking. Gathering adds nothing to the village.

`!gather [item name]`
:   Changes training to gathering and targets a specific item to gather more of. Items above your level are refused and your training stays as it is.

Bananas and mangoes grow only on the [[Mangrove]] island, and the Suuuuper Juicy Mango is a rare find there. A higher level opens more items and makes every find a little likelier. After you find something, the same item cannot be found again until its wait is over (the Wait column).

| Level Req | Picture | Item | Vendor Price | Wait | Ingredient In |
|---|---|---|---|---|---|
| 1 | ![Banana](/imgs/items/banana.png) | Banana (Mangrove only) | 1 | 30 s | Banana Bread, Banana Split; the monkeys want them too (`!banana`) |
| 1 | ![Water](/imgs/items/water.png) | Water | 1 | 10 s | Bread, Leviathans Royal Stew |
| 5 | ![Sand](/imgs/items/sand.png) | Sand | 5 | 15 s | Vial |
| 10 | ![Yarrow](/imgs/items/yarrow.png) | Yarrow | 10 | 15 s | Health Potion |
| 15 | ![Mango](/imgs/items/mango.png) | Mango (Mangrove only) | 15 | 40 s | Mango Smoothie, Mango Salsa, Mango Tart |
| 15 | ![Mushroom](/imgs/items/mushroom.png) | Mushroom | 15 | 30 s | Leviathans Royal Stew |
| 15 | ![Suuuuper Juicy Mango](/imgs/items/suuuuper-juicy-mango.png) | Suuuuper Juicy Mango (Mangrove only) | 15 | 30 min | Eaten as it is ([status effects](/wiki/Cooking#status-effects)) |
| 20 | ![Hemp](/imgs/items/hemp.png) | Hemp | 20 | 30 s | String, Sailcloth |
| 20 | ![Salt](/imgs/items/salt.png) | Salt | 20 | 40 s | Bread, Spice Mix, Ham, Cheese, Steak, Prings |
| 25 | ![Black Pepper](/imgs/items/black-pepper.png) | Black Pepper | 96 | 50 s | Spice Mix, Ham, Steak, Prings |
| 30 | ![Resin](/imgs/items/resin.png) | Resin | 30 | 30 s | Paper, Boat Hull, Large Hull, Keel |
| 40 | ![Comfrey](/imgs/items/comfrey.png) | Comfrey | 40 | 1 min | Regen Potion |
| 60 | ![Sage](/imgs/items/sage.png) | Sage | 60 | 3 min | Defense Potion |
| 80 | ![Lavender](/imgs/items/lavender.png) | Lavender | 80 | 5 min | Strength Potion |
| 100 | ![Elderflower](/imgs/items/elderflower.png) | Elderflower | 100 | 7 min | Magic Potion |
| 100 | ![Sugar](/imgs/items/sugar.png) | Sugar | 100 | 6 min | Apple Pie, Chocolate, Chocolate Chip Cookies, Banana Bread, Banana Split, Mango Smoothie, Mango Tart |
| 120 | ![Cinnamon](/imgs/items/cinnamon.png) | Cinnamon | 120 | 6 min | Apple Pie |
| 120 | ![Valerian](/imgs/items/valerian.png) | Valerian | 120 | 10 min | Ranged Potion |
| 140 | ![Chamomile](/imgs/items/chamomile.png) | Chamomile | 140 | 10 min | Healing Potion |
| 180 | ![Red Clover](/imgs/items/red-clover.png) | Red Clover | 180 | 15 min | Great Health Potion |
| 230 | ![Mugwort](/imgs/items/mugwort.png) | Mugwort | 230 | 30 min | Great Defense Potion |
| 280 | ![Goldenrod](/imgs/items/goldenrod.png) | Goldenrod | 280 | 1 h | Great Strength Potion |
| 330 | ![Wormwood](/imgs/items/wormwood.png) | Wormwood | 330 | 1 h | Great Magic Potion |
| 400 | ![Skullcap](/imgs/items/skullcap.png) | Skullcap | 400 | 1 h | Great Ranged Potion |
| 500 | ![Lemon Balm](/imgs/items/lemon-balm.png) | Lemon Balm | 500 | 2 h | Great Healing Potion |

## Alchemy

`!train alchemy`
:   Increasing [Alchemy](/wiki/Alchemy) level will unlock items you can brew.

`!brew [item name] [amount]`
:   Changes training to alchemy and brews a specific item, which is added to your inventory. A full valid item name must be specified in order to be brewed, and only one will be brewed unless an amount is specified. Also `!alchemise`, `!alchemize` and `!conjure`.

| Level Req | Item | Price | Ingredients | Ingredient In |
|---|---|---|---|---|
| 20 | String | 21 | [Hemp](/wiki/Resources#gathering) | [Tomes](/wiki/Alchemy#potions-and-tomes), [Rope and Sailcloth](/wiki/Crafting#other-materials) |
| 30 | Wood Pulp | 31 | [Logs](/wiki/Woodcutting) | Paper |
| 40 | Paper | 64 | [Resin](/wiki/Resources#gathering), Wood Pulp | [Tomes](/wiki/Alchemy#potions-and-tomes) |

Vials are made with [Crafting](/wiki/Crafting#other-materials) (level 20, from Sand and Coal).

### Dungeon and Raid Loot

Some alchemy items are obtained as [Raid](/wiki/Raids) and [Dungeon](/wiki/Dungeons) rewards only, and can be used for teleportation.

| Item | Ingredient In |
|---|---|
| Hearthstone | Tome of Home |
| Wanderers Gem | Tome of Away |
| Iron Emblem | Tome of Ironhill |
| Kyo Crystal | Tome of Kyo |
| Heim Rune | Tome of Heim |
| Atrias Feather | Tome of Atria |
| Eldaras Mark | Tome of Eldara |
| Realmstone | Tome of Teleportation |
