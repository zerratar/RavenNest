---
title: Dungeons
date: 2026-12-02T14:22:00Z
summary: Brought up to v0.9.7: how often dungeons open, heroic dungeons, how the monsters and boss follow the group, auto join prices, patron perks and the daily limit, combat skill choice, rewards from the item table (Black and Elder Black gear, rings, pets, seasonal tokens, the fortress finds), Legendary weapons, eggs, Substitution, the village's coins, scrolls, the tower and Ravebridge
categories: Ravenfall
---
**Dungeons** open by themselves every now and then, somewhere between 25 minutes and two and a half hours apart. When one opens, the stream has a minute and a half to join before it starts. Everyone who joined fights through its rooms of monsters to the boss at the end, and if the boss falls, everyone who joined is rewarded. Anyone with a Dungeon Scroll can also start one. Winning a dungeon gives exp to the [Slayer](/wiki/Other_skills#slayer) skill.

## How a dungeon works

- You can only join a dungeon before it has begun. When it starts, everyone who joined is taken into it, and back to where they were when it is over.
- The dungeon's monsters and its boss are made from the levels and gear of the players who joined, so a dungeon is a fight for any group. With more than ten players the boss has more health.
- About two dungeons in five are **heroic**: their monsters are much stronger, the boss fight lasts about twice as long, and they have a better loot table (see [Rewards](#rewards)).
- Players who are knocked out during the dungeon are sent back to where they were training, but still receive the rewards if the dungeon is won.
- If you train a skill that is not a combat skill when the dungeon starts, you fight in the outfit of the combat skill you trained last, and go back to your own task after.
- A tank in front, a healer and everyone else dealing damage really works here: the boss hits whoever worries it most. See the [combat guide](/combat).

While you climb [[The Tower]], `!dungeon` lets you keep climbing until the dungeon starts; then you leave the tower for it, and `!tower` takes you back in after. Players on [[Ravebridge]] cannot join a dungeon until they leave it.

## Commands

`!dungeon`
`!dungeon join`
:   Joins the active dungeon, as long as it has not started yet. When the dungeon is over, you go back to where you were and to what you were training.

`!dungeon start`
`!use dungeon scroll`
:   Uses a Dungeon Scroll and opens a new dungeon for players to join. The player starting the dungeon automatically joins it. It cannot start while a raid or a war is going on.

`!dungeon stop`
:   Stops the dungeon and returns everyone to their [islands](/wiki/Islands). Only the streamer and channel moderators can do so.

`!dungeon auto status`
:   States whether you have automatic joining on, and how many dungeons are left.

`!dungeon auto on`
`!auto dungeon on`
:   Joins every dungeon by itself until you turn it off. See [Auto join](#auto-join) for what it costs.

`!dungeon auto off`
:   Turns automatic joining of dungeons off.

`!dungeon auto <count>`
`!auto dungeon <count>`
:   Joins that many dungeons by itself.

`!dungeon skill [skill]`
:   Sets the combat skill you train during dungeons (attack, defense, strength, all, ranged, magic or healing), or tells you which one you have set. Training goes back to your own skill after the dungeon. Using a `!train <skill>` command during a dungeon will reset the player's dungeon training to the specified skill.

`!dungeon skill clear`
`!dungeon skill reset`
:   Clears the skill set for dungeons. You will no longer change what skill you train during a dungeon, but will instead continue training the skill you trained on the island.

`!loot`
:   Lists the items recently obtained from [dungeons](/wiki/Dungeons) and [raids](/wiki/Raids). Joining another server clears the log.

## Auto join

Each dungeon joined automatically costs 5,000 coins (a raid costs 3,000). Coins belong to your account, so all your characters pay from the same coins. If you do not have enough coins, you are not joined.

Patrons get some dungeons auto joined free every day (UTC), and a discount on the rest:

| Patreon tier | Free dungeons a day | Free raids a day | Discount after |
|---|---|---|---|
| Mithril | 4 | 6 | 10% |
| Rune | 7 | 10 | 20% |
| Dragon | 10 | 15 | 30% |
| Abraxas | 14 | 20 | 40% |
| Phantom | 18 | 25 | 50% |

`!auto limit <coins>`
:   Caps what auto join may spend in a day for all your characters together, for example `!auto limit 50k`. Past it, paid auto joins stop until midnight UTC. You can also set it on the website's dashboard, which shows what auto join cost you today and this week.

`!auto limit`
:   Shows what auto join spent today and your limit.

`!auto limit off`
:   Removes the limit.

Auto join never pulls a player out of the tower, Ravebridge, a war, a duel or a running arena, and does not charge them for it.

## Rewards

Everyone who joined gets the dungeon's rewards when the boss falls:

- **Slayer exp**, and some exp in the skill you are training.
- **An item** from the dungeon's loot table, nearly always. Loot luck from the [[Skill trees]] (Treasure Hunter, Legend of the Hunt, Fortune's Favorite) gives a chance of a second one.
- Now and then a **battle pet egg** (see [[Battle pets]]).
- In October and December, a chance of a [seasonal token](/wiki/Seasonal_Tokens) instead of the item.
- The boss of a heroic dungeon may drop one of the [[Weapons#Legendary weapons|Legendary weapons]] for a player who has earned the right to find one, and very rarely gear or a gem with Substitution, which lets its wearer escape a boss's big telegraphed attacks.

The streamer's [[Village]] earns coins for every dungeon won, too.

Which item you get is drawn from the table, and gear you do not have the levels for is less likely. Some items need a Slayer level before they can drop for you.

### Every dungeon (and raids)

- [Resources](/wiki/Resources): Bronze, Iron, Steel, Mithril and Adamantite Bars, herbs (Chamomile, Cinnamon, Elderflower, Lavender, Sugar, Valerian) and cooking ingredients (Apple, Carrots, Coriander, Garlic, Milk, Onion, Paprika, Turmeric).
- Black tier weapons and armor (below).
- Rings: Archers Ring and Mages Ring I and II, and III from Slayer level 30.
- Scrolls: Dungeon Scroll, Raid Scroll, Exp Multiplier Scroll and Ferry Scroll.
- Teleport stones: Hearthstone, Iron Emblem, Kyo Crystal, Heim Rune, Atrias Feather, Eldaras Mark and Wanderers Gem.
- [Pets](/wiki/Pets): Bear, Wolf, Fox, Deer, Polar Bear, Raven, Octopus, Red Panda and Rajah, the Blue, Green and Red Orb pets, the cats (Cat, Black, Beige, Cream, Mix, Orange, Siamese and Raccoon Cat) and the raccoons (Raccoon, Baby Raccoon, Brown Raccoon).
- Halloween Tokens in October; Christmas Tokens and the Santa Hat in December.

**Black - level 20**

| Item | Armor | Vendor Price |
|---|---|---|
| ![Black Boots](/imgs/items/black-boots.png) Black Boots | 19 | 96 |
| ![Black Chest](/imgs/items/black-chest.png) Black Chest | 40 | 96 |
| ![Black Gloves](/imgs/items/black-gloves.png) Black Gloves | 16 | 96 |
| ![Black Helmet](/imgs/items/black-helmet.png) Black Helmet | 12 | 96 |
| ![Black Leggings](/imgs/items/black-leggings.png) Black Leggings | 21 | 96 |
| ![Black Shield](/imgs/items/black-shield.png) Black Shield | 21 | 96 |

The Black weapons are the Black Sword, Axe, Spear, Katana, 2H Sword, 2H Axe, Bow and Staff.

### Heroic dungeons only

Heroic dungeons can drop everything above, and also:

- Bars: Dragon, Abraxas, Phantom, Lionite, Ethereum, Ancient and Atlarus Bars.
- Rare herbs and ingredients: Goldenrod, Wormwood, Skullcap, Lemon Balm, Cacao and Truffle, and the sea fish Raw Puffer Fish, Raw Octopus, Raw Manta Ray and Raw Kraken.
- Realmstone and the Magic Raccoon pet.
- From Slayer level 60: Archers Ring IV and Mages Ring IV.
- From Slayer level 100: the Elder Black gear (below), Owls Eye Ring, Ring Of The Celestial, Warriors Might Ring, Archmages Pendant, Knights Emblem and Windcallers Amulet.
- The dark fortress's rare finds: the Skullcrusher (Slayer level 30), the Gravebloom Warhammer (Slayer level 65) and the Sunstaff of the Inquisitor (Slayer level 70), and the cosmetic Thorn Crown and Grinning Skull.

**Elder Black - level 600**

| Item | Armor | Vendor Price |
|---|---|---|
| ![Elder Black Boots](/imgs/items/elder-black-boots.png) Elder Black Boots | 224 | 3,400 |
| ![Elder Black Chest](/imgs/items/elder-black-chest.png) Elder Black Chest | 351 | 3,400 |
| ![Elder Black Gloves](/imgs/items/elder-black-gloves.png) Elder Black Gloves | 253 | 3,400 |
| ![Elder Black Helmet](/imgs/items/elder-black-helmet.png) Elder Black Helmet | 320 | 3,400 |
| ![Elder Black Leggings](/imgs/items/elder-black-leggings.png) Elder Black Leggings | 305 | 3,400 |
| ![Elder Black Shield](/imgs/items/elder-black-shield.png) Elder Black Shield | 305 | 3,400 |

The Elder Black weapons are the Elder Black Sword, Axe, Spear, Katana, 2H Sword, 2H Axe, Bow and Staff.

The [items page](/items) shows where every item comes from.

## Trivia

There used to be beginner friendly dungeons called Luna's Tickle Basement. Rewards for completion included [equipment](/wiki/Category:Equipment) ranging from Black to Rune.

See also: [[Raids]], [[The Tower]], [[Other skills#Slayer|Slayer]]
