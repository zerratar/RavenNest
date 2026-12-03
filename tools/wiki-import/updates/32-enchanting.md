---
title: Enchanting
date: 2026-12-02T13:32:00Z
summary: Brought up to v0.9.7: how many attributes an item takes, success and cooldown rules with the real numbers, the magical attributes (crit, life steal, thorns, threat and more), AIM/POWER/ARMOR no longer counted twice, Enchanter's Patience, gems and sockets; removed old notes
categories: Skills
---
Enchanting is a [clan skill](/wiki/Clans), meaning the only requirement for enchanting is to be a part of a clan that has learned it. Your clan's Enchanting level decides how well it goes.

Enchanting an item gives it one or more attributes: a bonus to a skill, more of the item's own aim, power or armor, or one of the magical attributes such as critical hits or life steal.

Items available for enchanting are: weapons, armor, shields, rings and amulets. Cosmetic pieces (hats and masks) can take an enchantment too.

Pets cannot have enchantments.

Enchanting does not destroy the item you enchant, and it remains in the inventory available for re-enchanting.

Once an item is enchanted, it becomes Soul bound. Soul bound items cannot be gifted to other players but can be transferred in between the player characters.

## How many attributes an item gets

An item can hold one attribute for every 50 levels of its item level, at least 1 and at most 20 (Elder Atlarus gear). The item level is the item's skill requirements added up, or its crafting level when that is higher. The [weapons](/wiki/Weapons), [armor](/wiki/Armor) and [accessories](/wiki/Accessories) pages list each item's "Max Enchants".

A clan can put at most 10 attributes on one item, or a third of its Enchanting level when that is more.

## Success rates

The chance of a full enchant (every attribute the item can hold) is your clan's Enchanting level divided by the item level. With the clan at or above the item's level it always succeeds in full. Below that, an enchant can also give half or a third of the attributes, just one, or fail.

## Cooldowns

Enchantments have cooldown periods. The cooldowns are affected by 2 factors: the level of the item and the enchantment level of the clan.

- After a successful enchant you wait up to an hour. An item at or above your clan's Enchanting level gives the full hour, less one second for every clan Enchanting level. A lower item gives a shorter wait: an item of half the clan's level about half of it.
- If an enchantment fails, the wait is a tenth of that.
- The wait is never shorter than 30 seconds.
- **Enchanter's Patience**, a skill in the Artisan [skill tree](/wiki/Skill_trees), makes the wait up to 15% shorter.

The cooldown can be removed with in game coins. It costs 50 coins for every second left.

## Enchantment commands

`!enchant <item_name>`
:   Will enchant the specified item.
example: `!enchant dragon amulet`

`!enchant replace <enchanted_item_name>`
:   Will change the enchantment completely (re-roll). Enchanting an item that already has an enchantment asks you to use this command, so you do not replace one by accident. There is a chance to roll for the same skills but this command is not meant to keep same skills and change only the bonuses.
example: `!enchant replace ruby ring of attack +25`

`!disenchant <enchanted_item_name>`
`!enchant remove <enchanted_item_name>`
:   Will remove the enchantment and the item will no longer be soul bound.
example: `!disenchant dragon amulet of attack +25`

`!disenchant last`
:   Will remove the enchantment from the last item the player enchanted.

`!enchant cooldown`
`!enchant cd`
:   Lets the user know how long the wait is until an item can be enchanted again, as well as the amount of coins needed to remove the cooldown.

`!enchant remove cooldown`, `!enchant clear cooldown`, `!enchant clear cd`, or `!enchant remove cd`
:   Will remove the cooldown of the enchants in between items with the cost of in game coins. It will clear your current enchanting cooldown.

*Tip*: Some items like phantom ring and archers ring can be replaced without the full name of the enchantment if it is the only item in the inventory with an enchantment. i.e. `!enchant replace archers ring II`

Some items are sensitive and must use the full name of the enchantment like the mages ring II as there is also a mages ring.

**Important Note**: When using `!enchant replace <enchanted_item_name>`: if there are no other similar items in the character's inventory and the enchanted name does not match, the command **will** replace the enchanted item in the inventory.

Check if you are enchanting on the right character slot or you might replace your favorite enchantment.

## Enchantment bonuses

An enchanted item is named after its biggest attribute and the sum of all of them, for example "Rune Chest of Power +12".

**Skills**: each skill can have an enchantment of up to +25%. Vitality and Taming have no enchantment.

**AIM, POWER and ARMOR**: each can have up to +20% of the item's own accuracy, power or armor. They only roll on items that have that stat.

**Magical attributes**:

| Attribute | Range | Fits |
|---|---|---|
| Crit chance | 1% to 5% | Weapons, rings, amulets |
| Crit damage | 2% to 25% | Weapons, rings, amulets |
| Attack speed | 1% to 8% | Weapons, rings, amulets, gloves |
| Armor penetration | 2% to 15% | Weapons, rings, amulets |
| Life steal | 1% to 5% | Weapons, rings, amulets |
| Thorns | 2% to 15% | Armor and shields |
| Damage reduction | 1% to 6% | Armor and shields |
| Threat | 5% to 30% | Shields, helmets and chests |

They count like the same stats on gear; the [combat guide](/combat) explains each one and its cap.

All weapons, armor, amulets and rings can stack the bonuses.
The shield bonus will not stack for 2H weapons, and a shield's stats do not count while you train Ranged, Magic or Healing.

A skill bonus is a share of your own level in that skill.
For example: +25% Magic gives a level 100 mage 25 more Magic levels and a level 800 mage 200 more.

## Equipping enchanted items

The easiest way to equip enchanted items is through the Equipment tab of your character page on the Ravenfall website. Enchantments do not count towards the level requirements for equipping items, or towards your combat level.

A Crafting, Cooking or Alchemy bonus does count towards a recipe's level requirement. This is the only way to reach the Crafting levels Elder Atlarus gear asks for (above 999).

## Enchanting benefits

Skill bonuses raise your effective level: for combat skills that means hitting more often and harder, for Healing bigger heals, and for [resource](/wiki/Resources) and production skills higher levels for what you gather and make.

## Gems

Your clan's Enchanting skill also enchants raw [gems](/wiki/Gems), which you then put into your gear's sockets:

`!gems enchant <gem> [amount]`
:   Has your clan enchant raw gems, for example `!gems enchant ruby 5`.

`!socket <item> <gem>`
:   Puts an enchanted gem into an item.

`!unsocket <item>`
:   Takes a gem out. It usually crumbles: you are told your chance to keep it first, and the higher your clan's Enchanting level, the better that chance.

Weapons, armor, shields, rings and amulets have sockets from item level 25: 1 socket, 2 from item level 150 and 3 from item level 400. Two-handed weapons, staves and bows have twice as many; rings and amulets at most 1. See [[Gems]].

See also: [[Clans]], [[Gems]], [[Weapons]], [[Armor]], [[Accessories]]
