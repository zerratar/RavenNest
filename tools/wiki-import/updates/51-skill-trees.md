---
title: Skill trees
date: 2026-12-02T14:01:00Z
summary: New page: the skill trees as released in v0.9.7 (points, tiers, loadout, respec, the nine combat-side trees, the endings, the Gathering and Artisan trees, commands)
categories: Skills
aliases: Skill tree; Talents; Talent tree; Skill points; Capstones; Endings
---
Your levels give you **skill points**, and the skill trees are where you spend them. Each tree belongs to a skill and holds **passives**, which work by themselves, and **active skills**, which your character uses on its own in fights once they are in your **loadout**. There are nine trees for fighting (one for each combat skill, and Beastmaster for [[Taming]]) and two for trade skills (Gathering and Artisan).

Spend points with `!learn` in chat, on your character's Skill trees tab on the website, or try a build first in the website's [skill tree planner](/skill-trees), which needs no sign in and can share a build as a link. The website's [combat guide](/combat) explains how fights work.

## Skill points

Every level earns into one pool of points, which pays for every tree:

| From | Points |
|---|---|
| The eight combat skills (Attack, Defense, Strength, Vitality, Ranged, Magic, Healing, Slayer), their levels added up | One per 10 levels up to 1,000, then one per 40 (274 with all eight at 999) |
| [[Taming]] | One per 10 levels up to 125, then one per 40 (34 at 999) |
| The nine trade skills (Woodcutting, Mining, Fishing, Farming, Gathering, Crafting, Cooking, Alchemy, Sailing), added up | One per 10 levels up to 400, then one per 150 (97 with all nine at 999) |

Trade levels add points without touching your combat level. `!tree` says how many points you have and where they come from.

## How the trees work

- **Tiers.** A skill in a tree opens when the tree's skill reaches the tier's level: **1, 100, 300, 600**, and the endings at **999**.
- **Paths.** A skill needs one of the skills linked to it in the tier below; the first tier is open. The map on the website draws the links.
- **Costs.** A passive usually costs 1 point a rank on the first tier, 2 on the second, 3 on the third and 4 on the fourth, and most have 5 ranks. An active skill costs 3, 5, 8 or 10 points by tier. An ending costs 15. `!tree <skill>` tells you what one costs.
- **Loadout.** Your loadout has four slots for active skills (five with Battle Rhythm from the Vitality tree). A new active goes into a free slot by itself. Your character uses the actives in its loadout on its own, each at its own moment: Taunt when an enemy attacks someone else, Mend when an ally is below 60% health, Execute when the target is below 20% health, and so on. `!tree <skill>` says when.
- **Gear.** Some actives need a weapon: a shield for Shield Bash, a melee weapon for Cleave and its relatives, a bow for the Marksman actives, a staff for the Elements actives, a battle pet out for Sic 'Em and Call of the Wild. Without it the skill is never used.
- **Respec.** `!respec` gives back every point you spent. The first one is free; after that it takes a Tome of Forgetting (every weekly quest and finished quest chain gives one, see [[Quests]]) or 1,000 coins for every point spent. Not during a raid, dungeon, duel or tower climb.

## The combat trees

Active skills are in **bold**.

