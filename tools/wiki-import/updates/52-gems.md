---
title: Gems
date: 2026-12-02T16:20:00Z
summary: Brought up to v0.9.8: the gems in the class gear of tower floors 4 to 6 and of gates, and the Shadowstone from S-rank gates and breaks instead of heroic dungeons
categories: Items
aliases: Gem; Sockets; Socket; Gems and sockets; Shadowstone
---
Gems go into the **sockets** of your gear for stats or an element. Raw gems come from [[Mining]], and more from the tower, raids and dungeons. Your [clan](/wiki/Clans) enchants them into gems, three gems of a tier combine into one of the next, and `!socket` puts one into an item.

![Flawless Ruby](/imgs/items/flawless-ruby.png "thumb")

## Raw gems

Mining finds the raw gems from these Mining levels:

| Raw gem | Mining level |
|---|---|
| ![Sapphire](/imgs/items/sapphire.png) Sapphire | 10 |
| ![Emerald](/imgs/items/emerald.png) Emerald | 20 |
| ![Ruby](/imgs/items/ruby.png) Ruby | 30 |
| ![Topaz](/imgs/items/topaz.png) Topaz | 40 |
| ![Amethyst](/imgs/items/amethyst.png) Amethyst | 60 |
| ![Onyx](/imgs/items/onyx.png) Onyx | 80 |
| ![Diamond](/imgs/items/diamond.png) Diamond | 100 |

## Enchanting raw gems

A raw gem does nothing in a socket until it is enchanted, and gems are enchanted by a clan's [[Enchanting]] skill: you need to be in a clan that has learned Enchanting. `!gems enchant ruby 5` enchants five raw rubies. Each one comes out at a tier rolled by your clan's Enchanting level:

| Clan Enchanting level | Flawed | Polished | Flawless |
|---|---|---|---|
| 30 or lower | none | none | none |
| 130 | 50% | 6% | none |
| 250 | 50% | 30% | none |
| 400 | 50% | 30% | 10% |

The chances climb steadily between the levels in the table, and the rest of the time the gem is Chipped. A Perfect gem is only made by combining.

## Tiers and combining

There are five tiers. Each gives more than the one before: a Flawed gem twice what a Chipped one gives, Polished 3.5 times, Flawless 6 times and Perfect 10 times.

`!gems combine ruby flawed` turns three gems of a kind and tier into one of the next tier, for coins:

| Three of | Make one | Costs |
|---|---|---|
| ![Chipped Ruby](/imgs/items/chipped-ruby.png) Chipped | Flawed | 1,000 coins |
| ![Flawed Ruby](/imgs/items/flawed-ruby.png) Flawed | Polished | 5,000 coins |
| ![Polished Ruby](/imgs/items/polished-ruby.png) Polished | Flawless | 25,000 coins |
| ![Flawless Ruby](/imgs/items/flawless-ruby.png) Flawless | Perfect | 125,000 coins |

Gem Cutter in the Artisan [skill tree](/wiki/Skill_trees) takes up to 30% off the price.

## What each gem does

A gem does something different in a weapon, in armor and in a ring or amulet. The numbers are for a Chipped gem, with a Perfect one in brackets.

| Gem | In a weapon | In armor | In a ring or amulet |
|---|---|---|---|
| Ruby | 3% (30%) of your hits become fire damage | 1.5% (15%) fire resistance | 4% (40%) stronger burns |
| Sapphire | 3% (30%) of your hits become ice damage | 1.5% (15%) ice resistance | 4% (40%) longer stuns, freezes and roots |
| Topaz | 3% (30%) of your hits become lightning damage | 1.5% (15%) lightning resistance | 4% (40%) stronger lightning jumps |
| Emerald | 3% (30%) of your hits become poison damage | 1.5% (15%) poison resistance | 4% (40%) stronger poison |
| Diamond | 0.5% (5%) critical hit chance | 1% (10%) fewer critical hits on you | 2% (20%) critical hit damage |
| Onyx | 0.4% (4%) life steal | 0.5% (5%) more health | 2% (20%) more healing received |
| Amethyst | 2% (20%) healing power | 0.5% (5%) to every resistance | 1.5% (15%) shorter cooldowns |

