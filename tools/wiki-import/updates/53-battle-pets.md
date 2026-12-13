---
title: Battle pets
date: 2026-12-13T18:00:00Z
summary: v0.9.8.4a: rarity (Epic and Legendary pets are 8% and 15% stronger), the winter festival's Gingerbread Man and Frostwing with their own skills. Before that, v0.9.8: the Beastmaster endings open at the last tier level (from the game's data), eggs from gates by rank, pets fight at their owner's synced level in the tower
categories: Ravenfall, Items
aliases: Battle pet; Pet battles; Eggs; Pet eggs
---
A battle pet follows you, fights beside you on your target and uses its skills by itself. While it is out, it and your [[Taming]] skill share in all the experience you earn, whatever you train, so both grow while you idle. A pet levels up, learns skills and evolves twice into a bigger, stronger form.

Battle pets are not the same as the cosmetic pets on the [[Pets]] page, but every cosmetic pet item can be woken to fight too (see below). `!pet` (no s) still picks your cosmetic pet, which shows whenever no battle pet is out.

The website's [pets page](/pets) shows every kind of pet with its role, element, skills and where to get it, and your character's page has a Pets tab with your stable.

## Getting a pet

There are four ways to get a battle pet:

- **Pick a starter.** Anyone whose stable is empty can pick one of three: the fox (damage), the bear (tank) or the fawn (healer).
- **Tame a creature.** Fight a creature on the island where it lives with `!tame`. Each one you defeat is a try at taming it. See [[Taming]].
- **Wake a pet item.** Every pet item you own can fight. It keeps its own look and grows a little at each stage.
- **Hatch an egg.** Eggs turn up now and then in dungeons, raids, tower chests, quests, play streaks and island events. An egg goes into your stable and hatches after some minutes of play.

## Commands

`!pets starter fox`
`!pets starter bear`
`!pets starter fawn`
:   Picks your first pet. Only for an empty stable.

`!tame <creature>`
:   Starts taming a kind of creature, for example `!tame bunny`. Each one you defeat while you train a combat skill is a try. Taming stops when you tame one: type it again for the next.

`!tame`
:   Tells you what you are taming and your chance a try.

`!tame stop`
:   Stops taming.

`!pets wake <pet item>`
:   Wakes a pet item you own so it can fight, for example `!pets wake raven`. `!pets wake` alone wakes the pet you wear. A woken pet only comes out while you still have its pet item.

`!pets hatch <egg>`
:   Puts an egg from your bag into your stable to warm, for example `!pets hatch wolf pup egg`. `!pets hatch` alone lists the eggs in your bag.

`!pets`
:   Shows the pet that is out: its level, role, element, health, skills and what its next evolution needs.

`!pets stable`
:   Lists all your pets and eggs, and how many places your stable has.

`!pets use <name>`
:   Sends a pet out with you. One pet is out at a time.

`!pets away`
:   Sends the pet back to rest in the stable. Your cosmetic pet shows again.

`!pets rename <new name>`
:   Renames the pet that is out. Letters, numbers and spaces only, up to 24 characters.

`!pets skills`
:   Shows the pet's skill slots, the skills it has learned and the ones it learns later.

`!pets slot <number> <skill>`
:   Puts a learned skill in a slot, for example `!pets slot 2 howl`.

`!pets evolve`
:   Evolves the pet that is out, when it has the level, your Taming level and the gems for it.

`!pets release <name> confirm`
:   Lets a pet go for good, to free a place in the stable. Without `confirm` you are asked first. Releasing an egg puts it back in your bag.

`!pets about <kind>`
:   Tells you about a kind of pet: its role, element, stages, how to get it and what it takes to evolve.

## Roles

Every kind of pet has a role, and its skills follow it.

| Role | What it does |
|---|---|
| **Tank** | Takes blows for you. |
| **Healer** | Keeps you standing. |
| **Damage** | Hits hard. |
| **Support** | Makes everyone around better. |
| **Gatherer** | Helps you find more while you gather. |

