---
title: Dungeons
date: 2026-12-13T18:00:00Z
summary: v0.9.8.4a: !dungeon start 50 and !auto use dungeon scroll queue scrolls; more Christmas Tokens. Before that, v0.9.8: dungeons are gates now (ranks E to S capped by the stream's climb, goals, red gates, level sync, portals, sigils for the climb, loot by rank, a gate nobody enters breaks); auto join priced by combat level from the game's data; Legendaries and Substitution from S-rank gates
categories: Ravenfall
aliases: Gates; Gate
---
**Dungeons** are **gates**: rifts from the floors of [[The Tower]] that your stream has reached. A gate looks like its floor, is full of that floor's monsters, and one of the floor's guardians your stream has already beaten waits at the end. Gates open by themselves every now and then, somewhere between 25 minutes and two and a half hours apart, and anyone with a Dungeon Scroll can open one. When one opens, the stream has a minute and a half to join before it starts. Everyone who joined goes in together, and if the guardian falls, everyone who joined is rewarded. Winning a gate gives exp to the [Slayer](/wiki/Other_skills#slayer) skill.

Chat is told what opened, for example "A C-rank gate to the Crypt has opened (floor 1)", with its goal, its guardian and the guardian's level. Join with `!dungeon` as before.

## How a gate works

![A gate on Iceheim, its beam reaching for the tower](/imgs/wiki/gate-portal.jpg "thumb")

- You can only join a gate before it has begun. When it starts, everyone who joined is taken into it, and back to where they were when it is over.
- A gate opens as a **portal** on one of the islands, in its floor's color (red for a red gate) and bigger the higher its rank, with a beam of light arching to its floor on the tower. The portal closes when the gate is over.
- Players who are knocked out in a gate are sent back to where they were training, but still receive the rewards if the gate is won. A red gate is different (see below).
- If you train a skill that is not a combat skill when the gate starts, you fight in the outfit of the combat skill you trained last, and go back to your own task after.
- A tank in front, a healer and everyone else dealing damage really works here: the guardian hits whoever worries it most. See the [combat guide](/combat).
- **Nobody goes in?** When a gate's time to join runs out and nobody has joined, it **breaks**: its guardian and a horde of its monsters come out onto an island as a raid. See [[Raids]]. With Settings > Game > World > Gate breaks turned off, a gate nobody goes into just closes.

While you climb [[The Tower]], `!dungeon` lets you keep climbing until the gate starts; then you leave the tower for it, and `!tower` takes you back in after. Players on [[Ravebridge]] cannot join a gate until they leave it.

### Ranks

Every gate has a **rank** by its level, the same for every stream:

| Rank | Gate level |
|---|---|
| E | under 50 |
| D | 50 to 99 |
| C | 100 to 199 |
| B | 200 to 349 |
| A | 350 to 599 |
| S | 600 and up |

The players who are around pick the rank: a gate is made for the stream's players, at their level. Your stream's climb in the tower caps it: a gate is never above the level of the part your stream is on. A stream on the first floor gets E and D gates, the second floor C and B, the third B and A, the fourth A, and S gates open partway up the fifth floor. Climb higher for better gates.

A gate's floor is one your stream has reached: the highest floor whose level fits the gate's level.

### Level sync

Strong players in a low gate count as a little above the gate's level inside it (at most a quarter above its monsters' level), as in the tower: skill levels and gear count only up to that. Its monsters are also pulled a quarter of the way toward a stronger group's level (never more than half again the rank's level), so a strong group in a low gate still has a fight, though an easy one.

### Goals

![A crowd in an A-rank gate to the Dungeons](/imgs/wiki/gate-inside.jpg "thumb")

Each gate has a **goal**, and most goals have something extra to earn:

- **Fight through** to the guardian, room by room on floors whose places have rooms.
- **Hold out** against waves of the floor's monsters, then the guardian: three waves for E to C gates, four for B and A, five for S.
- **A race**: reach and beat the guardian before the clock runs out (6 minutes in a place with rooms, 5 in an open one) for an extra reward.
- **A vault**: few monsters, chests to open along the way, and a small guardian. The more chests are opened, the more rewards.
- **An escort**: a villager from the floor's town is lost in the gate and walks out with you, and the monsters go for them. Bring them out alive for extra rewards.

