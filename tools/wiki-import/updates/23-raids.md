---
title: Raids
date: 2026-12-02T14:23:00Z
summary: Brought up to v0.9.7: how often raid bosses come, how their strength follows the stream's raiders, elements, the time limit, who is rewarded and with what, auto join prices, patron perks and the daily limit, combat skill choice, Legendary weapons, eggs, Substitution, the village's coins, the tower and Ravebridge
categories: Ravenfall
---
**Raid** bosses appear on one of the [islands](/wiki/Islands) every now and then, somewhere between 25 minutes and a little over two hours apart. Raids can also be started by anyone with a Raid Scroll. Chat is told the boss's level and, when it has one, the element it strikes with. Players who join are taken to the boss's island, fight it together, and go back to where they were when the raid is over. Winning a raid gives exp to the [Slayer](/wiki/Other_skills#slayer) skill.

## How a raid works

- You can join a raid as long as the boss has more than 10% of its health left.
- The boss's levels and gear follow the players who joined the stream's last five raids (before the first raids, the stream's players), so it is a fight for the stream it appears on. Its health grows with the number of raiders it expects, and a raid takes about 3 to 6 minutes whatever the size of the stream.
- A raid has a time limit that grows with the boss's level, from a minute and a half up to 15 minutes. If the boss still stands when it runs out, the raid is lost and nobody is rewarded.
- The boss hits whoever worries it most, so a tank in front and a healer keeping everyone up really help. Clicking the boss shows what it is weak to and what it resists. See the [combat guide](/combat).
- If you train a skill that is not a combat skill when you join, you fight in the outfit of the combat skill you trained last, and go back to your own task after.
- Raid bosses appear on any island the stream can reach, but never on [[Ravebridge]], and only on [[Mangrove]] once the stream has opened it.

`!raid join` from inside [[The Tower]] takes you out of the tower and into the raid at once; `!tower` takes you back in after. Players on Ravebridge cannot join a raid until they leave it.

## Commands

`!raid`
`!raid join`
:   Joins the active raid, while the boss has more than 10% of its health left. When the raid is over, you go back to where you were and to what you were training.

`!raid start`
`!use raid scroll`
:   Uses a Raid Scroll and starts a new raid for players to join. The player starting the raid automatically joins the raid.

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
:   Sets the combat skill you train during raids (attack, defense, strength, all, ranged, magic or healing), or tells you which one you have set. Training will switch back after the raid is over. Using a `!train <skill>` command during a raid will reset the player's raid training to the specified skill.

`!raid skill clear`
`!raid skill reset`
:   Clears the skill set for raids. You will no longer change what skill you train during a raid, but will instead continue training the skill you trained on the island.

`!raid <streamer>`
:   The streamer can raid another stream that runs Ravenfall, taking their players along. See [[Streamer Controls]].

`!loot`
:   Lists the items recently obtained from [dungeons](/wiki/Dungeons) and [raids](/wiki/Raids). Joining another server clears the log.

## Auto join

Each raid joined automatically costs 3,000 coins (a dungeon costs 5,000). Coins belong to your account, so all your characters pay from the same coins. If you do not have enough coins, you are not joined.

Patrons get some raids auto joined free every day (UTC), and a discount on the rest:

| Patreon tier | Free raids a day | Free dungeons a day | Discount after |
|---|---|---|---|
| Mithril | 6 | 4 | 10% |
| Rune | 10 | 7 | 20% |
| Dragon | 15 | 10 | 30% |
| Abraxas | 20 | 14 | 40% |
| Phantom | 25 | 18 | 50% |

`!auto limit <coins>`
:   Caps what auto join may spend in a day for all your characters together, for example `!auto limit 50k`. Past it, paid auto joins stop until midnight UTC. You can also set it on the website's dashboard, which shows what auto join cost you today and this week.

`!auto limit`
:   Shows what auto join spent today and your limit.

`!auto limit off`
:   Removes the limit.

Auto join never pulls a player out of the tower, Ravebridge, a war, a duel or a running arena, and does not charge them for it.

## Rewards

When the boss falls, every player who was in the raid for at least a fifth of it is rewarded, and the longer you were in it, the more exp you get:

- **Slayer exp**, and exp in the skill you are training (Sailing if you were sailing without a destination).
- A 50% chance of **an item** from the raid loot table. Loot luck from the [[Skill trees]] (Treasure Hunter, Legend of the Hunt, Fortune's Favorite) gives a chance of more.
- Now and then a **battle pet egg** (see [[Battle pets]]).
- In October and December, a chance of a [seasonal token](/wiki/Seasonal_Tokens) instead of the item.
- A raid boss may drop one of the [[Weapons#Legendary weapons|Legendary weapons]] for a player who has earned the right to find one, and very rarely gear or a gem with Substitution, which lets its wearer escape a boss's big telegraphed attacks.

The streamer's [[Village]] earns coins for every raid won, too.

The raid loot table is the same as the one every dungeon has (see [Dungeons](/wiki/Dungeons#rewards)): bars, herbs and cooking ingredients, Black tier weapons and armor, Archers and Mages Rings, scrolls, teleport stones and [pets](/wiki/Pets). Which item you get is drawn from the table, and gear you do not have the levels for is less likely. Some items need a Slayer level before they can drop for you.

**Black - level 20**

| Item | Armor | Vendor Price |
|---|---|---|
| ![Black Boots](/imgs/items/black-boots.png) Black Boots | 19 | 96 |
| ![Black Chest](/imgs/items/black-chest.png) Black Chest | 40 | 96 |
| ![Black Gloves](/imgs/items/black-gloves.png) Black Gloves | 16 | 96 |
| ![Black Helmet](/imgs/items/black-helmet.png) Black Helmet | 12 | 96 |
| ![Black Leggings](/imgs/items/black-leggings.png) Black Leggings | 21 | 96 |
| ![Black Shield](/imgs/items/black-shield.png) Black Shield | 21 | 96 |

See also: [[Dungeons]], [[The Tower]], [[Other skills#Slayer|Slayer]]