Many pets also carry an element (fire, ice, lightning or poison). Their hits carry it, and it decides which gems they need to evolve. A pet with no element fights with plain physical blows.

A pet that is knocked out lies down and gets back up after 30 seconds, with no other penalty.

## Levels and experience

- While a pet is out, it gets a quarter of the experience of whatever you train, fighting or gathering.
- A pet's level can never pass your Taming level. When it reaches your Taming level it waits there until Taming catches up.
- Your outfits remember the battle pet you had out with each skill: train that skill again and the pet comes back out with your gear (`!outfit`).
- In [[The Tower]] and in gates, where you are synced down to the fight's level, your pet fights at your synced level, or at its own when that is lower.

## Skills

A pet uses its skills by itself in a fight. It learns its own three as it levels: its first at level 1, more later (most at level 20 or 25, and level 60). Then it learns one more at each evolution and three more late, 8 in all. Its own skills, some examples:

- Tanks: **Guard** (every blow meant for you lands on the pet for 5 seconds), **Harden**, **Bodyslam**. The cow has **Moo** instead of Guard.
- Healers: **Lick Wounds** (heals the most hurt of you and your allies near), **Soothing Aura**, **Purify** (takes burn, chill, poison and bleed off an ally).
- Damage: **Pounce** or **Barrage**, **Frenzy** (attacks 40% faster for 6 seconds), and a breath of its element.
- Support: **Howl** (allies near attack 15% faster for 8 seconds), **Hex** (the target takes 12% more damage for 8 seconds).
- Gatherers: **Forage** (a 5% chance of one more resource per gather), **Keen Nose** (10% better chance at rare drops while gathering), **Dig** (now and then digs up a bonus item from the island).

Some kinds have skills of their own, like the panda's **Bamboo Snack**, the sheep's **Wool Coat**, the spider's web and Lord Quackers' **QUACK**.

Learned at the evolutions, one for each role:

| Role | First evolution (level 30) | Second evolution (level 100) |
|---|---|---|
| Tank | **Shield Wall**: you and your allies near take 15% less damage for 6 seconds | **Ground Pound**: hits every enemy around it, and they turn on it for 4 seconds |
| Healer | **Second Chance**: the most hurt of you and your allies near gets a quarter of their health back | **Sanctuary**: you and your allies near heal over 8 seconds and cannot be stunned, frozen or rooted for 4 |
| Damage | **Rend**: a bite that makes the target bleed for 6 seconds | **Finishing Bite**: a huge hit on a target below a fifth of its health |
| Support | **Rally**: you and your allies near deal 10% more damage for 8 seconds | **Daze**: enemies around it are stunned for 1 second and deal 10% less damage for 5 |
| Gatherer | **Sharp Eyes**: another 10% better chance at rare drops | **Pack Mule**: another 5% chance of one more resource |

Lord Quackers learns **QUAAACK** at the second evolution instead, and the goose **HOOONK**. You will know when it happens.

Learned late by every pet: **Second Wind** at level 200 (below half health it gets 15% of its health back), **Shake It Off** at level 300 (below half health: 30% less damage taken for 6 seconds and a tenth of its health back) and a burst of its element at level 400: **Inferno** (fire), **Blizzard** (ice), **Miasma** (poison), **Thunderclap** (lightning) or **Roar** (no element).

A pet has 2 skill slots to begin with, 3 at Taming 100 and 4 at Taming 400, and one more for each evolution. The Beastmaster tree's **Trick Training** adds one more, 7 at most. A new skill goes into a free slot by itself; with 8 skills and 7 slots at most, `!pets slot` picks which ones a grown pet uses.

## Evolving

A pet evolves twice. Each evolution gives it a new look and name, makes its numbers stronger (15% at the first, 30% at the second), gives it one more skill slot and teaches it a new skill to put in it. A woken pet item keeps its own look and grows a little bigger instead.

| Evolution | Pet level | Taming level | Raw gems |
|---|---|---|---|
| First | 30 | 50 | 10 |
| Second | 100 | 150 | 30 |

