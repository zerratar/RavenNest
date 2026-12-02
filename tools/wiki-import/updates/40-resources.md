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

Copper Ore and Tin Ore, the two ores of a Bronze Bar, are mined from level 1:

{{item:Copper Ore}}

{{item:Tin Ore}}

Everything else, from level 10 on:

{{items:type=mining|levels=2-999}}

| Item | Ingredient In |
|---|---|
| Copper Ore | Bronze Bar |
| Tin Ore | Bronze Bar |
| Sapphire | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| Iron Ore | Iron Bar and Steel Bar |
| Emerald | Emerald [Ring](/wiki/Accessories) and Emerald [Amulet](/wiki/Accessories), [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| Silver | Silver Bar |
| Coal | Vial, Steel Bar, Silver Bar, Gold Bar, Mithril Bar, Adamantite Bar, Rune Bar, Dragon Bar, Abraxas Bar, Phantom Bar, Lionite Bar, Ethereum Bar, Ancient Bar, Atlarus Bar and all Elder Bars |
| Ruby | Ruby [Ring](/wiki/Accessories) and Ruby [Amulet](/wiki/Accessories), [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| Gold Nugget | Gold Bar and Golden Leaf |
| Topaz | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| Amethyst | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| Mithril Ore | Mithril Bar |
| Adamantite Ore | Adamantite Bar |
| Onyx | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| Diamond | [Gems](/wiki/Gems), [pet evolution](/wiki/Battle_pets#evolving) |
| Rune Ore | Rune Bar |
| Dragon Ore | Dragon Bar, Dragon [Ring](/wiki/Accessories) and Dragon [Amulet](/wiki/Accessories) |
| Eldrium | All Elder Bars |
| Abraxas Ore | Abraxas Bar |
| Phantom Ore | Phantom Bar, Phantom [Ring](/wiki/Accessories) and Phantom [Amulet](/wiki/Accessories) |
| Lionite Ore | Lionite Bar |
| Ethereum Ore | Ethereum Bar |
| Ancient Ore | Ancient Bar |
| Atlarus Ore | Atlarus Bar |

## Crafting

{{items:type=crafting|name=bar}}

| Bar | Ingredient In |
|---|---|
| Bronze Bar | Bronze [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Bronze Bar, tier 1 [class gear](/wiki/Crafting#class-gear) |
| Iron Bar | Iron [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Iron Bar, [boat parts](/wiki/Crafting#other-materials) |
| Steel Bar | Steel [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Steel Bar, [boat parts](/wiki/Crafting#other-materials) |
| Silver Bar | Not used in recipes |
| Gold Bar | Gold [Ring](/wiki/Accessories) and Gold [Amulet](/wiki/Accessories) |
| Mithril Bar | Mithril [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Mithril Bar, Iron Fittings, tier 2 [class gear](/wiki/Crafting#class-gear) |
| Adamantite Bar | Adamantite [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Adamantite Bar |
| Rune Bar | Rune [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Rune Bar, tier 3 [class gear](/wiki/Crafting#class-gear) |
| Dragon Bar | Dragon [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Dragon Bar |
| Abraxas Bar | Abraxas [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Abraxas Bar, tier 4 [class gear](/wiki/Crafting#class-gear) |
| Phantom Bar | Phantom [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Phantom Bar |
| Lionite Bar | Lionsbane [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Lionite Bar, tier 5 [class gear](/wiki/Crafting#class-gear) |
| Ethereum Bar | Ether [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Ethereum Bar |
| Ancient Bar | Ancient [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Ancient Bar |
| Atlarus Bar | Atlarus [armor](/wiki/Armor) and [weapons](/wiki/Weapons), Elder Atlarus Bar, the Dreadforged [weapons](/wiki/Weapons), tier 6 [class gear](/wiki/Crafting#class-gear) |
| Elder Bronze Bar | Elder Bronze [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Iron Bar | Elder Iron [armor](/wiki/Armor) and [weapons](/wiki/Weapons), the Dreadforged [weapons](/wiki/Weapons) |
| Elder Steel Bar | Elder Steel [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Mithril Bar | Elder Mithril [armor](/wiki/Armor) and [weapons](/wiki/Weapons), tier 7 [class gear](/wiki/Crafting#class-gear) |
| Elder Adamantite Bar | Elder Adamantite [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Rune Bar | Elder Rune [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Dragon Bar | Elder Dragon [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Abraxas Bar | Elder Abraxas [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Phantom Bar | Elder Phantom [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Lionite Bar | Elder Lionsbane [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Ethereum Bar | Elder Ether [armor](/wiki/Armor) and [weapons](/wiki/Weapons), tier 8 [class gear](/wiki/Crafting#class-gear) |
| Elder Ancient Bar | Elder Ancient [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |
| Elder Atlarus Bar | Elder Atlarus [armor](/wiki/Armor) and [weapons](/wiki/Weapons) |

Linen (2 [Flax](/wiki/Farming)), Leather (2 Hide, found while training a combat skill) and Wood Plank (2 [Logs](/wiki/Woodcutting)) are crafted at level 1. See [[Crafting#Other materials|Crafting]] for these and the boat parts.

## Woodcutting

`!train woodcutting`
:   [Woodcutting](/wiki/Woodcutting) yields raw Wood resources, which can be used for [Crafting](/wiki/Crafting).

`!chop [item name]`
:   Changes the character's training to woodcutting and targets a specific wood to gather more of.

{{items:type=woodcutting|name=logs}}

| Item | Ingredient In |
|---|---|
| Logs | Bronze [Staff](/wiki/Weapons#staves), Bronze [Bow](/wiki/Weapons#bows), Bronze [Spear](/wiki/Weapons), Iron Staff, Iron Bow, Iron Spear, Wood Pulp and [Wood Plank](/wiki/Crafting#other-materials) |
| Bristle Logs | Steel [Staff](/wiki/Weapons#staves), Steel [Bow](/wiki/Weapons#bows), Steel [Spear](/wiki/Weapons) |
| Glowbark Logs | Mithril [Staff](/wiki/Weapons#staves), Mithril [Bow](/wiki/Weapons#bows), Mithril [Spear](/wiki/Weapons) |
| Mystwood Logs | Adamantite [Staff](/wiki/Weapons#staves), Adamantite [Bow](/wiki/Weapons#bows), Adamantite [Spear](/wiki/Weapons), and [Boat Hull](/wiki/Crafting#other-materials) |
| Sandrift Logs | Rune [Staff](/wiki/Weapons#staves), Rune [Bow](/wiki/Weapons#bows), Rune [Spear](/wiki/Weapons) |
| Pineheart Logs | Dragon [Staff](/wiki/Weapons#staves), Dragon [Bow](/wiki/Weapons#bows), Dragon [Spear](/wiki/Weapons), and [Mast](/wiki/Crafting#other-materials) |
| Ebonshade Logs | Abraxas [Staff](/wiki/Weapons#staves), Abraxas [Bow](/wiki/Weapons#bows), Abraxas [Spear](/wiki/Weapons), and [Keel](/wiki/Crafting#other-materials) |
| Ironbark Logs | Phantom [Staff](/wiki/Weapons#staves), Phantom [Bow](/wiki/Weapons#bows), Phantom [Spear](/wiki/Weapons), and [Large Hull](/wiki/Crafting#other-materials) |
| Frostbite Logs | Lionsbane [Staff](/wiki/Weapons#staves), Lionsbane [Bow](/wiki/Weapons#bows), Lionsbane [Spear](/wiki/Weapons) |
| Dragonwood Logs | Ether [Staff](/wiki/Weapons#staves), Ether [Bow](/wiki/Weapons#bows), Ether [Spear](/wiki/Weapons) |
| Goldwillow Logs | Ancient [Staff](/wiki/Weapons#staves), Ancient [Bow](/wiki/Weapons#bows), Ancient [Spear](/wiki/Weapons) |
| Shadowoak Logs | Atlarus [Staff](/wiki/Weapons#staves), Atlarus [Bow](/wiki/Weapons#bows), Atlarus [Spear](/wiki/Weapons), and the [Dreadforged Staff](/wiki/Weapons) |
| Elderwood Logs | Elder Bronze [Staff](/wiki/Weapons#staves), Elder Bronze [Bow](/wiki/Weapons#bows), Elder Bronze [Spear](/wiki/Weapons), Elder Iron Staff, Elder Iron Bow, Elder Iron Spear, Elder Steel Staff, Elder Steel Bow, Elder Steel Spear |
| Celestial Logs | Elder Mithril [Staff](/wiki/Weapons#staves), Elder Mithril [Bow](/wiki/Weapons#bows), Elder Mithril [Spear](/wiki/Weapons), Elder Adamantite Staff, Elder Adamantite Bow, Elder Adamantite Spear |
| Ethereal Logs | Elder Rune [Staff](/wiki/Weapons#staves), Elder Rune [Bow](/wiki/Weapons#bows), Elder Rune [Spear](/wiki/Weapons), Elder Dragon Staff, Elder Dragon Bow, Elder Dragon Spear |
| Chronos Logs | Elder Abraxas [Staff](/wiki/Weapons#staves), Elder Abraxas [Bow](/wiki/Weapons#bows), Elder Abraxas [Spear](/wiki/Weapons), Elder Phantom Staff, Elder Phantom Bow, Elder Phantom Spear, Elder Ether Staff, Elder Ether Bow, Elder Ether Spear |
| Voidheart Logs | Elder Lionsbane [Staff](/wiki/Weapons#staves), Elder Lionsbane [Bow](/wiki/Weapons#bows), Elder Lionsbane [Spear](/wiki/Weapons), Elder Ancient Staff, Elder Ancient Bow, Elder Ancient Spear, Elder Atlarus Staff, Elder Atlarus Bow, Elder Atlarus Spear |

## Fishing

`!train fishing`
:   [Fishing](/wiki/Fishing) yields Fish resources, which can be used for [Cooking](/wiki/Cooking).

`!fish [item name]`
:   Changes the character's training to fishing and targets a specific fish to gather more of.

{{items:type=fishing}}

Message in a Bottle, Raw Mackerel, Raw Tuna, Raw Marlin, Raw Anglerfish, Raw Giant Squid and Raw Sea Serpent only bite at sea, from your own [[Boats|boat]].

Every raw fish cooks into the fish of the same name, except Raw Leviathan, which goes into Leviathans Royal Stew, and Raw Poseidons Guardian, which goes into Poseidons Guardian Feast. A Message in a Bottle is opened with `!use bottle`.

## Farming

`!train farming`
:   [Farming](/wiki/Farming) yields different types of crop resources, which can be used for Cooking, and Flax for Linen.

`!farm [item name]`
:   Changes training to farming and targets a specific item to gather more of.

{{items:type=farming|levels=1-999}}

| Item | Ingredient In |
|---|---|
| Wheat | Flour |
| Flax | [Linen](/wiki/Crafting#other-materials) |
| Potato | Prings |
| Tomato | Mango Salsa, Leviathans Royal Stew, Poseidons Guardian Feast |
| Yeast | Bread, Cheese |
| Cabbage | - |
| Cumin | Spice Mix |
| Coriander | Spice Mix, Mango Salsa |
| Paprika | Spice Mix |
| Turmeric | Spice Mix |
| Apple | Apple Pie |
| Carrots | - |
| Garlic | - |
| Onion | Mango Salsa, Leviathans Royal Stew, Poseidons Guardian Feast |
| Milk | Butter, Cheese, Chocolate, Hot Chocolate, Mango Smoothie, Banana Split, Poseidons Guardian Feast |
| Eggs | Banana Bread, Mango Tart, Poseidons Guardian Feast |
| Raw Chicken | Roasted Chicken, Raw Chicken Leg |
| Raw Pork | Roasted Pork, Ham |
| Raw Meat | Roast Beef, Steak, Skewers |
| Grapes | Red Wine |
| Cacao | Chocolate |
| Truffle | - |

## Cooking

`!train cooking`
:   Increasing cooking level unlocks more food to cook.

`!cook [item name] [amount]`
`!prepare [item name] [amount]`
:   Changes training to cooking and cooks a specific item, which is added to your inventory. A full valid item name must be specified in order to be cooked, and only one item will be cooked unless an amount is specified.

{{items:type=cooking}}

Four dishes of their own also go into other dishes:

{{recipe:Bread}}

{{recipe:Roasted Chicken}}

{{recipe:Roast Beef}}

{{recipe:Red Wine}}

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

## Gathering

`!train gathering`
:   Gathering yields different types of provisions (aka foraging), which can be used for Alchemy. Some of them can be used for Cooking. Gathering adds nothing to the village.

`!gather [item name]`
:   Changes training to gathering and targets a specific item to gather more of. Items above your level are refused and your training stays as it is.

Bananas and mangoes grow only on the [[Mangrove]] island, and the Suuuuper Juicy Mango is a rare find there. A higher level opens more items and makes every find a little likelier. After you find something, the same item cannot be found again until its wait is over (the Wait column below).

{{items:type=gathering}}

The Golden Banana in this list is not gathered: it is dug up with pirate treasure on [[Mangrove]].

The rare mango:

{{item:Suuuuper Juicy Mango}}

| Item | Wait | Ingredient In |
|---|---|---|
| Banana (Mangrove only) | 30 s | Banana Bread, Banana Split; the monkeys want them too (`!banana`) |
| Water | 10 s | Bread, Leviathans Royal Stew |
| Sand | 15 s | Vial |
| Yarrow | 15 s | Health Potion |
| Mango (Mangrove only) | 40 s | Mango Smoothie, Mango Salsa, Mango Tart |
| Mushroom | 30 s | Leviathans Royal Stew |
| Suuuuper Juicy Mango (Mangrove only) | 30 min | Eaten as it is ([status effects](/wiki/Cooking#status-effects)) |
| Hemp | 30 s | String, Sailcloth |
| Salt | 40 s | Bread, Spice Mix, Ham, Cheese, Steak, Prings |
| Black Pepper | 50 s | Spice Mix, Ham, Steak, Prings |
| Resin | 30 s | Paper, Boat Hull, Large Hull, Keel |
| Comfrey | 1 min | Regen Potion |
| Sage | 3 min | Defense Potion |
| Lavender | 5 min | Strength Potion |
| Elderflower | 7 min | Magic Potion |
| Sugar | 6 min | Apple Pie, Chocolate, Chocolate Chip Cookies, Banana Bread, Banana Split, Mango Smoothie, Mango Tart |
| Cinnamon | 6 min | Apple Pie |
| Valerian | 10 min | Ranged Potion |
| Chamomile | 10 min | Healing Potion |
| Red Clover | 15 min | Great Health Potion |
| Mugwort | 30 min | Great Defense Potion |
| Goldenrod | 1 h | Great Strength Potion |
| Wormwood | 1 h | Great Magic Potion |
| Skullcap | 1 h | Great Ranged Potion |
| Lemon Balm | 2 h | Great Healing Potion |

## Alchemy

`!train alchemy`
:   Increasing [Alchemy](/wiki/Alchemy) level will unlock items you can brew.

`!brew [item name] [amount]`
:   Changes training to alchemy and brews a specific item, which is added to your inventory. A full valid item name must be specified in order to be brewed, and only one will be brewed unless an amount is specified. Also `!alchemise`, `!alchemize` and `!conjure`.

{{items:type=alchemy|levels=2-999}}

String goes into the [tomes](/wiki/Alchemy#potions-and-tomes) and into [Rope and Sailcloth](/wiki/Crafting#other-materials), Wood Pulp into Paper, and Paper into the [tomes](/wiki/Alchemy#potions-and-tomes).

Vials are made with [Crafting](/wiki/Crafting#other-materials) (level 20, from Sand and Coal).

### Dungeon and Raid Loot

Some alchemy items are obtained as [Raid](/wiki/Raids) and [Dungeon](/wiki/Dungeons) rewards only, and can be used for teleportation.

{{items:type=alchemy|levels=1}}

Each one goes into one tome: the Hearthstone into the Tome of Home, the Wanderers Gem into the Tome of Away, the Iron Emblem into the Tome of Ironhill, the Kyo Crystal into the Tome of Kyo, the Heim Rune into the Tome of Heim, the Atrias Feather into the Tome of Atria, the Eldaras Mark into the Tome of Eldara and the Realmstone into the Tome of Teleportation.