The extra rewards are more rolls on the gate's chest: one for a beaten race clock, up to two for a vault's chests (one for half of them), two for an escort brought out alive.

### Red gates

![A red gate](/imgs/wiki/gate-red.jpg "thumb")

About one gate in twelve is a **red gate**. Nobody leaves until the guardian falls: knocked out players get back up inside. Its monsters are stronger (a tenth above a plain gate's level), and its loot is one step better, with one more chest roll. If the guardian still stands after 15 minutes, the gate closes empty.

### Sigils for the climb

Every fifth part of the tower, and each floor boss's part, asks for its floor's **sigils** before its guardian can be challenged: two on a fifth part, three on a floor boss's. Cleared gates bring them back by themselves, nobody hands anything in. A cleared gate brings one sigil, one more with three players or more, one more with eight or more, and one more from a red gate. Each floor has its own: Verdant Sigils on the first floor, Rime Sigils on the second, Storm Sigils on the third, Hollow Sigils on the fourth, Ember Sigils on the fifth and Moon Sigils on the sixth.

While the climb waits for sigils, gates open sooner: the next one comes within 10 to 20 minutes.

## Commands

`!dungeon`
`!dungeon join`
:   Joins the open gate, as long as it has not started yet. When the gate is over, you go back to where you were and to what you were training.

`!dungeon <word>`
:   When the streamer has turned on join codes (Settings > Game > World > Join with a code), the gate shows a word on stream and you join by typing it.

`!dungeon start`
`!use dungeon scroll`
:   Uses a Dungeon Scroll and opens a new gate for players to join. The player opening it joins it by themselves. It cannot start while a raid or a war is going on.

`!dungeon start <count>`
`!auto use dungeon scroll [count]`
:   Puts up to 50 Dungeon Scrolls on auto use: one is used whenever nothing else is running, for example `!dungeon start 50`. `!auto use stop` ends it. See [[Commands#Auto use|Auto use]].

`!dungeon stop`
:   Stops the gate and returns everyone to their [islands](/wiki/Islands). Only the streamer and channel moderators can do so.

`!dungeon auto status`
:   States whether you have automatic joining on, and how many gates are left.

`!dungeon auto on`
`!auto dungeon on`
:   Joins every gate by itself until you turn it off. See [Auto join](#auto-join) for what it costs.

`!dungeon auto off`
:   Turns automatic joining off.

`!dungeon auto <count>`
`!auto dungeon <count>`
:   Joins that many gates by itself.

`!dungeon skill [skill]`
:   Sets the combat skill you train during gates (attack, defense, strength, all, ranged, magic or healing), or tells you which one you have set. Training goes back to your own skill after the gate. Using a `!train <skill>` command during a gate resets the skill you train in it to the one you named.

`!dungeon skill clear`
`!dungeon skill reset`
:   Clears the skill set for gates. You no longer change what skill you train during a gate, and keep training the skill you trained on the island.

`!loot`
:   Lists the items recently obtained from gates and [raids](/wiki/Raids). Joining another server clears the log.

## Auto join

Each gate joined automatically costs {{value:autojoin.dungeon}} (a raid costs {{value:autojoin.raid}}). Coins belong to your account, so all your characters pay from the same coins. If you do not have enough coins, you are not joined. `!auto limit` tells you your own prices.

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

Everyone who joined gets the gate's rewards when the guardian falls:

- **Slayer exp**, and some exp in the skill you are training.
- **An item** from the gate's loot table, nearly always. Loot luck from the [[Skill trees]] (Treasure Hunter, Legend of the Hunt, Fortune's Favorite) and from [[Bonds|the Honest Edge]] gives a chance of a second one.
- Now and then the gate's floor's **class gear**, with its element's gem already in it (see [[Armor#Class gear|Class gear]]).
- More chest rolls for a red gate and for what the goal earned (see [Goals](#goals)).
- Now and then a **battle pet egg** (see [[Battle pets]]).
- In season (Halloween, and the [[Winter festival]] from December 1 to January 6), an 8% chance of a [seasonal token](/wiki/Seasonal_Tokens) instead of the item.
- The guardian of an S-rank gate (or a red A-rank gate) may drop one of the [[Weapons#Legendary weapons|Legendary weapons]] for a player who has earned the right to find one, and very rarely gear or a gem with Substitution, which lets its wearer escape a boss's big telegraphed attacks.
- The sigils it brings back count for your stream's climb (see [Sigils](#sigils-for-the-climb)).

The streamer's [[Village]] earns coins for every gate cleared, too.

### Loot by rank

The rank picks the loot table: E and D gates have the common table every dungeon had, C, B and A gates better tables, and S gates the best one, the table the old heroic dungeons had. A red gate's table is one step up (a red A-rank gate has the S table). A better table can drop everything a lower one can.

Which item you get is drawn from the table, and gear you do not have the levels for is less likely. Some items need a Slayer level before they can drop for you.

### Every gate (and raids)

- [Resources](/wiki/Resources): Bronze, Iron, Steel, Mithril and Adamantite Bars, herbs (Chamomile, Cinnamon, Elderflower, Lavender, Sugar, Valerian) and cooking ingredients (Apple, Carrots, Coriander, Garlic, Milk, Onion, Paprika, Turmeric).
- Black tier weapons and armor (below).
- Rings: Archers Ring and Mages Ring I and II, and III from Slayer level 30.
- Scrolls: Dungeon Scroll, Raid Scroll, Exp Multiplier Scroll and Ferry Scroll.
- Teleport stones: Hearthstone, Iron Emblem, Kyo Crystal, Heim Rune, Atrias Feather, Eldaras Mark and Wanderers Gem.
- [Pets](/wiki/Pets): Bear, Wolf, Fox, Deer, Polar Bear, Raven, Octopus, Red Panda and Rajah, the Blue, Green and Red Orb pets, the cats (Cat, Black, Beige, Cream, Mix, Orange, Siamese and Raccoon Cat) and the raccoons (Raccoon, Baby Raccoon, Brown Raccoon).
- Halloween Tokens in October; Christmas Tokens and the Santa Hat during the winter festival, December 1 to January 6.

{{items:type=armor|material=black}}

The Black weapons are the Black Sword, Axe, Spear, Katana, 2H Sword, 2H Axe, Bow and Staff.

### Higher ranks only

The higher ranks can drop everything above, and also these, each from the rank of its own table up (the rarest only from S-rank gates and red A-rank gates):

- Bars: Dragon, Abraxas, Phantom, Lionite, Ethereum, Ancient and Atlarus Bars.
- Rare herbs and ingredients: Goldenrod, Wormwood, Skullcap, Lemon Balm, Cacao and Truffle, and the sea fish Raw Puffer Fish, Raw Octopus, Raw Manta Ray and Raw Kraken.
- Realmstone and the Magic Raccoon pet.
- From Slayer level 60: Archers Ring IV and Mages Ring IV.
- From Slayer level 100: the Elder Black gear (below), Owls Eye Ring, Ring Of The Celestial, Warriors Might Ring, Archmages Pendant, Knights Emblem and Windcallers Amulet.
- The dark fortress's rare finds: from A-rank gates (and red B-rank gates) up the Skullcrusher (Slayer level 30) and the cosmetic Thorn Crown and Grinning Skull; from S-rank gates (and red A-rank gates) the Gravebloom Warhammer (Slayer level 65) and the Sunstaff of the Inquisitor (Slayer level 70).

{{items:type=armor|material=elder black}}

The Elder Black weapons are the Elder Black Sword, Axe, Spear, Katana, 2H Sword, 2H Axe, Bow and Staff.

The [items page](/items) shows where every item comes from.

## Trivia

Until gates came, dungeons were places of their own, and two in five were heroic, with stronger monsters and a better loot table.

There used to be beginner friendly dungeons called Luna's Tickle Basement. Rewards for completion included [equipment](/wiki/Category:Equipment) ranging from Black to Rune. Now and then a gate is still announced as a gate to Lunas Tickle Basement.

See also: [[Raids]], [[The Tower]], [[Bonds]], [[Other skills#Slayer|Slayer]]