The gems are raw gems of the pet's kind:

| Pet | Gem |
|---|---|
| Fire pets | Ruby |
| Ice pets | Sapphire |
| Lightning pets | Topaz |
| Poison pets | Emerald |
| Damage pets with no element | Diamond |
| Tanks and gatherers with no element | Onyx |
| Healers and support pets with no element | Amethyst |

Raw gems come from mining and gathering, and more from the tower, raids and dungeons. See [[Gems]].

## The stable

Your stable holds 3 pets to begin with, and one more place opens at Taming 30, 75, 150, 300 and 500 (8 in all). Your clan's Rookery (below) adds one more at Rookery level 100 and another at 300. An egg that is warming takes a place too. When the stable is full, `!pets release` frees a place.

## Starter pets

| Starter | Role | Element | Stages |
|---|---|---|---|
| Fox | Damage | Fire | Fox Cub, Ember Fox, Ninetail |
| Bear | Tank | None | Bear Cub, Grizzly, Ursa Major |
| Fawn | Healer | None | Fawn, Deer, Forest Spirit |

## Creatures to tame

You tame a creature by fighting it on its island while `!tame` is on. Your Taming level has to be at least the creature's, and each defeat is a try. A treat the creature loves, carried in your bag, makes a tame 50% more likely; one is eaten when it works. See [[Taming]] for the chances.

| Creature | Stages | Role | Element | Taming | Treats |
|---|---|---|---|---|---|
| Bunny | Bunny, Jackalope, Moonhare | Support | None | 1 | Carrots |
| Cow | Calf, Cow, Moothunder | Tank | None | 1 | Wheat, Corn |
| Tormented Soul | Wisp, Tormented Soul, Wailing Wraith | Healer | Ice | 15 | Apple Pie, Bread |
| Metalon | Red Metalon, Purple Metalon, Green Metalon | Damage | Poison | 30 | Raw Meat |
| Red Dragon | Red Whelp, Red Drake, Red Dragon | Damage | Fire | 100 | Steak, Raw Meat |
| Blue Dragon | Blue Whelp, Blue Drake, Blue Dragon | Support | Ice | 100 | Steak, Raw Meat |
| White Dragon | White Whelp, White Drake, White Dragon | Tank | Ice | 100 | Steak, Raw Meat |
| Green Dragon | Green Whelp, Green Drake, Green Dragon | Damage | Poison | 100 | Steak, Raw Meat |
| Purple Dragon | Purple Whelp, Purple Drake, Purple Dragon | Support | Lightning | 100 | Steak, Raw Meat |
| Lord Quackers | Duckling Quackers, Sir Quackers, Lord Quackers | Damage | Fire | 150 | Bread, Banana Bread |

Bunnies and cows live on Home, the dragons and Lord Quackers on Ironhill, the Tormented Souls on [[Ravebridge]]. If you type `!tame` on an island where the creature does not live, the game tells you where it does. Lord Quackers is one of a kind and much harder to tame than the rest.

## Eggs

`!pets hatch` puts an egg in your stable, where it warms while you play and hatches into a level 1 pet. Hatching needs the Taming level in the table; keep the egg until you have it.

Where eggs turn up:

- Gates (dungeons), raids and tower chests, now and then. Higher-rank gates and higher tower parts have more kinds.
- A finished weekly quest (about one in seven), a seasonal quest, and the top helper of a finished stream quest. See [[Quests]].
- Playing days in a row: an egg on the 7th day, then every 14 days after (day 21, 35 and so on).
- The banana island's pirate raid and the regatta podium. See [[Mangrove]].
- [[Ravebridge]]'s story quests.
- The barkeep's speckled egg quest chain, which ends with a Dragon Spark Egg.
- Gathering, once you have learned **Nest Finder** in the Gathering tree: now and then a Chick, Kitten or Piglet Egg. See [[Skill trees]].