Fire burns, ice chills (five chills freeze), lightning jumps to the next enemy and can stun, and poison stacks. Enemies shrug off some elements and are weak to others: click an enemy to see which. `!gems ruby` says what a ruby does where.

## Sockets

Weapons, armor (not hats or masks), rings and amulets have sockets from item level 25. An item's level is the skill levels it asks for added up, or its own level when that is higher.

| Item level | Sockets | Two-handed weapons |
|---|---|---|
| 25 | 1 | 2 |
| 150 | 2 | 4 |
| 400 | 3 | 6 |

Weapons held in both hands (two-handed swords, axes and spears, staves and bows) have twice the sockets, as many as a one-handed weapon and a shield or an off-hand weapon together. Rings and amulets have one socket at most. No item has more than six.

Only what is in your hands counts: a bow's gems and stats count when you train Ranged, a staff's when you train Magic or Healing, and the melee weapons, the off-hand weapon and the shield when you fight in melee. A shield beside a two-handed weapon does not count.

`!socket rune sword ruby` puts your best ruby into the first free socket of your Rune Sword. Name a tier to pick the gem (`!socket rune sword flawless ruby`), and add a socket number to pick the socket. A number on a filled socket replaces the gem in it.

You can also socket a gem, or take one out, from an item's window on your character's page on the website.

## Taking a gem out

A gem taken out, or socketed over, usually crumbles. You are told your chance to keep it first, and you add `confirm` to go ahead.

- There is no chance to keep it while your clan's Enchanting level is below 100. From there the chance rises to 40% at clan Enchanting 400.
- Gem Salvager in the Artisan [skill tree](/wiki/Skill_trees) adds 5% a rank (3 ranks).
- The chance is never more than 55%.

## Gems from the tower

The first time your stream clears a part of [[The Tower]], everyone who fought finds a piece of class gear with a gem of that floor already in it: an Emerald in the Overgrown Halls and the Moonblossom Keep, a Sapphire in the Frozen Vault, a Topaz in the Storm Spire, a Ruby in the Dread Citadel and the Emberforge Deeps. The higher the floor, the better the gem. [Gates](/wiki/Dungeons) and breaks can drop their floor's class gear with its gem too. Chat says what you found, for example "Sorcerer Robe with a Flawed Sapphire".

## The Shadowstone

![Chipped Shadowstone](/imgs/items/chipped-shadowstone.png "thumb")

The Shadowstone is a gem that cannot be made or combined, only found: rarely, on tower chests from floor 2 up, tower floor bosses, the guardians of S-rank gates and breaks (and red A-rank ones), and classic raid bosses. It works in armor only. It gives **Substitution**: a chance to escape a boss's slam or spit as it lands, as a shadow sliding out of the ring. It never works against a normal swing.

| Shadowstone | Chance to escape | At most once every |
|---|---|---|
| Chipped | 40% | 30 seconds |
| Flawed | 45% | 27 seconds |
| Polished | 50% | 24 seconds |
| Flawless | 55% | 21 seconds |
| Perfect | 60% | 18 seconds |

A Shadowstone always comes back when you take it out. With more than one source of Substitution the best one counts; they never add up.

## Commands

`!gems`
:   Lists your enchanted gems.

`!gems <gem>`
:   What a gem does in a weapon, in armor and in a ring or amulet. For example `!gems ruby`.

`!gems enchant <raw gem> <amount>`
:   Has your clan enchant raw gems. For example `!gems enchant ruby 5`.

`!gems combine <gem> <tier> [times]`
:   Combines three gems of a tier into one of the next, for coins. Add a number to do it more than once. For example `!gems combine ruby flawed 2`.

`!socket <item> <gem> [socket]`
:   Puts a gem into an item. For example `!socket rune sword flawless ruby 2`.

`!unsocket <item> [socket]`
:   Takes a gem out of an item. You are told the chance to keep it first; add `confirm` to go ahead. For example `!unsocket rune sword 2 confirm`.

`!gem` works the same as `!gems`.

See also: [[Enchanting]], [[Clans]], [[Mining]], [[Weapons]], [[Armor]], [[Accessories]], [[Skill trees]], [[The Tower]].