| Tree (skill) | Level 1 | Level 100 | Level 300 | Level 600 |
|---|---|---|---|---|
| Bulwark (Defense), the tank | Thick Skin, Watchful, **Taunt** | **Shield Wall**, Shield Training, Steadfast | **Shield Bash**, Spiked Armor, Hold the Line | **Rally**, Last Stand |
| Restoration (Healing), the healer | **Mend**, Devotion | **Renew**, Quick Hands, Gentle Presence | **Barrier**, **Cleanse**, Warding Light | **Sanctuary**, Smite |
| Might (Strength), big melee hits | Brute Force, **Cleave** | **Crushing Blow**, Rend | **Whirlwind**, Executioner | **Leap**, Titan |
| Precision (Attack), accuracy and crits | Keen Eye, Sharp Edge | **Expose Weakness**, Deadly | **Flurry**, Swift | **Disarm**, Precision Strikes |
| Marksman (Ranged) | Steady Aim, **Multishot** | **Piercing Shot**, Eagle Eye | **Arrow Rain**, Hunter's Pace | **Snare**, **Rapid Fire** |
| Elements (Magic), the caster | Arcane Power, **Fireball** | **Frost Nova**, Quickened Casting, Searing | **Chain Lightning**, **Toxic Cloud**, Unravel | **Meteor** |
| Vitality (Vitality), staying alive | Hardy, **Second Wind** | Regeneration, Bloodthirst | Battle Rhythm, Resilience | **Iron Skin** |
| Hunter (Slayer), bosses and loot | Big Game, **Mark Prey** | **Execute**, Treasure Hunter | Pressure Points | Apex Predator |
| Beastmaster ([[Taming]]), your battle pet | Fang and Claw, Thick Hide, **Sic 'Em** | Back on Its Feet, Kinship, **Mend Pet** | Trick Training, Shared Mending, Keen Senses | Elemental Bond, Guardian's Oath, **Call of the Wild** |

A few special ones: **Last Stand** (once per fight a killing blow leaves you at 1 health), **Battle Rhythm** (one more active in your loadout), **Trick Training** (one more skill slot for your pet) and **Shared Mending** (healing you receive heals your pet too). The Beastmaster tree spends your points on your [battle pet](/wiki/Battle_pets) instead of on yourself.

