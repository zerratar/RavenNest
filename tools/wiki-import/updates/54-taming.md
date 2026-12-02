---
title: Taming
date: 2026-12-02T16:22:00Z
summary: Brought up to v0.9.8: the Beastmaster tree's tiers and endings open sooner (from the game's data), mastery at Taming 999
categories: Skills
aliases: Tame; Beastmaster
---
Taming is the skill of the [[Battle pets]]. It trains by itself while a battle pet is out with you, with whatever you train, and with every try at taming a creature. Your Taming level decides which creatures you can tame and how likely it is, how high your pets can level, how big your stable is, how many skills your pets can use and when they can evolve. Its levels also add skill points, and they open the Beastmaster gear.

Taming is not trained with `!train`: get a battle pet out and it trains on its own.

## How it trains

- **With a pet out.** While a battle pet is out, Taming gets a quarter of the experience of whatever you train, fighting or gathering. Once Taming has caught up with the level of the skill you are training, it gets a tenth instead. So a high level player catches up fast, then Taming grows along with everything else.
- **With every try.** While you are taming (`!tame`), every creature of that kind you defeat is a try, and every try gives Taming experience, tamed or not. A try at a creature far below your Taming level counts for less.

Your pet gets its own quarter of your experience too, and can never be a higher level than your Taming.

## Taming chances

You can only tame a creature once your Taming is at its level (see [[Battle pets#Creatures to tame|Creatures to tame]]), and only by fighting it on an island where it lives while training a combat skill.

| | Chance a try |
|---|---|
| At the creature's Taming level | 2% |
| Each level above it | 0.04% more |
| At most | 8% |
| With a treat it loves in your bag | 50% more (one treat is eaten when it works) |
| With Beastmaster gear | its tame chance more, on top |

Lord Quackers is much harder: a tenth of the usual chance. `!tame` tells you your chance with your treats and gear counted.

## What its levels open

| Taming | What opens |
|---|---|
| 1 | 3 stable places, 2 skill slots for your pets, the first creatures and eggs |
| 30 | A 4th stable place |
| 50 | Your pets' first evolution (pet level 30) |
| 75 | A 5th stable place |
| 100 | A 3rd skill slot for your pets |
| 150 | A 6th stable place, your pets' second evolution (pet level 100) |
| 300 | A 7th stable place |
| 400 | A 4th skill slot for your pets |
| 500 | An 8th stable place |

Higher creatures and eggs need more Taming: Tormented Souls 15, Metalons 30, the dragons 100 and Lord Quackers 150, and eggs from Taming 1 to 100 (the Dragon Spark Egg). Your clan's Rookery can add two more stable places (see [[Battle pets#The Rookery|the Rookery]]).

## Skill points

Taming's levels add skill points to the same pool as your combat levels: one every 10 levels up to level 125, then one every 40 levels, 34 points at Taming 999. They do not change your combat level. `!tree` says where your points come from. See [[Skill trees]].

## The Beastmaster tree

Taming has a skill tree of its own, **Beastmaster**: points spent on your pet instead of yourself.

- Passives: **Fang and Claw** (your pet hits harder and heals more), **Thick Hide** (more health for your pet), **Back on Its Feet** (a knocked out pet gets up sooner), **Kinship** (you are tougher with your pet at your side), **Shared Mending**, **Keen Senses** (a gatherer pet finds more), **Elemental Bond** (with your pet out your own hits carry its element) and **Guardian's Oath** (a tank pet takes more of the blows meant for you).
- **Trick Training**: one more skill slot for your pet.
- Commands your character gives by itself when they are in your loadout: **Sic 'Em** (your pet goes for your target with a heavy blow), **Mend Pet** (patches your pet up and gets it back on its feet) and **Call of the Wild** (your pet attacks half again as fast and hits harder for 8 seconds).
- The tree's tiers open at Taming {{value:skilltrees.tiers}}. At the last of these you choose one of three endings (at Taming 999 you master it: a quarter stronger): **Pack Leader** (a packmate of your pet's kind fights beside it at half strength), **Alpha** (no packmate: one larger, stronger pet) or **Trailblazer** (a much better gatherer pet).

`!tree beastmaster` lists it, `!learn` spends points and `!loadout` puts the commands in your loadout. The [skill tree planner](/skill-trees) shows the whole tree.

## Beastmaster gear

The Beastmaster line is the first gear that Taming levels open. Its furs and hides give less armor than plate, but your pet hits and heals harder, has more health and is back on its feet sooner, a gatherer pet finds more, and taming is likelier. You get more health and critical hits with any weapon, but no power bonus of your own: with a pet out it keeps up with a damage set, without one it does not.

| Tier | Taming level |
|---|---|
| Fledgling | 1 |
| Trapper | 30 |
| Houndmaster | 70 |
| Falconer | 120 |
| Wildheart | 200 |
| Packlord | 400 |
| Primal | 650 |
| Wyrmkin | 900 |

Each tier has a Hide Vest, Hide Breeches, Handler Gloves, Tracking Boots, and two head pieces to choose your look from (a Feathered Hat and a Pelt Hood). They are made with [[Crafting]]; `!req fledgling hide vest` tells you what a piece takes.

![Fledgling Hide Vest](/imgs/items/fledgling-hide-vest.png "thumb")

It is worn by choice, since no combat skill calls for it. `!equip beastmaster` (or `!equip tamer`) puts on your best set, and `!outfit pin` keeps it as a skill's outfit. Its stats show in the pet view of your character's details window ("Power from you"). Fighters with a pet out sometimes find a Beastmaster piece in a tower chest instead of their own line's.

## Commands

`!tame <creature>`
:   Starts taming a kind of creature, for example `!tame bunny`. Each one you defeat is a try.

`!tame`
:   Tells you what you are taming and your chance a try.

`!tame stop`
:   Stops taming.

`!tree beastmaster`
:   Lists the Beastmaster tree.

`!equip beastmaster`
`!equip tamer`
:   Puts on your best Beastmaster gear.

See also: [[Battle pets]], [[Skill trees]], [[Clans]], [[Other skills]], [the pets page](/pets).
