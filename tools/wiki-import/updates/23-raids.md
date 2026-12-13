---
title: Raids
date: 2026-12-13T18:00:00Z
summary: v0.9.8.4a: !raid start 50 and !auto use raid scroll queue scrolls. Before that, v0.9.8: raids are breaks (a gate's guardian and horde out on an island, havoc on everyone there, stages every five minutes, a second island after ten, gone after twenty, calm while the whole stream climbs, rewards like a gate of its rank, the Gate breaks setting for classic raids); auto join priced by combat level from the game's data; camera in the tower
categories: Ravenfall
aliases: Breaks; Break
---
**Raids** are **breaks**: a guardian from [[The Tower]] and a horde of its floor's monsters break out of a gate onto one of the [islands](/wiki/Islands). A break comes every now and then, somewhere between 25 minutes and a little over two hours apart, and when a gate nobody went into runs out of time to join (see [[Dungeons]]). Anyone with a Raid Scroll can also start one. Players who join with `!raid` are taken to the break's island, fight it together, and go back to where they were when it is over. Winning gives exp to the [Slayer](/wiki/Other_skills#slayer) skill.

Chat is told which guardian broke out, its level and the island.

## How a break works

![Osric, the Hollow King, broken out on Iceheim](/imgs/wiki/break.jpg "thumb")

- You can join a break as long as its guardian has more than 10% of its health left.
- A break comes out of its gate's **portal**, which turns red, with the guardian and its horde in front of it. A break from a raid opens a portal of its own. The portal closes when the break is over.
- Its rank and level are made for the stream's players, and capped by your stream's climb, as a gate's are (see [[Dungeons#Ranks|Ranks]]). You fight at the break's level: strong players count as a little above it, as in a gate.
- The raiders fight the horde first, then the guardian. The guardian's health grows as more raiders join.
- If you train a skill that is not a combat skill when you join, you fight in the outfit of the combat skill you trained last, and go back to your own task after.
- The guardian hits whoever worries it most, so a tank in front and a healer keeping everyone up really help. See the [combat guide](/combat).
- Breaks come out on islands the stream can reach, never on [[Ravebridge]] or an island the stream has not opened.

### Havoc

![A break's horde in the middle of a village](/imgs/wiki/break-village.jpg "thumb")

While a break stands, it causes havoc:

- Its monsters go for **anyone on that island**, not just the raiders, a couple on one player at most.
- The [[Village]] loses its experience bonus until the break is over.
- Every five minutes it **grows**: the guardian strikes harder and faster, and more monsters come out.
- After ten minutes it **spreads**: a second horde breaks out on another island.
- After twenty minutes it goes back through its gate, and the raid is lost: nobody is rewarded.

**Climbing together is never punished.** While everyone in the stream is in the tower, a break does no havoc: it does not grow and the village keeps its bonus.

### Classic raids

Settings > Game > World > **Gate breaks** turns breaks off. Raids are then the classic raids: a raid boss appears on an island, its strength follows the players who joined the stream's last raids, and its time limit grows with its level. A gate nobody goes into then just closes.

`!raid join` from inside [[The Tower]] takes you out of the tower and into the raid at once; `!tower` takes you back in after. Players on Ravebridge cannot join a raid until they leave it.

## Commands

`!raid`
`!raid join`
:   Joins the break, while its guardian has more than 10% of its health left. When the raid is over, you go back to where you were and to what you were training.

`!raid <word>`
:   When the streamer has turned on join codes (Settings > Game > World > Join with a code), the raid shows a word on stream and you join by typing it, such as `!raid apple`.

`!raid start`
`!use raid scroll`
:   Uses a Raid Scroll and starts a new raid for players to join. The player starting the raid joins it by themselves.

`!raid start <count>`
`!auto use raid scroll [count]`
:   Puts up to 50 Raid Scrolls on auto use: one is used whenever nothing else is running, for example `!raid start 50`. `!auto use stop` ends it. See [[Commands#Auto use|Auto use]].

`!raid stop`
:   Ends the raid and returns everyone to their [islands](/wiki/Islands). Only the streamer and channel moderators can do so.

`!raid auto status`
:   States whether you have automatic joining on, and how many raids are left.

`!raid auto on`
`!auto raid on`
:   Joins every raid by itself until you turn it off. See [Auto join](#auto-join) for what it costs.

`!raid auto off`
:   Turns automatic joining of raids off.

`!raid auto <count>`
`!auto raid <count>`
:   Joins that many raids by itself.

`!raid skill [skill]`
:   Sets the combat skill you train during raids (attack, defense, strength, all, ranged, magic or healing), or tells you which one you have set. Training switches back after the raid is over. Using a `!train <skill>` command during a raid resets the skill you train in it to the one you named.

`!raid skill clear`
`!raid skill reset`
:   Clears the skill set for raids. You no longer change what skill you train during a raid, and keep training the skill you trained on the island.

`!raid <streamer>`
:   The streamer can raid another stream that runs Ravenfall, taking their players along. See [[Streamer Controls]].

`!loot`
:   Lists the items recently obtained from [gates](/wiki/Dungeons) and raids. Joining another server clears the log.

## Auto join

Each raid joined automatically costs {{value:autojoin.raid}} (a gate costs {{value:autojoin.dungeon}}). Coins belong to your account, so all your characters pay from the same coins. If you do not have enough coins, you are not joined. `!auto limit` tells you your own prices.

{{table:autojoin}}

Patrons get some auto joins free every day (UTC) and a discount on the rest; Dragon, Abraxas and Phantom patrons are told that every auto join is free for them.

`!auto limit <coins>`
:   Caps what auto join may spend in a day for all your characters together, for example `!auto limit 50k`. Past it, paid auto joins stop until midnight UTC. You can also set it on the website's dashboard, which shows what auto join cost you today and this week.

`!auto limit`
:   Shows what auto join spent today, your limit and your own prices.

`!auto limit off`
:   Removes the limit.

Auto join never pulls a player out of the tower, Ravebridge, a war, a duel or a running arena, and does not charge them for it.

## Rewards

When the guardian falls, every player who was in the raid for at least a fifth of it is rewarded, and the longer you were in it, the more exp you get:

- **Slayer exp**, and exp in the skill you are training (Sailing if you were sailing without a destination).
- The rewards of a cleared gate of the break's rank: an item from the rank's loot table, now and then its floor's class gear, a chance of a battle pet egg and, in October and December, of a seasonal token. A red break has one more chest roll. See [[Dungeons#Rewards|Gate rewards]].
- The guardian of an S-rank break (or a red A-rank one) may drop one of the [[Weapons#Legendary weapons|Legendary weapons]] for a player who has earned the right to find one, and very rarely gear or a gem with Substitution.
- Its sigils count for your stream's climb, as a cleared gate's do (see [[Dungeons#Sigils for the climb|Sigils]]).

The streamer's [[Village]] earns coins for every raid won, too.

A classic raid (breaks turned off) rewards as raids always did: Slayer exp, a 50% chance of an item from the raid loot table (the table every gate has, see [[Dungeons#Rewards|Dungeons]]), a chance of an egg, and very rarely a Legendary or Substitution.

## The camera

A raid no longer takes the camera away from the tower. While the camera is in the tower, a raid gets a look of twenty seconds when it begins and the camera goes back up, with no look at all during a tower boss's countdown or fight or an open vote. When the tower camera takes turns with the world, the world's turn shows the raid, and going to the world with the tower camera key does too. See [[The Tower#For streamers|The Tower]].

See also: [[Dungeons]], [[The Tower]], [[Village]], [[Other skills#Slayer|Slayer]]