Loot luck (Treasure Hunter, Legend of the Hunt, Fortune's Favorite) gives you more items from raids and dungeons.

## Endings

Each combat tree ends in **three endings** (capstones) for a maxed skill (level 999), 15 points each, and **you can learn only one of a tree's three**. The first is the all-rounder and needs one of the skills named beside it. The other two are paths that ask for all the skills of their theme below them, so you build toward one. A respec gives the choice back.

| Tree | Ending | Path | What it does | Needs |
|---|---|---|---|---|
| Bulwark | Unbreakable | | Less damage taken and much more threat | Rally or Last Stand |
| Bulwark | Shield of the Many | Guardian | You take part of the blows meant for allies near you | Rally and Thick Skin |
| Bulwark | Retribution | Avenger | Thorns, and a much harder hit after every block | Spiked Armor and Shield Training |
| Restoration | Miracle Worker | | Stronger heals that also shield | Sanctuary or Smite |
| Restoration | Holy Fire | Crusader | Your heals also strike an enemy; more damage to the undead | Smite and Devotion |
| Restoration | Guardian Angel | Lifebinder | Once a minute an ally near you who would die is saved | Barrier and Quick Hands |
| Might | Colossus | | More melee power and more damage to enemies low on health | Leap or Titan |
| Might | Blood Rage | Berserker | The less health you have, the harder you hit, and your blows heal you | Brute Force and Rend |
| Might | Aftershock | Earthshaker | Every fourth hit strikes everything around you | Cleave and Whirlwind |
| Precision | Perfect Form | Duelist | More critical hits, and they hit much harder | Disarm or Precision Strikes |
| Precision | First Blood | Assassin | Your first hit on a new target is a critical hit through part of its armor, and your crits poison | Sharp Edge and Precision Strikes |
| Precision | Flowing Steel | Blade Dancer | Faster with every hit in a row on one target | Swift and Flurry |
| Marksman | Deadeye | | More ranged power, and armor helps your targets less | Snare or Rapid Fire |
| Marksman | Clean Kill | Sniper | Far more damage to healthy enemies | Eagle Eye and Piercing Shot |
| Marksman | Volley | Stormbow | Every third shot hits a second enemy | Multishot and Hunter's Pace |
| Elements | Archmage | | More magic power and faster casting | Meteor |
| Elements | Wildfire | Pyromancer | Much stronger burns that jump on when an enemy dies | Searing and Fireball |
| Elements | Eye of the Storm | Stormcaller | Lightning hits harder with every jump, shorter cooldowns | Chain Lightning and Unravel |
| Vitality | Undying | | Much more health, and it keeps coming back in a fight | Iron Skin |
| Vitality | Crimson Pact | Blood Drinker | Life steal, and what you do not need becomes a shield | Bloodthirst and Hardy |
| Vitality | Ironblood | Ironblood | Fewer critical hits on you, far more healing received | Resilience and Iron Skin |
| Hunter | Legend of the Hunt | | More damage to bosses and more loot | Apex Predator |
| Hunter | Thin the Herd | Culler | More damage to everything that is not a boss, more still after a kill | Execute and Pressure Points |
| Hunter | Fortune's Favorite | Fortune's Favorite | Nothing in a fight, a lot more loot from raids and dungeons | Treasure Hunter |
| Beastmaster | Pack Leader | | A packmate of your pet's own kind fights beside it at half strength | Elemental Bond, Guardian's Oath or Call of the Wild |
| Beastmaster | Alpha | Alpha | No packmate: one larger, stronger pet | Fang and Claw and Guardian's Oath |
| Beastmaster | Trailblazer | Trailblazer | A much better gatherer pet | Keen Senses and Back on Its Feet |

`!learn assassin` (the path's name) or `!learn first blood` (the ending's) learns it. On the website's map the three endings are the crowns at the end of each tree.

## The trade trees

Gatherers and crafters have two trees of their own, on the **Trade** tab of the planner and of your character's Skill trees tab. They are all passives: nothing to put in a loadout, they work by themselves while you gather and make things. A skill in them opens once **one** of its tree's skills is at its level, and then works in each of the tree's skills that is.

| Tree (skills) | Skills | At 999 |
|---|---|---|
| Gathering ([[Woodcutting]], [[Mining]], [[Fishing]], [[Farming]], Gathering) | Sure Hands (better odds on every find), Village's Share (now and then one more for the village), Bountiful (a chance that a find is two), Tireless (a chance that a round counts twice), Quick Return (every find comes round again sooner), Nest Finder (now and then a Chick, Kitten or Piglet Egg while you gather) | Master of the Trade: in a skill at 999 every round counts twice for the village, and Tireless's chance is doubled |
| Artisan ([[Crafting]], [[Cooking]], [[Alchemy]]) | Steady Hands (fewer burned meals), Thrifty (a chance that making something uses up nothing), Second Helping (a chance of one more meal or potion), Gem Salvager (a better chance to keep a gem you take out of its socket; needs Crafting 300), Gem Cutter (combining gems costs up to 30% less), Enchanter's Patience (a shorter wait between enchants) | Master Artisan: in a skill at 999, Thrifty and Second Helping are each worth more |

See [[Gems]] for Gem Salvager and Gem Cutter, and [[Enchanting]] for Enchanter's Patience.

## Commands

`!tree`
:   Your free and earned skill points, where they come from, and your loadout.

`!tree <tree>`
:   Lists a tree's skills, and for a combat tree its three endings and which one you chose. For example `!tree might`, `!tree gathering`, `!tree beastmaster`.

`!tree <skill>`
:   Explains one skill: what it does, when your character uses it, which weapon it needs, the level that opens it, what it costs and the path to it. For example `!tree cleave`, `!tree assassin`.

`!learn <skill>`
:   Spends points on a skill; for a skill with ranks the reply shows the rank it is at now (3/5). For example `!learn cleave`. A name that could mean more than one skill is not learned on a guess: type the full name.

`!loadout`
`!loadout <slot> <skill>`
`!loadout clear <slot>`
:   Shows your loadout, puts an active skill you know in a slot (`!loadout 1 cleave`), or empties a slot.

`!respec`
`!respec confirm`
:   `!respec` tells you what a respec would cost; `!respec confirm` gives back all your points.

`!skilltree` and `!talents` work the same as `!tree`.

See also: [[Combat skills]], [[Other skills]], [[Taming]], [[Battle pets]], [[The Tower]], [[Gems]].
