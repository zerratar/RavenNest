---
title: Alchemy
date: 2026-12-13T18:00:00Z
summary: v0.9.8.4a: potions stack (75% of their time per extra potion, up to two hours) and !auto use. Before that, v0.9.7: real potion effects and durations, Tome of Ironhill and Tome of Eldara, tome prices, item names as in the game, Vial is Crafting, !teleport, the Artisan tree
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

{{items:type=alchemy|levels=2-999}}

String goes into the [tomes](#potions-and-tomes) and into [Rope and Sailcloth](/wiki/Crafting#other-materials), Wood Pulp into Paper, and Paper into the [tomes](#potions-and-tomes).

Vials for potions are made with [Crafting](/wiki/Crafting#other-materials) (level 20, from Sand and Coal), not Alchemy.

### Dungeon and Raid Loot

Some alchemy items are obtained as [Raid](/wiki/Raids) and [Dungeon](/wiki/Dungeons) rewards only, and can be used for teleportation.

{{items:type=alchemy|levels=1}}

Each one goes into one tome: the Hearthstone into the Tome of Home, the Wanderers Gem into the Tome of Away, the Iron Emblem into the Tome of Ironhill, the Kyo Crystal into the Tome of Kyo, the Heim Rune into the Tome of Heim, the Atrias Feather into the Tome of Atria, the Eldaras Mark into the Tome of Eldara and the Realmstone into the Tome of Teleportation.

## Potions and tomes

### Potions

{{recipes:alchemy|name=potion}}

| Potion | Effects |
|---|---|
| Health Potion | Heals 15% of your maximum health at once. |
| Regen Potion | Heals 25% of your maximum health over 15 seconds. |
| Defense Potion | +20% Defense for 2 minutes. |
| Strength Potion | +20% Strength for 2 minutes. |
| Magic Potion | +20% Magic Power for 2 minutes. |
| Ranged Potion | +20% Ranged Power for 2 minutes. |
| Healing Potion | +20% Healing Power for 2 minutes. |
| Great Health Potion | Heals 40% of your maximum health at once. |
| Great Defense Potion | +40% Defense for 10 minutes. |
| Great Strength Potion | +40% Strength for 10 minutes. |
| Great Magic Potion | +40% Magic Power for 10 minutes. |
| Great Ranged Potion | +40% Ranged Power for 10 minutes. |
| Great Healing Potion | +40% Healing Power for 10 minutes. |

**Stacking**: drink another of the same potion while its effect runs and 75% of its time is added, up to two hours: a Great potion adds 7.5 minutes, a plain one 90 seconds. The reply says how long it lasts now. A stronger potion replaces a weaker one at its own full time. A weaker one does not replace a stronger one that runs: you keep the potion and are told so, and drinking it again within 30 seconds swaps to it anyway.

`!auto use <potion name> [count]`
:   Drinks the next potion each time the last one runs out, up to 50, for example `!auto use great strength potion`. `!auto use stop` ends it. See [[Commands#Auto use|Auto use]].

### Tomes

{{recipes:alchemy|name=tome}}

Each tome teleports you to the island in its name (Home, Away, Ironhill, Kyo, Heim, Atria or Eldara); the Tome of Teleportation takes you to the island you choose.

See also: [[Resources#gathering|Gathering]], [[Cooking]]
