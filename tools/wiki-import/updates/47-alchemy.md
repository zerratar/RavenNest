---
title: Alchemy
date: 2026-12-02T15:47:00Z
summary: Brought up to v0.9.7: real potion effects and durations, Tome of Ironhill and Tome of Eldara, tome prices, item names as in the game, Vial is Crafting, !teleport, the Artisan tree
categories: Items, Skills
---
The **Alchemy** skill allows the player to create consumable Items with various effects, such as [potions](#potions-and-tomes) and [tomes](#potions-and-tomes).

`!train alchemy`
:   Increasing [Alchemy](/wiki/Alchemy) level will unlock items you can brew.

`!brew [item name] [amount]`
:   Changes training to alchemy and brews a specific item, which is added to your inventory. A full valid item name must be specified in order to be brewed, and only one will be brewed unless an amount is specified. When the name is not found, the game only suggests things Alchemy can make. Also `!alchemise`, `!alchemize` and `!conjure`.

`!use <potion name>`
:   Drinks a potion (also `!drink`).

`!teleport <island>`
:   Uses a tome for that island (or a Tome of Teleportation) and takes you there. A tome cannot be used with `!use`.

`!status`
`!effects`
:   Displays the current status effects on your character and how long they last.

Alchemy levels earn skill points too: in the **Artisan** tree, Thrifty now and then uses up nothing and Second Helping now and then gives you one more potion. See [[Skill trees]].

## Resources

| Level Req | Picture | Item | Price | Ingredients | Ingredient In |
|---|---|---|---|---|---|
| 20 | ![String](/imgs/items/string.png) | String | 21 | [Hemp](/wiki/Resources#gathering) | [Tomes](#potions-and-tomes), [Rope and Sailcloth](/wiki/Crafting#other-materials) |
| 30 | ![Wood Pulp](/imgs/items/wood-pulp.png) | Wood Pulp | 31 | [Logs](/wiki/Woodcutting) | Paper |
| 40 | ![Paper](/imgs/items/paper.png) | Paper | 64 | [Resin](/wiki/Resources#gathering), Wood Pulp | [Tomes](#potions-and-tomes) |

Vials for potions are made with [Crafting](/wiki/Crafting#other-materials) (level 20, from Sand and Coal), not Alchemy.

### Dungeon and Raid Loot

Some alchemy items are obtained as [Raid](/wiki/Raids) and [Dungeon](/wiki/Dungeons) rewards only, and can be used for teleportation.

| Picture | Item | Ingredient In |
|---|---|---|
| ![Hearthstone](/imgs/items/hearthstone.png) | Hearthstone | Tome of Home |
| ![Wanderers Gem](/imgs/items/wanderers-gem.png) | Wanderers Gem | Tome of Away |
| ![Iron Emblem](/imgs/items/iron-emblem.png) | Iron Emblem | Tome of Ironhill |
| ![Kyo Crystal](/imgs/items/kyo-crystal.png) | Kyo Crystal | Tome of Kyo |
| ![Heim Rune](/imgs/items/heim-rune.png) | Heim Rune | Tome of Heim |
| ![Atrias Feather](/imgs/items/atrias-feather.png) | Atrias Feather | Tome of Atria |
| ![Eldaras Mark](/imgs/items/eldaras-mark.png) | Eldaras Mark | Tome of Eldara |
| ![Realmstone](/imgs/items/realmstone.png) | Realmstone | Tome of Teleportation |

## Potions and tomes

| Level Req | Picture | Item | Effects | Price | Ingredients |
|---|---|---|---|---|---|
| 10 | ![Health Potion](/imgs/items/health-potion.png) | Health Potion | Heals 15% of your maximum health at once. | 48 | [Yarrow](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 30 | ![Regen Potion](/imgs/items/regen-potion.png) | Regen Potion | Heals 25% of your maximum health over 15 seconds. | 79 | [Comfrey](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 50 | ![Defense Potion](/imgs/items/defense-potion.png) | Defense Potion | +20% Defense for 2 minutes. | 100 | [Sage](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 70 | ![Strength Potion](/imgs/items/strength-potion.png) | Strength Potion | +20% Strength for 2 minutes. | 121 | [Lavender](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 80 | ![Magic Potion](/imgs/items/magic-potion.png) | Magic Potion | +20% Magic Power for 2 minutes. | 142 | [Elderflower](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 80 | ![Tome of Home](/imgs/items/tome-of-home.png) | Tome of Home | Teleports you to Home. | 90 | Hearthstone, String, Paper |
| 100 | ![Ranged Potion](/imgs/items/ranged-potion.png) | Ranged Potion | +20% Ranged Power for 2 minutes. | 163 | [Valerian](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 120 | ![Healing Potion](/imgs/items/healing-potion.png) | Healing Potion | +20% Healing Power for 2 minutes. | 184 | [Chamomile](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 150 | ![Tome of Away](/imgs/items/tome-of-away.png) | Tome of Away | Teleports you to Away. | 157 | Wanderers Gem, String, Paper |
| 160 | ![Great Health Potion](/imgs/items/great-health-potion.png) | Great Health Potion | Heals 40% of your maximum health at once. | 226 | [Red Clover](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 200 | ![Great Defense Potion](/imgs/items/great-defense-potion.png) | Great Defense Potion | +40% Defense for 10 minutes. | 279 | [Mugwort](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 220 | ![Tome of Ironhill](/imgs/items/tome-of-ironhill.png) | Tome of Ironhill | Teleports you to Ironhill. | 231 | Iron Emblem, String, Paper |
| 240 | ![Great Strength Potion](/imgs/items/great-strength-potion.png) | Great Strength Potion | +40% Strength for 10 minutes. | 331 | [Goldenrod](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 280 | ![Great Magic Potion](/imgs/items/great-magic-potion.png) | Great Magic Potion | +40% Magic Power for 10 minutes. | 384 | [Wormwood](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 290 | ![Tome of Kyo](/imgs/items/tome-of-kyo.png) | Tome of Kyo | Teleports you to Kyo. | 304 | Kyo Crystal, String, Paper |
| 360 | ![Great Ranged Potion](/imgs/items/great-ranged-potion.png) | Great Ranged Potion | +40% Ranged Power for 10 minutes. | 457 | [Skullcap](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 360 | ![Tome of Heim](/imgs/items/tome-of-heim.png) | Tome of Heim | Teleports you to Heim. | 378 | Heim Rune, String, Paper |
| 400 | ![Great Healing Potion](/imgs/items/great-healing-potion.png) | Great Healing Potion | +40% Healing Power for 10 minutes. | 562 | [Lemon Balm](/wiki/Resources#gathering), [Vial](/wiki/Crafting#other-materials) |
| 430 | ![Tome of Atria](/imgs/items/tome-of-atria.png) | Tome of Atria | Teleports you to Atria. | 451 | Atrias Feather, String, Paper |
| 500 | ![Tome of Eldara](/imgs/items/tome-of-eldara.png) | Tome of Eldara | Teleports you to Eldara. | 525 | Eldaras Mark, String, Paper |
| 700 | ![Tome of Teleportation](/imgs/items/tome-of-teleportation.png) | Tome of Teleportation | Teleports you to the island you choose. | 735 | Realmstone, String, Paper |

See also: [[Resources#gathering|Gathering]], [[Cooking]]