| | Egg | Hatches into | Role | Element | Taming | Minutes of play |
|---|---|---|---|---|---|---|
| ![Wolf Pup Egg](/imgs/items/wolf-pup-egg.png) | Wolf Pup Egg | Wolf Pup, Wolf, Werewolf | Damage | None | 1 | 60 |
| ![Bud Seed](/imgs/items/bud-seed.png) | Bud Seed | Bud, Bloom, Blossom | Healer | Poison | 1 | 60 |
| ![Practice Dummy Egg](/imgs/items/practice-dummy-egg.png) | Practice Dummy Egg | Practice Dummy, Target Dummy, Training Dummy | Tank | None | 1 | 45 |
| ![Pupper Egg](/imgs/items/pupper-egg.png) | Pupper Egg | Pupper, Doggo, Woofer | Healer | None | 1 | 60 |
| ![Rat Egg](/imgs/items/rat-egg.png) | Rat Egg | Rat, Giant Rat, Rat King | Damage | Poison | 1 | 45 |
| ![Kitten Egg](/imgs/items/kitten-egg.png) | Kitten Egg | Void Kitten, Orange Cat, Snow Cat | Gatherer | None | 1 | 60 |
| ![Chick Egg](/imgs/items/chick-egg.png) | Chick Egg | Chick, Hen, Rooster | Gatherer | None | 1 | 30 |
| ![Goose Egg](/imgs/items/goose-egg.png) | Goose Egg | Gosling, Goose, Horrible Goose | Damage | None | 5 | 75 |
| ![Sun Blossom Seed](/imgs/items/sun-blossom-seed.png) | Sun Blossom Seed | Sun Blossom, Sunflower Fairy, Sunflora Pixie | Support | Fire | 10 | 90 |
| ![Lamb Egg](/imgs/items/lamb-egg.png) | Lamb Egg | Lamb, Woolly Sheep, Thunderfleece | Healer | Lightning | 10 | 90 |
| ![Piglet Egg](/imgs/items/piglet-egg.png) | Piglet Egg | Piglet, Truffle Pig, Truffle Baron | Gatherer | None | 10 | 90 |
| ![Boar Egg](/imgs/items/boar-egg.png) | Boar Egg | Squeaker, Wild Boar, Tusk Lord | Tank | None | 15 | 90 |
| ![Shell Egg](/imgs/items/shell-egg.png) | Shell Egg | Shell, Spike, Hermit King | Tank | Ice | 20 | 120 |
| ![Capybara Egg](/imgs/items/capybara-egg.png) | Capybara Egg | Capybara Pup, Capybara, Onsen Master | Healer | Ice | 20 | 120 |
| ![Penguin Egg](/imgs/items/penguin-egg.png) | Penguin Egg | Penguin Chick, Penguin, Emperor Penguin | Support | Ice | 20 | 120 |
| ![Panda Egg](/imgs/items/panda-egg.png) | Panda Egg | Panda Cub, Panda, Bamboo Baron | Tank | None | 25 | 120 |
| ![Parrot Egg](/imgs/items/parrot-egg.png) | Parrot Egg | Parrot Chick, Parrot, First Mate | Damage | None | 30 | 120 |
| ![Spider Egg](/imgs/items/spider-egg.png) | Spider Egg | Spiderling, Weaver, Silk Matron | Support | Poison | 35 | 120 |
| ![Snakelet Egg](/imgs/items/snakelet-egg.png) | Snakelet Egg | Snakelet, Snake, Snake Naga | Damage | Poison | 40 | 150 |
| ![Storm Eagle Egg](/imgs/items/storm-eagle-egg.png) | Storm Eagle Egg | Storm Eaglet, Storm Eagle, Thunderbird | Damage | Lightning | 40 | 150 |
| ![Reindeer Egg](/imgs/items/reindeer-egg.png) | Reindeer Egg | Reindeer Calf, Donner, Blitzen | Support | Lightning | 45 | 150 |
| ![Tiger Egg](/imgs/items/tiger-egg.png) | Tiger Egg | Tiger Cub, Tiger, Tyger Burning Bright | Damage | Fire | 50 | 180 |
| ![Bomb Egg](/imgs/items/bomb-egg.png) | Bomb Egg | Bomb, Snow Bomb, Poison Bomb | Damage | Fire | 60 | 180 |
| ![Pony Egg](/imgs/items/pony-egg.png) | Pony Egg | Pony, Warhorse, Nightmare | Tank | Fire | 60 | 180 |
| ![Lion Egg](/imgs/items/lion-egg.png) | Lion Egg | Lion Cub, Lioness, Pride King | Support | None | 75 | 210 |
| ![Dragon Spark Egg](/imgs/items/dragon-spark-egg.png) | Dragon Spark Egg | Dragon Spark, Dragon Fire, Dragon Inferno | Damage | Fire | 100 | 240 |

