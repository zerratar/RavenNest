---
title: Islands
date: 2026-12-13T18:00:00Z
summary: v0.9.8.4a: ferry boosts stack up to two hours and last through a restart. Before that, v0.9.8: gate portals and breaks on the islands (havoc, spreading, the village's bonus), no sailing from inside the tower or a gate, the hot spring spirit on Kyo, the auto rest cost from the game's data
categories: Ravenfall
---
The world of Ravenfall is a ring of islands in one sea.

Seven of them are training islands with a level range: Home, Away, Ironhill, Kyo, Heim, Atria and Eldara. Three more can be reached in other ways: [[Mangrove]] (the banana island, once your stream has opened it), [[Ravebridge]] (an event island the streamer opens) and the islet at the foot of [[The Tower]]. The War island can be seen but not sailed to; it is used for wars between streams.

`!sail`
`!train sailing`
:   Sail without a destination. You will keep sailing the seven seas until you feel content and disembark. Sailing level increases boat speed.

`!disembark`
:   Feeling seasick? Disembark at the closest island. This will stop your character from sailing as soon as they reach a dock.

`!travel <destination>`
`!sail <destination>`
:   Sails to the island: [Home](/wiki/Islands#home), [Away](/wiki/Islands#away), [Ironhill](/wiki/Islands#ironhill), [Kyo](/wiki/Islands#kyo), [Heim](/wiki/Islands#heim), [Atria](/wiki/Islands#atria), [Eldara](/wiki/Islands#eldara), [Mangrove](/wiki/Islands#mangrove) (once the stream has opened it) or Tower (the islet at the foot of [[The Tower]]). With your own boat equipped you sail straight there instead of taking the ferry (see [[Boats]]).

`!sail <username> [destination]`
:   Forces the specified player to train sailing, or travel to the specified destination. This command is exclusive to broadcasters and channel moderators.

`!ferry`
:   States the ferry's next destination, how many players are on board, who is in the captain seat and the current status of the ferry boost.

`!ferry boost`
`!use ferry scroll`
:   Uses a ferry boost scroll, and the ferry moves faster for a while. Another scroll while the boost runs adds 75% of a scroll's time, up to two hours, and the boost lasts through a game restart.

`!teleport <destination>`
:   Consume a Tome of Teleportation or Tome of the specified island and instantly arrive at the specified island.

**Note**: Skills stop leveling once you are past the highest level of the island you are on, so be sure to `!sail` to the right island once you reach the next one's level.

## Level requirements

Each island has a level you need before you can train there, and a highest level it teaches. For gathering and crafting skills you only need the level in the skill you are training. For combat, both your combat level and the combat skill you train need to reach the island's level. Healing is the exception: a healer whose Healing level is high enough for an island heals there even when their combat level is not. [Enchanted](/wiki/Enchanting) equipment does not count towards the requirements.

| Island | Train from level | Full exp up to about* | Exp stops at |
|---|---|---|---|
| **Home** | 1 | 55 for combat | 60 for combat, 99 for other skills |
| **Away** | 50 | 125 | 150 |
| **Ironhill** | 100 | 250 | 300 |
| **Kyo** | 200 | 350 | 400 |
| **Heim** | 300 | 600 | 700 |
| **Atria** | 500 | 800 | 900 |
| **Eldara** | 700 | 999 | never (999 is the highest level) |

\*You get the full exp on an island until you are halfway between the next island's level and the level after that. From there the exp drops steadily until it reaches nothing at the island's last level. Combat and gathering skills work this way; crafting, cooking and alchemy may keep the full exp a little longer.

Some players find it hard to start fighting on a new island: the enemies may be too strong for the level you start at, fewer players fight there, or your gear is a lower tier than your levels. The table shows how long you can stay before you start losing exp. For non-combat skills it is always best to move on to the right island, since nothing there slows you down.

[[Mangrove]] and [[Ravebridge]] are open to every level and give everyone the full exp. Mangrove gives 10% on top.

## Resting

You can rest in the onsen on Kyo, Heim, Atria and Eldara, and by the campfire in the towns of [[The Tower]] (`!tower rest`). Resting has no level requirement.

For every second you spend resting you earn 2 seconds of rested time, up to 2 hours. While you have rested time, all the exp you gain is doubled. Rested time runs down one second per second while you are not resting.

`!rest`
`!onsen`
:   Starts resting in the onsen of the island you are on.
:   On another island: *Resting areas are available on Kyo, Heim, Atria and Eldara only. You're currently on [island].*

`!rested`
:   Shows how much rested time you have.

`!rest leave`
`!onsen leave`
:   Your character leaves the onsen and goes back to the skill it trained before. A new `!train` command or `!sail` also gets you out of the onsen.

`!auto rest [start] [stop]`
:   Rests by itself: when your rested time is down to `start` minutes (0 if you leave it out), your character goes to the onsen and rests until it has `stop` minutes (120 if you leave it out). With one number, that number is `stop`. It only works on an island with an onsen, and costs {{value:autorest.cost}} while you rest this way.

`!auto rest status`
:   Says whether auto rest is on and when you will rest next.

`!auto rest off`
:   Turns auto rest off.

## Home

![The island of Home](/imgs/islands/home.jpg "thumb")
This is the starting island for all new players. Level requirement is 1.

Gathering and crafting skills can be trained here up to level 99. Combat exp on Home starts to drop after level 55 and stops at 60, so fighters move on to Away by then.

Home also has the arena (see `!arena` on the [[Ravenfall]] page).

### Village

It is also where the `!village` is located. The streamer builds the village, and its houses grant leveling bonuses to skills. Players assigned to a house increase the village bonus based on their level in the skill being boosted. `!village <skill>` will automatically assign the highest level players in the skill being boosted. See [[Village]].

A list of active village boosts can be found at https://www.ravenfall.stream/towns

## Away

![The island of Away](/imgs/islands/away.jpg "thumb")

This is the 2nd location for players. Level requirement to train here is level 50.

Skills can be trained here up to level 150, at the full rate up to about 125.

The shipwright who builds [[Boats]] lives on Away.

## Ironhill

![The island of Ironhill](/imgs/islands/ironhill.jpg "thumb")

This is the 3rd location for players. Level requirement to train here is level 100.

Skills can be trained here up to level 300, at the full rate up to about 250.

Ironhill is an iron mountain with a dwarf hold and its forge-master, the runestone's cave, scorched dragon country with glowing lava cracks, and a red dragon asleep on the summit.

## Kyo

![The island of Kyo](/imgs/islands/kyo.jpg "thumb")

This is the 4th location for players. Level requirement to train here is level 200.

Skills can be trained here up to level 400, at the full rate up to about 350.

This is one of the 4 islands that has an onsen for resting.

Woodcutters who wash their axe in Kyo's hot spring may meet the spirit who lives in it: the quest chain The honest woodcutter (`!quest begin honest`, see [[Quests]]).

## Heim

![The island of Heim](/imgs/islands/heim.jpg "thumb")

This is the 5th location for players. Level requirement here is 300.

Skills can be trained here up to level 700, at the full rate up to about 600. It snows on Heim instead of raining.

This is one of the 4 islands that has an onsen for resting.

## Atria

![The island of Atria](/imgs/islands/atria.jpg "thumb")

This is the 6th location for players. Level requirement here is 500.

Skills can be trained here up to level 900, at the full rate up to about 800.

This is one of the 4 islands that has an onsen for resting.

## Eldara

![The island of Eldara](/imgs/islands/eldara.jpg "thumb")

This is the 7th and last training island. Level requirement here is 700.

All skills can be trained up to level 999 (max level) at the full rate.

This is one of the 4 islands that has an onsen for resting.

## Mangrove

The banana island lies north east of Home. A sign floats over it saying *insufficient bananas*: the monkeys let nobody ashore until the stream has finished the story that opens it. After that, sail there with `!sail mangrove`.

It is open to every level, and everyone gets the full island exp plus 10%. Mangoes grow only here. The island has its monkeys and their banana pile, pirate treasure to dig up, a regatta for [[Boats|own boats]] and a pirate raid. See [[Mangrove]].

## Ravebridge

An old castle town by a river, far to the west. It cannot be sailed to: it is an event island that the streamer opens, and viewers join it with `!ravebridge` (or `!rb`) while it is open and leave with `!ravebridge leave`. You keep training while you are there. It is open to every level. The streamer can play a hero on it by hand, and chat fights beside them. See [[Ravebridge]] and [[Hero mode]].

## The tower's islet

The tower stands far out in the sea south of Home on its own islet, and you can see it from every island. `!sail tower` takes the ferry to the pier at its foot (the ferry only turns in there when someone asks for it), and your own boat can dock there too.

There is nothing to train on the islet, but you keep earning exp as on your island. `!tower` from the plaza walks you in through the great gate. See [[The Tower]]. `!sail` and `!travel` are refused while you are inside the tower or a gate.

## Gates and breaks on the islands

A [gate](/wiki/Dungeons) opens as a portal on one of the islands, in its tower floor's color (red for a red gate), bigger the higher its rank, with a beam of light arching to its floor on the tower. When a gate breaks, or a [raid](/wiki/Raids) comes, the portal turns red and a guardian and its horde stand in front of it. While a break stands, its monsters go for anyone on that island, the village loses its experience bonus, and after ten minutes a second horde breaks out on another island. Breaks never come out on [[Ravebridge]] or an island the stream has not opened. While everyone in the stream is in the tower, a break does no havoc.

See also: [[Ravenfall]], [[Boats]], [[The Tower]]
