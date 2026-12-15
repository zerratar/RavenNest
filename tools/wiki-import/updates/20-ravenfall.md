---
title: Ravenfall
date: 2026-12-15T22:00:00Z
summary: v0.9.8.5a: the seventh tower floor. Before that, v0.9.8.4a: !equip daggers, !skin, stacking potions, food and ferry scrolls, !auto use, !tower rush and the tower going on by itself, the Christmas token shop at its new prices. v0.9.8: dungeons are gates and raids are breaks, auto join priced by combat level (from the game's data), six tower floors and !auto tower, dual wielding and bonds, loyalty from bits and subs with any bot, the auto rest cost from the game's data
categories: Ravenfall
aliases: How to Play; How to play
---
*See also: [Streamer Setup Guide](/wiki/Streamer_Setup_Guide), [Streamer Controls](/wiki/Streamer_Controls), [How to play](/how-to-play) on the website*

**Ravenfall** is a semi-automatic game which you can play as passively or actively as you like. You can join a Twitch stream anywhere Ravenfall is being played and use your same character's saved stats and inventory. You can have up to 3 characters, which are independent and persistent. You can only use 1 character at a time in each Twitch stream, but you can move characters between streams. Coins belong to your account, so your characters share them.

Once you `!join` a Twitch stream with your character, the main ways of interacting with your character are through the [dashboard](https://www.ravenfall.stream/characters), or by sending [commands](/wiki/Commands) in the stream chat. The core gameplay involves choosing which [training](#training) tasks your character performs, which it will continue doing until you tell it otherwise, even when you stop watching. Different training tasks give you different stats and inventory items. Gathered resources can be used to craft [weapons](/wiki/Weapons) and [armor](/wiki/Armor).

Every now and then there are gates ([Dungeons](/wiki/Dungeons)) and breaks ([Raids](/wiki/Raids)) to join, which give extra items. Beyond training there is [[The Tower]] the whole stream climbs together, [[Quests]], [[Battle pets]], [[Skill trees]], your own [[Boats]], the streamer's [[Village]], and the islands [[Mangrove]] and [[Ravebridge]].

## Joining a Game

`!join [alias]`
:   Join the game with the specified character, or your first one. This is required before you can do anything in the game. `!join` and `!join 1` use your first character, `!join 2` uses your second character, and `!join 3` uses your third character. You can also set a custom alias for each one. You can only play with one character per stream, but each character can be used in different streams at the same time.

`!leave`
:   Leave the game. Joining a different stream automatically moves your character from its current stream, but it is always recommended that you leave a game before joining a new one. The game keeps every save until the server has confirmed it, so leaving does not lose your progress.

`!leave ravebridge`
`!leave onsen`
`!leave arena`
`!leave ferry`
:   Leaves only that place, not the game.

`!where`
`!island`
:   The game will tell you the current location of your character.

`!stuck`
`!unstuck`
:   Sends your character to the nearest dock. Moderators can add a player's name to send that player.

`!show [username]`
:   This is a streamer, moderator and subscriber command that shows a character on stream. There is a cooldown for subs. The sender's character will be shown if a name is not specified.

`!show islands`
:   Stream camera cycles through each island instead of each character. Island info is also shown. `!show players` switches back to showing individual characters on stream.

`!kick <player>`
:   Broadcaster and moderator exclusive command that kicks the specified player from the game.

`!kick afk`
:   Kicks inactive players from the game.

## Training

`!training`
:   Display which skill you are currently training.

### Combat skills

[Combat skills](/wiki/Combat_skills) are skills used when fighting enemies. Your character still fights on its own; what you decide is what it brings: gear, enchantments, elements and the skills in your [[Skill trees]]. The [combat guide](/combat) on the website explains how a fight works.

Attack, Defense, Strength, Ranged, Magic and Healing levels are needed to equip better [weapons](/wiki/Weapons) and [armor](/wiki/Armor). **Vitality** (the skill once called Health) cannot be trained by itself: it gets a third of the exp of all your combat training. Your health is 8 per Vitality level plus what your armor pieces add.

`!train all`
:   Trains all three melee skills at once: Attack, Defense and Strength. Your exp will be split evenly between all three skills.

`!train attack`
`!train atk`
:   Trains Attack. Attack decides how often your melee blows hit.

`!train defense`
`!train def`
:   Trains Defense. Defense makes enemy blows miss you more often. Your armor takes a share off every blow that does hit.

`!train strength`
`!train str`
:   Trains Strength. Strength increases your maximum melee damage.

`!train magic`
:   Trains Magic. Magic uses a staff to attack enemies at range. Your Magic level decides both how often you hit and how hard.

`!train ranged`
:   Trains Ranged. Ranged uses a bow to attack at range. Your Ranged level decides both how often you hit and how hard.

`!train healing`
:   Trains Healing. Healing is a support skill that restores health to nearby players, and staves greatly increase your healing. A healer with nobody to heal heals itself and keeps earning exp.

Enemies attack whoever worries them most: a tank in front, a healer keeping everyone up and the rest dealing the damage really works, most of all against bosses. Fighting a combat skill now and then also finds **Hide**, which is tanned into Leather for class gear.

### Resource skills

These training tasks are used for gathering [resources](/wiki/Resources).

`!train mining`
:   [Mining](/wiki/Mining) yields raw ore resources for [crafting](/wiki/Crafting), and now and then raw gems. The Mining level dictates which ores can be mined. Any ore can be gained from any of the mining locations as long as the character has the required level. Lower level ores will still be mined at higher levels.

`!mine [item name]`
:   Changes the character's training to Mining and prioritizes a specific ore to mine more of. Other ores will only be mined during the prioritized ore's cooldown time. If the item is above your level, you keep your current task.

`!train woodcutting`
:   [Woodcutting](/wiki/Woodcutting) yields raw Wood resources, which can be used for [Crafting](/wiki/Crafting).

`!chop [item name]`
:   Changes the character's training to woodcutting and targets a specific wood to gather more of.

`!train fishing`
:   [Fishing](/wiki/Fishing) yields Fish resources, which can be used for [Cooking](/wiki/Cooking). With your own boat you can also fish at sea (see [[Boats]]).

`!fish [item name]`
:   Changes the character's training to fishing and targets a specific fish to gather more of.

`!train farming`
:   [Farming](/wiki/Farming) yields different types of crop resources, which can be used for Cooking. Flax is woven into Linen for class gear.

`!farm [item name]`
:   Changes training to farming and targets a specific item to gather more of.

`!train gathering`
:   [Gathering](/wiki/Resources#gathering) yields different types of provisions (aka foraging), which can be used for Alchemy. Some of them can be used for Cooking.

`!gather [item name]`
:   Changes training to gathering and targets a specific item to gather more of.

### Production skills

`!train crafting`
:   Increasing your [Crafting](/wiki/Crafting) level will unlock items you can craft.

`!craft [item name] [amount]`
:   Changes training to crafting and crafts a specific item, which is added to your inventory. A full valid item name must be specified in order to be crafted, and only one will be crafted unless an amount is specified. If the name is not found, you are told what Crafting can make that is close to it.

`!train cooking`
:   Increasing [Cooking](/wiki/Cooking) level unlocks more food to cook.

`!cook [item name] [amount]`
`!prepare [item name] [amount]`
:   Changes training to cooking and cooks a specific item, which is added to your inventory. A full valid item name must be specified in order to be cooked, and only one item will be cooked unless an amount is specified.

`!train alchemy`
:   Increasing [Alchemy](/wiki/Alchemy) level will unlock items you can brew.

`!brew [item name] [amount]`
:   Changes training to alchemy and brews a specific item, which is added to your inventory. A full valid item name must be specified in order to be brewed, and only one will be brewed unless an amount is specified.
:   
Aliases

`!alchemise [item name]`

`!conjure [item name]`

### Other skills

- **Sailing** trains while you sail (`!sail`) and makes the ferry or your own boat faster.
- **Slayer** trains from winning raids and gates and beating tower bosses.
- **Taming** trains by itself while a battle pet is out. See [[Taming]] and [[Battle pets]].

See [Other skills](/wiki/Other_skills).

## Skill trees

Your levels give you skill points: your combat levels, Taming, and your gathering and crafting skills too. Spend them on passives and on active skills your character uses by itself in fights. See [[Skill trees]] and the [planner](/skill-trees) on the website.

`!tree [tree or skill]`
:   Shows your points and loadout, lists a tree, or explains a skill.

`!learn <skill>`
:   Learns a skill from a tree.

`!loadout`
:   Sets the active skills your character uses in fights.

`!respec`
:   Gives your points back. The first time is free, then it takes a Tome of Forgetting or coins.

## Stats

`!stats [skill]`
:   Display the current stats of just the specified skill, or all the stats of your character in the chat. Includes skill level, progress towards the next level and [enchantment](/wiki/Enchanting) bonuses. The stats are also available at https://www.ravenfall.stream/characters.

Valid skills: `Attack, Defense, Strength, Vitality, Magic, Ranged, Woodcutting, Fishing, Mining, Crafting, Cooking, Farming, Slayer, Sailing, Healing, Gathering, Alchemy, Taming`

`!stats <username>`
:   Display the current stats of the specified player's character in the chat.

`!inspect [username]`
:   Display a permalink to view someone else's character stats and inventory, or your own.

`!village [skill]`
`!town [skill]`
:   Checks the current exp boost granted by the village houses. The streamer and channel moderators can specify a skill to boost. See [[Village]].

`!multiplier`
:   Checks your current exp multiplier, including scroll boosts, Patreon tier rewards, village bonuses, and the rested multiplier.

`!equipment [category]`
`!eq [category]`
:   Lists the equipment stats from the specified gear currently on your character. All equipment stats will be listed if a type isn't specified. Valid types include shield, weapon, ranged, magic, armor, amulet, ring and pet.

`!stats <item name>`
:   Displays the stats of the specified item, including enchantment bonuses.

`!dps`
:   States how much damage is dealt and healed per second.
:   
Aliases

`!damage`

`!dmg`

`!online`
:   States how many players are in the game.

`!version`
:   Gives the version of Ravenfall that is currently running on a server.

`!villagers`
`!huts`
:   Generates a list of players assigned to the village houses along with their stats in the skill being boosted.

## Inventory

Your Inventory can be viewed in one of two ways:

- Using the `!inspect` command to get a permalink to your current character
- Logging into https://www.ravenfall.stream/characters and opening the Inventory tab. Logging in lets you see all 3 of your characters, which each has a separate Inventory. There you can also equip gear, socket gems, stash or sell several items at once.

You can also use `!inspect [name]` to see the Inventory of other players.

`!req <item name>`
:   Tells you the skill levels and Inventory Items an item requires, including how many of those items you have.
:   
:   Example:
`!req Mithril Spear`

*Mithril Spear requires level 63 Crafting and Glowbark Logs 42/2, Mithril Bar 42/4. To equip this item you require Level 30 Attack*

In this example, the "42" indicates the number of the item you have.

`!use <item>`
`!consume <item>`
:   Consumes the specified item and applies its effects. Another potion, dish or Ferry Scroll while its effect runs adds 75% of its time, up to two hours.

`!auto use <item> [count]`
:   Uses up to 50 of a potion, dish or scroll by itself: the next potion or dish when the last one runs out, a raid or dungeon scroll whenever nothing else is running. `!auto use stop` ends it. See [[Commands#Auto use|Auto use]].

`!usage <item>`
`!uses <item>`
:   Lists items that require the specified item in order to be [produced](#production-skills).

### Equipment

*Equipment must be equipped to use it.*

`!equip all`
:   Equips every slot with the best item from your inventory that you are able to equip. Gear made for the skill you are training wins over plain armor of its level.

`!equip <item name>`
:   Equips a specific item from your inventory, if you are able to equip it.

`!equip offhand <weapon>`
:   With Twin Blades learned in the Precision tree, puts a one-handed sword or axe in your off-hand instead of a shield. See [[Combat skills#Dual wielding|Dual wielding]]. Some named pieces wake an extra power when worn together: see [[Bonds]].

`!equip tank`
`!equip melee`
`!equip ranger`
`!equip mage`
`!equip healer`
:   Puts on your best class gear for that role. A gear line's name works too, such as `!equip rogue` or `!equip plate`. See [Armor](/wiki/Armor).

`!equip daggers`
:   Puts on your best pair of [daggers](/wiki/Weapons#daggers): lighter, faster blows than a sword, and less threat.

`!skin <look>`
`!skin off <slot>`
:   Puts a look, such as the Santa Coat from the [[Winter festival]], over what you wear in its slot, or takes it off again. `!skin` lists your looks.

`!unequip all`
:   Unequips all items currently equipped, moving them to your inventory.

`!unequip <item name>`
:   Unequips a specific item, moving it to your inventory.

`!toggle helmet`
`!toggle cape`
:   Hides your helmet or your cape, and shows it again.

### Outfits

What you wore the last time you trained a skill comes back when you train it again: your robes for Magic, your plate for Defense, whatever you like for Fishing, and the battle pet you had out with it. You do nothing for it. Join a raid, a gate or the tower while gathering and you fight in the outfit of the combat skill you trained last.

`!outfit`
:   Shows the outfit of what you train. `!outfit save` keeps what you wear now for it.

`!outfit pin`
`!outfit unpin`
:   Pinning stops better gear from replacing pieces of the outfit.

`!outfit <skill>`
:   Puts that skill's outfit on now.

`!outfit auto off`
`!outfit upgrade off`
:   Turns off changing outfits by themselves, or better gear going on by itself.

### Gems

Raw gems come from mining and gathering, and more from the tower, raids and dungeons. Your clan enchants them, and you socket them into gear for stats or an element. See [[Gems]].

`!gems`
:   Shows your gems.

`!socket`
`!unsocket`
:   Puts a gem into a piece of gear, or takes it out. A gem taken out usually crumbles: you are told the chance to keep it first, and add `confirm` to go ahead.

`!gems combine`
:   Turns three gems into a better one.

### Gifting

This allows you to give Inventory items to other users. [Tokens](/wiki/Seasonal_Tokens), Scrolls and [enchanted](/wiki/Enchanting) items can't be gifted.

`!gift <username> <item name> [amount]`
:   This will gift the item to the user. Only one will be sent unless an amount is specified. If the amount indicated is greater than the quantity of the item in your inventory, you will only gift the actual amount you possess.

`!gift <username> <equipment_tier> set [count]`
:   One of each [weapon](/wiki/Weapons) and [armor](/wiki/Armor) in your inventory belonging to the specified gear set will be gifted to the specified user, for example "abraxas armor set 5".

### Coins

Coins are earned mainly by selling inventory items to the [Vendor](/wiki/Vendor) for a set price, and from quests. Coins belong to your account, so all your characters share them. Coins are used to buy items from the [marketplace](/wiki/Marketplace) and from the vendor's shop on the website, to auto join [dungeons](/wiki/Dungeons) and [raids](/wiki/Raids), for auto rest, to skip the [enchanting](/wiki/Enchanting) cooldown, for a [skill tree](/wiki/Skill_trees) respec and on the tavern shelves.

`!value <item name>`
:   Checks the number of coins you will receive for selling the item to the vendor.

`!vendor <item name> [amount]`
:   Sells the specified number of items to the vendor. Only one will be sold unless an amount is specified.

`!coins`
:   This command checks the current amount of coins on your account.
:   
Aliases

`!res`

`!resources`

## Travel

You can travel between [Islands](/wiki/Islands), or sail with no set destination. If the captain seat is free, you will grab it and start dancing! Boat speed is determined by the captain's Sailing level. With your own [boat](/wiki/Boats) equipped you sail it yourself instead of taking the ferry.

`!sail`
`!train sailing`
:   Sail without a destination. You will keep sailing the seven seas until you feel content and disembark. Sailing level increases boat speed.

`!disembark`
:   Feeling seasick? Disembark at the closest island. This will stop your character from sailing as soon as they reach a dock.

`!travel <destination>`
`!sail <destination>`
:   The [Islands](/wiki/Islands) you can travel to are [Home](/wiki/Islands#home), [Away](/wiki/Islands#away), [Ironhill](/wiki/Islands#ironhill), [Kyo](/wiki/Islands#kyo), [Heim](/wiki/Islands#heim), [Atria](/wiki/Islands#atria), [Eldara](/wiki/Islands#eldara), [Mangrove](/wiki/Mangrove) once your stream has opened it, and Tower, the islet at the foot of [[The Tower]].

`!sail <username> [destination]`
:   Forces the specified player to train sailing, or travel to the specified destination. This command is exclusive to broadcasters and channel moderators.

`!ferry`
:   States the ferry's next destination, how many players are on board, who is in the captain seat and the current status of the ferry boost.

`!ferry boost`
`!use ferry scroll`
:   Uses a ferry boost scroll, and the ferry moves faster for a while.

`!teleport <destination>`
:   Consume a Tome of Teleportation or Tome of the specified island and instantly arrive at the specified island.

### Level Requirements

Each island has a level you need before you can train there, and exp starts to drop once you are well past it. For gathering and crafting skills you only need the level in the skill you are training. For combat, both your combat level and the skill you train need to reach it. [Enchanted](/wiki/Enchanting) equipment does not contribute to island level requirements. See [Islands](/wiki/Islands#level-requirements) for when the exp drops.

| Island | Train from level | Exp stops at |
|---|---|---|
| **Home** | 1 | 60 for combat, 99 for other skills |
| **Away** | 50 | 150 |
| **Ironhill** | 100 | 300 |
| **Kyo** | 200 | 400 |
| **Heim** | 300 | 700 |
| **Atria** | 500 | 900 |
| **Eldara** | 700 | 999 |

[[Mangrove]] and [[Ravebridge]] are open to every level.

## Resting

You can rest in the onsen on Kyo, Heim, Atria and Eldara, and by the campfire in the tower's towns, with no level requirement. For every 1 second you spend resting, you earn 2 seconds of rested time, up to 2 hours. While you are rested, all the exp you gain is doubled.

`!rest`
`!onsen`
:   Starts resting.
:   Message on another island: *Resting areas are available on Kyo, Heim, Atria and Eldara only. You're currently on [island].*

`!rested`
:   Shows your current resting status.

`!rest leave`
`!onsen leave`
:   Your character leaves the onsen and resumes training the most recently trained skill. A `!train` command or `!sail` also gets you out of the onsen.

`!auto rest [start] [stop]`
:   Rests by itself when your rested time is down to `start` minutes (0 if left out), until it has `stop` minutes (120 if left out). It costs {{value:autorest.cost}} while you rest this way. `!auto rest off` turns it off, `!auto rest status` shows it.

## Scrolls and loyalty

Scrolls are bought on the [loyalty page](https://ravenfall.stream/loyalty) with loyalty points, and Raid, Dungeon, Exp Multiplier and Ferry Scrolls also drop from raids and dungeons. You gain loyalty with a streamer by playing on their stream: 0.2 loyalty exp per second, 5 times as much for subscribers of that stream. Every loyalty level gives loyalty points, more the higher the level, and each level needs more exp than the last. Cheering bits, subscribing and gifting subs on a stream gives loyalty with that streamer too: a point per bit and 200 points per sub, with loyalty exp. This works with the Ravenfall bot and with a streamer's own bot.

`!exp [number]`
:   Uses that many exp scrolls (one if left out) on the exp multiplier, which counts for every stream at once. The first scroll starts it at 2x for 15 minutes; every scroll after that adds 1x and 5 more minutes. The maximum multiplier is 100x, and a streamer can set a lower limit for their stream.

`!scrolls`
:   Checks how many of each type of scroll your character currently has.

## Events

[Dungeons](/wiki/Dungeons) are **gates**: rifts from the floors of [[The Tower]] your stream has reached, ranked E to S, each with a goal and one of the floor's guardians at the end. [Raids](/wiki/Raids) are **breaks**: a guardian and a horde of its floor's monsters out on an island, going for anyone there, and a gate nobody goes into breaks too. They come by themselves now and then: a raid every 25 minutes to a little over 2 hours, a gate every 25 minutes to 2 and a half hours. Both can also be started by anyone with a raid or dungeon scroll. If you change the skill you are training during a raid or gate, you will revert back after the fight is over. See [Raids](/wiki/Raids) and [Dungeons](/wiki/Dungeons) for every command.

`!raid`
:   Joins the active [raid](/wiki/Raids), while its guardian has more than 10% of its health left.

`!dungeon`
:   Joins the [gate](/wiki/Dungeons) before it starts.

`!raid start`
`!dungeon start`
:   Uses a raid or dungeon scroll and starts one. With a number, such as `!raid start 50`, it puts that many scrolls on auto use, one whenever nothing else is running.

`!raid auto on`
`!dungeon auto on`
:   Joins every raid or gate by itself. A raid costs {{value:autojoin.raid}}, a gate {{value:autojoin.dungeon}}. Patrons get some free every day and a discount on the rest, and for Dragon patrons and up every auto join is free. `!raid auto off` and `!dungeon auto off` stop it.

`!auto limit <coins>`
:   Caps what auto join may spend in a day, for all your characters together. `!auto limit off` removes the cap, `!auto limit` shows what it spent.

`!loot`
:   Lists the items recently obtained from [dungeons](/wiki/Dungeons) and [raids](/wiki/Raids). Joining another server clears the log.

### The tower

`!tower`
:   Joins your stream's climb of [[The Tower]]: seven floors with parts, objectives that count by themselves, mini bosses and floor bosses that come back after a while, and a town on every floor. `!tower leave` takes you out again.

`!auto tower on`
:   Goes into the tower by itself whenever someone in the stream climbs. It is free.

`!tower rush`
:   Fights the stream's beaten tower bosses one after another, lowest first. `!tower rush 4` is floor 4, `!tower rush all` every one. See [[The Tower#Boss rush|Boss rush]].

`!tower wait`
:   The tower calls its bosses and climbs on by itself after a while; `!tower wait` asks for 5 more minutes.

### Quests

`!quest`
:   Shows your daily and weekly quests, or the step of the quest chain you are on. `!quest chains` lists the chains. See [[Quests]].

`!title`
`!achievements`
:   Picks the title on your name tag, and shows your achievements.

## Battle pets

A battle pet fights beside you, levels up, learns skills and evolves. Pick your first with `!pets starter fox` (damage), `bear` (tank) or `fawn` (healer), tame creatures you fight with `!tame`, and hatch eggs with `!pets hatch`. `!pets` shows yours. See [[Battle pets]] and [[Taming]].

`!pet <pet name>`
:   Picks your cosmetic [pet](/wiki/Pets), which shows whenever no battle pet is out.

## Fighting other players

*The options for PVP fighting are duels and arena.*

`!duel <player name>`
:   Sends a duel request to a player for a 1-on-1 fight. Great if you want to relieve some stress against someone else. If you already have an active request from that player, you can accept a duel with this command as well.

`!duel accept`
:   Accepts a pending duel request.

`!duel decline`
:   Rejects a pending duel request.

`!arena`
:   Join in the arena to fight a free-for-all type of PvP. Last person standing wins! You can only join the arena while on the home island. `!arena leave` leaves it before the fight starts.

## Tokens

Seasonal tokens drop from raids and dungeons during their season and can be redeemed for event pets and items. See [Seasonal Tokens](/wiki/Seasonal_Tokens).

`!redeem <item name>`
`!claim <item name>`
:   Redeems an item for your tokens. Most items can be redeemed at any time; there is no need to rush. The winter festival's looks, its two new pets and the Santa Hat are sold only during the festival.
:   The redeemables are displayed in the Tavern. Ask your favorite streamer to enter the Tavern and show you your options.
:   `!redeem` also buys from the streamer's shelves in the tavern.

`!token`
`!tokens`
:   Shows how many [Tokens](/wiki/Seasonal_Tokens) you have.

Halloween Tokens
:   Drop from raids and dungeons in October.

Christmas Tokens
:   Drop from raids and dungeons during the [[Winter festival]], December 1 to January 6, and come from its quests.
:   Available Christmas [Pets](/wiki/Pets) and token requirements: `White Cat - 20, Santa Octopus - 20, Santa Raccoon - 20, Santa Raven - 30, Magic Raccoon - 30, Red, Green and Purple Santa Metalon - 35, Black Santa Raven - 40, Magic Santa Raven - 40`. The Black Santa Hat costs 50. During the festival also the Gingerbread Man (80), the Frostwing (120), the Santa Hat (15) and the Santa and Elf looks and Christmas weapon looks.