Each kind has its own places: parrots come from the pirates and the regatta, rats and sheep from Ravebridge, penguins from the tower's first floor boss on. The [pets page](/pets) lists the places for every egg.

## Pet items that wake

Every pet item can fight once woken with `!pets wake`: the raven, the orb pets, the cats, the Halloween pets, the Monkey Pet from the banana island and the rest. A woken pet keeps the item's look, has a role and element of its own, and grows a little at each stage instead of changing its look. It only comes out while you still have the pet item. `!pets about <kind>` tells you what a pet item wakes into.

Two festival pet items have looks of their own for each stage: the Gingerbread Man grows into the Gingerbread Knight and the Gingerbread King, and the Frostwing into the Frostwing Drake and the Winter Wyrm. See [[Winter festival#Festival pets|Festival pets]].

## Rarity

Most pets are Common. A few are rarer and stronger than other pets of their level: **Epic** pets by 8% and **Legendary** pets by 15%, also when the tower or a gate syncs levels down. The [pets page](/pets) and your stable show the rarity with a purple (Epic) or gold (Legendary) mark.

| Pet | Rarity | Role | Element | Its own skill |
|---|---|---|---|---|
| Gingerbread Man | Epic | Healer | Fire | **Fresh Batch**: every 10 seconds it heals the most hurt ally at once and a little more over 6 seconds (in place of Lick Wounds) |
| Frostwing | Legendary | Damage | Ice | **Winter's Breath**: every 14 seconds a cone of ice that slows the attacks of what it hits for 5 seconds (less on bosses) |

Both are sold for Christmas Tokens during the [[Winter festival]].

## The Rookery

The Rookery is a clan skill that goes with battle pets. Clans of level 20 and up have it. Nobody has to do anything for it: it grows from the time the clan's members have a battle pet out. Many members out at once count for a bit less each, and each level takes longer than the last.

| Rookery gives | At level 999 |
|---|---|
| More experience for members' pets (0.05% a level) | up to 50% |
| Eggs hatch faster | up to 25% |
| Fewer gems to evolve | up to 40% |
| More stable places | one at level 100, another at 300 |

A clan's page on the website shows its Rookery level. See [[Clans]].

## Beastmaster tree and gear

[[Taming]] has a skill tree of its own, **Beastmaster**: points in your pet instead of in yourself. Stronger and tougher pets that get back up sooner, commands your character uses by itself (Sic 'Em, Mend Pet, Call of the Wild), one more skill slot, and at the last tier level ({{value:skilltrees.tiers}}) an ending such as **Pack Leader**, a packmate that fights beside your pet. `!tree beastmaster` lists it. See [[Skill trees]].

The **Beastmaster** gear line (furs and hides, from Fledgling at level 1 to Wyrmkin at 900) makes your pet hit and heal harder, gives it more health, gets it back up sooner, helps a gatherer pet find more and makes taming likelier. `!equip beastmaster` puts on your best set. The pet view of your character's details window in the game shows the "Power from you" it gives.

See also: [[Taming]], [[Pets]], [[Gems]], [[Skill trees]], [[Clans]], [the pets page](/pets), [the combat guide](/combat).
