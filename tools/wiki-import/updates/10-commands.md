---
title: Commands
date: 2026-12-15T22:00:00Z
summary: v0.9.8.5a: !show tavern, shop and shelves for everyone, auto rest and auto use around resting. Before that, v0.9.8.4a: !skin and !skin off for looks, !equip daggers, !tower rush, !tower wait, !auto use, !raid start 50 and !dungeon start 50, potions, food and ferry scrolls that stack, !tower skill on the floors only. v0.9.8.3a: !snowball, !tower skill, !weather snow and blizzard in the winter festival, !redeem snowball. v0.9.8: gates and breaks behind !dungeon and !raid, auto join priced by combat level (from the game's data), !equip offhand, !tower scroll, !tower records, !auto tower, !quest answer yes or no, endings from the last tier level, !sail refused inside the tower or a gate
categories: Ravenfall
aliases: Cmds; Command list
---
**Commands** are specific words or phrases that influence things in Ravenfall. All commands begin with an exclamation point (`!`) followed by the command name and any variables for the command's function. If variables are not specified, then the default value will be used instead. Aliases do the same thing as the original command, but with a different name. Some commands can only be used by the streamer (broadcaster) or channel moderators; they say so below.

The website keeps a searchable list of every command at [ravenfall.stream/commands](/commands), and `!help` posts a link to it in chat.

`!<command name> <required> [optional]`
:   This is the structure of a typical command. Inequality signs ( `<>` ) denote required parameters. Brackets ( `[]` ) indicate optional variables, or number ranges.

`!help`
:   Posts a link to the full list of commands on the website.

`!ravenfall help`
:   Provides a link to the how-to-play guide.

`!ravenfall reload`
:   Reloads the game. Streamer and moderators only.

`!ravenfall update`
:   Installs a new version of the game if there is one. Streamer and moderators only.

`!version`
:   Gives the version of Ravenfall the streamer is running.

`!pubsub`
:   Tells whether channel point rewards work in this stream. They are turned off for now, because the Twitch service they used (PubSub) has been shut down.

`!upload state`
`!upload log`
:   Uploads the game state, or the game's log file, so the developers can look into a problem. Streamer and moderators only. `!upload` alone uploads the state.

## Joining a Game

`!join [character]`
:   Join the game with the specified character, or your first one. This is required before you can do anything in the game. `!join` and `!join 1` use your first character, `!join 2` uses your second character, and `!join 3` uses your third character. You can also set a custom alias for each one and join with that. You can only play with one character per stream, but each character can be used in a different stream at the same time.

`!leave`
:   Leave the game. Joining a different stream automatically moves your character from its current stream, but it is recommended that you leave a game before joining a new one.

`!leave ravebridge`
`!leave onsen`
`!leave arena`
`!leave ferry`
:   Leaves only that place and keeps you playing.

`!where [username]`
`!island [username]`
:   The game tells you which island your character (or another player's) is on, or where the ferry is taking them.

`!stuck`
`!unstuck`
:   Sends your character back to the spawn point of the island you are on, if it got stuck. Once every 30 seconds per character.

`!unstuck <username>`
`!unstuck all`
`!unstuck training`
:   Streamer and moderators only: unstucks that player, or everyone. `training` sets every idle player to `!train all`.

`!show`
:   Points the stream camera at your character.

`!show <island>`
:   Shows an island (home, away, ironhill, kyo, heim, atria, eldara). VIPs, moderators and the streamer only.

`!show tavern`
`!show shop`
`!show shelves`
:   For everyone: the camera visits the tavern, the items sold for streamer tokens, or the streamer's own shelves for 20 seconds, then goes back. Once a minute at most, and not while the streamer is using the camera.

`!show <username>`
`!show islands`
`!show players`
:   Moderators and the streamer only: shows that player, or moves the camera to the next island or the next player.

`!kick <player>`
:   Streamer and moderators only: kicks the specified player from the game.

`!kick afk`
:   Streamer and moderators only: kicks everyone marked as away, plus anyone standing idle with nothing to do. Players who are resting, raiding, in a dungeon, the arena, a duel or on the ferry stay.

## Appearance

*These commands can be used to change the look of your character. They do not affect gameplay at all.*

You can also go to the [Ravenfall website](https://www.ravenfall.stream/characters) to change the appearance of your characters in more detail.

`!toggle helmet`
:   Toggle the visibility of your helmet, if you have one. This does not affect the stats of the player and is only cosmetic.

`!toggle cape`
:   Hides your cape (your own or your clan's) and shows it again. Some class gear wears a cloak, pack or pelt on the back, which shows while the cape is hidden.

`!diaper`
:   Takes off all your armor, so your character runs around in their bare trousers. Use it again to put your armor back on.

`!big [username]`
:   Turns your character into a giant, three times their size, for a while. The streamer and moderators can name another player.

`!small [username]`
:   Shrinks your character to a tiny size for a short while. The streamer and moderators can name another player.

`!monster [username]`
:   Turns your character into a monster for five minutes. The streamer and moderators can name another player.

`!day`
:   Makes it daytime. Streamer and moderators only.

`!night`
:   Makes it nighttime. Streamer and moderators only.

`!weather`
:   Tells the current weather and what is coming.

`!weather <clear|fair|cloudy|overcast|rain|heavy rain|storm>`
:   Brings in that weather. Streamer and moderators only.

`!weather snow`
`!weather blizzard`
:   Brings in snow or a blizzard. Only during the [[Winter festival]] (December 1 to January 6). Streamer and moderators only.

`!snowball <name>`
`!use snowball <name>`
:   Throws one of your snowballs at another player on your island: a little lob, a puff of snow and a line in chat about who got it in the face. No damage and no experience. One throw a second each. Snowballs come 10 for one Christmas Token with `!redeem snowball` (see [[Seasonal Tokens]]).

`!skin`
:   Lists your looks. A look, such as the Santa Coat from the [[Winter festival]], changes how a piece of your gear looks and nothing else.

`!skin <look>`
`!equip <look>`
:   Puts a look over what you wear in its slot, for example `!skin santa coat`. The piece under it keeps its own stats, and the look stays on when you change that piece: upgrade your chest piece and the new one keeps the look.

`!skin off <slot>`
:   Takes the look off a slot: head, chest, legs, hands, feet, weapon, shield or amulet. For example `!skin off chest`.

### Pets

These are the cosmetic [pets](/wiki/Pets) that follow you around. For pets that fight, see [Battle pets](#battle-pets).

`!pet [pet name]`
:   Brings out a specified pet, or tells you which pet you have out. The word "pet" is optional: `!pet blue orb` works. The cosmetic pet shows whenever no battle pet is out.

`!equip <pet name>`
:   Also equips a pet from your inventory.

`!toggle pet`
:   Switches to the next pet you own.

## Skills

`!training`
:   Display which skill you are currently training.

`!train <skill> [level]`
`!task <skill> [level]`
:   Sets the skill your character trains. Add a level from 2 to 999 to stop gaining exp in that skill once you reach it, for example `!train fishing 300`.

### Combat skills

Skills used in [combat](/wiki/Combat_skills). Attack and Defense must be improved to equip better [weapons](/wiki/Weapons) and [armor](/wiki/Armor). Vitality (the skill once called Health) grows by itself from all your combat training and cannot be trained by itself: your health is 8 per Vitality level plus what your armor adds. Slayer is trained in raids, dungeons and the tower's boss fights. See [How combat works](/combat) on the website for the full rules.

`!train all`
:   Trains all three melee skills at once: attack, defense, and strength. Your exp will be split evenly between all three skills.

`!train attack`
`!train atk`
:   Trains attack. Attack is required for equipping better melee weapons, and it gives your melee blows their accuracy (their chance to hit).

`!train defense`
`!train def`
:   Trains defense. Defense is required for equipping better armor, and it gives you evasion against enemy blows.

`!train strength`
`!train str`
:   Trains strength. Strength raises your maximum melee hit.

`!train magic`
:   Trains magic. Magic uses a staff to attack enemies at range, and enables you to equip better staves. Magic gives its own accuracy and maximum hit, so it does not need Attack or Strength.

`!train ranged`
:   Trains ranged. Ranged uses a bow to attack at range, and allows you to equip better bows. Ranged gives its own accuracy and maximum hit, so it does not need Attack or Strength.

`!train healing`
:   Trains healing. Healing is a support skill that restores health to nearby players who need it. Staves greatly increase your healing. A healer with nobody to heal heals itself and keeps earning exp.

### Resource skills

Skills for obtaining [resources](/wiki/Resources)

`!train mining`
:   [Mining](/wiki/Mining) yields raw ore resources for [crafting](/wiki/Crafting). The Mining level dictates what ores can be mined. Raw gems are found while mining too (see [Gems](#gems-and-sockets)).

`!mine [ore]`
:   Changes the character's training to Mining. Name an ore (`!mine iron ore`) to mine only that one, or leave it out to mine anything your level allows. An ore above your level keeps your current task.

`!train woodcutting`
:   [Woodcutting](/wiki/Woodcutting) yields raw Wood resources, which can be used for [Crafting](/wiki/Crafting).

`!chop [logs]`
:   Changes the character's training to woodcutting. Name a kind of logs (`!chop willow`) to chop only the trees that give them.

`!train fishing`
:   [Fishing](/wiki/Fishing) yields Fish resources, which can be used for [Cooking](/wiki/Cooking).

`!fish [fish]`
:   Changes the character's training to fishing. Name a fish to catch only that one. Out at sea with your own boat, you fish over the side, and some fish only bite there (see [Your own boat](#your-own-boat)).

`!train farming`
:   [Farming](/wiki/Farming) yields different types of crop resources, which can be used for Cooking and Crafting.

`!farm [crop]`
:   Changes training to farming. Name a crop (`!farm flax`) to farm only that one.

`!train gathering`
:   [Gathering](/wiki/Resources#gathering) yields different types of provisions (aka foraging), which can be used for Alchemy. Some of them can be used for Cooking.

`!gather [item]`
:   Changes training to gathering. Name something (`!gather mushroom`) to gather only that.

### Production skills

`!train crafting`
:   Increasing your [Crafting](/wiki/Crafting) level will unlock items you can craft.

`!craft [amount] <item name> [amount]`
:   Changes training to crafting and crafts a specific item, which is added to your inventory. Only one will be crafted unless an amount is specified, before or after the name. `!craft` alone just switches to crafting. If the name is not found, the game suggests things Crafting can make.

`!craft status`
`!craft cancel`
:   Shows how long your crafting has left, or stops it.

`!train cooking`
:   Increasing cooking level unlocks more food to cook.

`!cook [amount] <item name> [amount]`
`!prepare [amount] <item name> [amount]`
:   Changes training to cooking and cooks a specific item, which is added to your inventory. You can name the dish or a raw ingredient (`!cook 10 shrimps`). Only one is cooked unless an amount is specified. `!cook status` and `!cook cancel` work as for crafting.

`!train alchemy`
:   Increasing [Alchemy](/wiki/Alchemy) level will unlock items you can brew.

`!brew [amount] <item name> [amount]`
:   Changes training to alchemy and brews a specific item, which is added to your inventory. Only one will be brewed unless an amount is specified. `!brew status` and `!brew cancel` work as for crafting.
:   
Aliases

`!alchemise [item name]`

`!alchemize [item name]`

`!conjure [item name]`

`!use <item>`
`!consume <item>`
:   Consumes the specified item and applies its effects.

`!eat <food>`
:   Consumes the specified [food](/wiki/Cooking#status-effects) and applies its effects.

`!drink <potion>`
:   Consumes the specified [potion](/wiki/Alchemy#potions-and-tomes) and applies its effects.

### Enchanting

[Enchanting](/wiki/Enchanting) is a clan skill: you need to be in a clan to enchant, and you have to wait a while between tries. An enchanted item becomes soulbound.

`!enchant <item_name>`
:   Enchants the specified item with random bonus stats. Only weapons, armor, amulets and rings can be enchanted.

`!disenchant [enchanted_item_name]`
`!enchant remove <enchanted_item_name>`
:   Removes the enchantment, turning it back into the plain item. The item stays soulbound. Leave the name out to disenchant the item you enchanted in the last few minutes.
:   
Example

`!disenchant dragon amulet of attack +25`

`!disenchant last`
:   Removes the enchantment from the last item the player enchanted.

`!enchant replace <enchanted_item_name>`
:   Changes the enchantment completely (re-roll). There is a chance to roll for the same skills, but this command is not meant to keep the same skills and change only the bonuses.
:   
Example

`!enchant replace ruby ring of attack +25`

`!enchant cooldown`
`!enchant cd`
:   Lets the user know how long the wait is until an item can be enchanted again, as well as the amount of coins needed to remove the cooldown.

`!enchant clear cooldown`
:   Removes the current enchanting cooldown for the cost of in game coins.
:   
Aliases

`!enchant clear cd`

`!enchant remove cooldown`

`!enchant remove cd`

## Skill trees

Your levels give you skill points to spend in [skill trees](/wiki/Skill_trees): one tree for each combat skill, Beastmaster for Taming, and the Gathering and Artisan trees for the trade skills. Plan a build on the website's [skill tree planner](/skill-trees).

`!tree`
`!skilltree`
`!talents`
:   Shows the skill points you have to spend, where they come from, and your loadout of active skills.

`!tree <tree or skill>`
:   With a tree's name (Bulwark, Restoration, Might, Precision, Marksman, Elements, Vitality, Hunter, Beastmaster, Gathering, Artisan) it lists that tree's skills; the name of the tree's skill works too (`!tree strength`, `!tree mining`). With a skill's name (`!tree cleave`) it explains the skill: when your character uses it and which weapon it needs. At the last tier level ({{value:skilltrees.tiers}}) a combat tree offers three endings and you learn one of them, and at 999 you master it: `!tree precision` names the three, and `!tree assassin` explains one.

`!learn <skill>`
:   Spends skill points on a skill, or one more rank of a passive. A skill also needs a level in its tree's skill. A new active skill goes into a free loadout slot by itself. A tree's ending is learned by its name or its path's name (`!learn first blood` or `!learn assassin`), one per tree.

`!loadout [slot] [skill]`
:   Your active skills in combat, four slots (five with Battle Rhythm). Your character uses them by itself. `!loadout` alone shows it, `!loadout 1 cleave` puts a skill in a slot, `!loadout clear 3` empties a slot.

`!respec [confirm]`
:   Gives back every skill point. On its own it tells you the price: your first respec is free, then it takes a Tome of Forgetting (every weekly quest and finished quest chain gives one) or coins. Add `confirm` to do it. Not during raids, dungeons, duels or a tower climb.

## Stats

`!stats [skill]`
`!skills [skill]`
:   Display the current stats of just the specified skill, or all the stats of your character in the chat. Includes skill level, progress towards the next level and [enchantment](/wiki/Enchanting) bonuses. The stats are also available at https://www.ravenfall.stream/characters.

Valid skills: `Attack, Defense, Strength, Vitality, Magic, Ranged, Healing, Woodcutting, Fishing, Mining, Crafting, Cooking, Farming, Gathering, Alchemy, Slayer, Sailing, Taming`

`!stats <username>`
:   Display the current stats of the specified player's character in the chat.

`!stats <item name>`
:   Displays the stats of the specified item, including enchantment bonuses.

`!inspect [username]`
:   Display a link to view someone else's character stats, equipment and inventory on the website, or your own.

`!multiplier`
:   Checks your current exp multiplier and where it comes from: your Patreon tier, the global exp boost, the village huts for what you are training, and being rested.

`!equipment [category]`
`!eq [category]`
:   Lists the combined stats of everything you have equipped, or of one kind of gear. Valid kinds are weapon, ranged, magic, armor (all the armor you wear together), shield, amulet, ring and pet.

`!dps`
:   States your damage and healing per second this session, with your highest hit, highest heal and totals.
:   
Aliases

`!damage`

`!dmg`

`!online`
:   States how many players are in the game.

### Leaderboard

`!leaderboard [skill]`
`!highscore [skill]`
`!hs [skill]`
:   Displays your rank on the global leaderboard for a particular skill, or overall. The full list is at https://www.ravenfall.stream/leaderboard.

`!highest [skill]`
`!top [skill]`
:   Displays the player in this stream with the highest level in the skill chosen. `!highest combat` gives the highest combat level, and `!highest` alone the highest total level.

## Inventory Items

`!req <item name>`
`!requirement <item name>`
:   Tells you the skill levels and items an item requires, including how many of those items you have, or the level needed to gather or equip it.
:   
:   Example:
`!req Mithril Spear`

*Mithril Spear requires level 63 Crafting and Glowbark Logs 42/2, Mithril Bar 42/4. To equip this item you require Level 30 Attack*

In this example, the "42" indicates the number of the item you have.

`!use <item> [amount]`
`!consume <item>`
:   Uses the specified item: drink a potion, eat food, use a scroll, open a Message in a Bottle (`!use bottle`) or dig up a Treasure Map on its island (`!use treasure map`).
:   Potions, food and Ferry Scrolls stack: another one used while its effect runs adds 75% of its time, up to two hours, and the reply says how long it lasts now. A weaker one does not replace a stronger one that runs: you keep the item and are told so. Use it again within 30 seconds to swap to the weaker one anyway (for a long, weaker buff while you are away). To keep using them by themselves, see [Auto use](#auto-use).

`!use <kind> book <skill> [amount]`
:   Reads an experience book for a skill of its kind. Quests give a book instead of exp for a skill at level 999. The kinds are combat, gathering, artisan and adventure: `!use gathering book fishing`, `!use adventure book taming`. Add an amount, or `max`, to read several.

`!usage <item>`
`!uses <item>`
:   Lists the recipes that use the specified item (see [production skills](#production-skills)).

`!examine [item name]`
:   Describes the specified item (not all items have descriptions). Leave the name out, or type `last`, for the item you got most recently.

`!count <item name>`
`!items <item name>`
:   Tells you how many of the specified item you have in your inventory.

`!send <character> <item name> [amount]`
`!transfer <character> <item name> [amount]`
:   Sends the specified amount of the specified item to one of your other characters, by its number (1 to 3) or alias. Only 1 will be sent if an amount is not specified. This command only sends items between the user's characters and does not send items to other players. A set works too: `!send 2 rune set`.

### Equipment

`!equip all`
:   Equips every slot with the best item from your inventory that you are able to equip. It knows your path: gear made for the skill you are training wins over plain armor of its level, and gear made for another path is not put on by accident.

`!equip <item name>`
:   Equips a specific item from your inventory, if you are able to equip it.

`!equip offhand <weapon>`
:   Puts a one-handed sword, axe or dagger in your off-hand, in the shield's place, for dual wielding. Needs Twin Blades from the Precision tree (see [[Combat skills#Dual wielding|Dual wielding]]). A two-handed weapon takes it off.

`!equip daggers`
:   Puts on your best pair of [daggers](/wiki/Weapons#daggers), or your best dagger if you have not learned Twin Blades. `!equip dagger` works too. Your armor and outfit are left as they are.

`!equip <role or gear line>`
:   Puts on your best class gear for a role, whatever you are training: `!equip tank`, `melee`, `ranger`, `mage` or `healer` (a skill's name works too: `!equip defense`, `ranged`, `magic`). A gear line's name wears just that line: `!equip rogue`, `barbarian`, `samurai`, `paladin`, `dark knight`, `witch hunter`, `monk`, `beastmaster` (or `tamer`), and `!equip plate` for the metal armor. It stays on until you use `!equip all`. See [[Armor]].

`!unequip all`
:   Unequips all items currently equipped, moving them to your inventory.

`!unequip <item name>`
:   Unequips a specific item, moving it to your inventory.

### Outfits

Your outfit follows what you train: what you wore the last time you trained a skill comes back when you train it again, and in raids, dungeons and the tower you fight in the outfit of the combat skill you trained last.

`!outfit`
`!outfits`
:   Shows the outfit of the skill you are training.

`!outfit save`
:   Keeps what you are wearing now as the outfit of what you train.

`!outfit pin`
`!outfit unpin`
:   Pin also stops better gear from replacing that outfit. Unpin lets better gear in again.

`!outfit <skill>`
:   Puts that skill's outfit on now, for example `!outfit mining`. `!outfit all` works too.

`!outfit auto <on|off>`
`!outfit upgrade <on|off>`
:   Turn the outfit changing off if you would rather change by hand, or turn off upgrades if you never want better gear put on by itself. Both are on unless you turn them off.

### Gifting

`!gift <username> <item name> [amount]`
:   This will gift the item to the user. The player's name always comes first; the item and the amount can come in either order. Only one will be sent unless an amount is specified. If the amount indicated is greater than the quantity of the item in your inventory, you will only gift the actual amount you possess. Soulbound items cannot be gifted.

`!gift <username> coins <amount>`
:   Gives coins: `!gift zerratar coins 5000` or `!gift zerratar 5000 coins`. Shorthands like 10k or 2m work.

`!gift <username> <equipment_tier> set [amount]`
:   One of each [weapon](/wiki/Weapons) and [armor](/wiki/Armor) piece in your inventory belonging to the specified gear set will be gifted to the specified user. Add a number to give several sets ("abraxas armor set 5" or "5 sets of abraxas armor").

### Coins

`!value <item name>`
:   Checks the number of coins you will receive for selling the item to the vendor.

`!vendor <item name> [amount]`
:   Sells the specified number of items to the [vendor](/wiki/Vendor). Only one will be sold unless an amount is specified. `!vendor sell <item>` and `!vendor value <item>` work too.

`!coins`
:   This command checks the current amount of coins in your inventory.
:   
Aliases

`!gold`

`!res`

`!resources`

#### Marketplace

`!buy <item> [amount] <price per item>`
:   Buys the number of items from the [marketplace](/wiki/Marketplace) matching the item name and amount provided. You will always buy the cheapest items on the marketplace, paying at most the price you name for each. The buy amount can be specified, but if left out you will only purchase one. The price is always the last number, and can be written with a postfix like 10k. Available postfixes: k, m, b.

`!sell <item> [amount] <price per item>`
:   Puts an item on the marketplace matching the item name provided. The sell amount can be specified, but if left out you will only post one. The price can be written with a postfix like 10k. Enchanted and soulbound items cannot be sold there. Listings expire after 21 days.

`!market buy <item> [amount] <price>`
`!market sell <item> [amount] <price>`
`!market value <item> [amount]`
:   The same as `!buy` and `!sell`. Value shows how many are listed and the lowest, highest and average price, and with an amount it works out what that many would cost.

## Gems and sockets

Raw gems come from mining and gathering, and more from the tower, raids and dungeons. See [[Gems]].

`!gems`
`!gem`
:   Lists your enchanted gems.

`!gems enchant <gem> [amount]`
:   Your clan's Enchanting turns raw gems into gems for sockets (the clan's level gives better tiers), for example `!gems enchant ruby 5`.

`!gems combine <gem> <tier> [amount]`
:   Turns three gems of a tier into one of the next tier, for coins: 1,000 for Chipped, 5,000 for Flawed, 25,000 for Polished and 125,000 for Flawless. Example: `!gems combine ruby flawed`.

`!gems <gem name>`
:   Tells what a gem (Ruby, Sapphire, Topaz, Emerald, Diamond, Onyx, Amethyst) does in a weapon, in armor and in a ring or amulet.

`!socket <item> [tier] <gem> [socket]`
:   Puts a gem into an item's socket. Weapons, armor (not hats or masks), rings and amulets from item level 25 have one socket (2 from 150, 3 from 400; twice as many for two-handed weapons, staves and bows; rings and amulets 1). The best gem of that kind you own is used unless you name a tier. A socket number at the end replaces the gem in it, which usually crumbles: you are told the chance to keep it first, and add `confirm` to go ahead.

`!unsocket <item> [socket]`
:   Takes a gem out of an item (the last filled socket if you leave the number out). It usually crumbles: your clan's Enchanting level gives a chance to keep it. You are told the chance first, and add `confirm` to go ahead.

## Travel

`!sail`
`!train sailing`
:   Board the ferry and train sailing without a destination. You will keep sailing the seven seas until you feel content and disembark. Sailing level increases boat speed.

`!sail stop`
`!disembark`
:   Get off the ferry at its next stop. With your own boat, you sail to the nearest dock and land there; a guest on someone else's boat goes ashore at the nearest dock.

`!travel <destination>`
`!sail <destination>`
:   Not from inside the tower or a gate. The [Islands](/wiki/Islands) you can travel to are [Home](/wiki/Islands#home), [Away](/wiki/Islands#away), [Ironhill](/wiki/Islands#ironhill), [Kyo](/wiki/Islands#kyo), [Heim](/wiki/Islands#heim), [Atria](/wiki/Islands#atria), [Eldara](/wiki/Islands#eldara), [Mangrove](/wiki/Mangrove) (the banana island, once the village has unlocked it) and Tower, the islet at the foot of [the tower](/wiki/The_Tower). With your own boat equipped, `!sail <destination>` sails straight there.

`!sail <username> [destination]`
:   Forces the specified player to train sailing, or travel to the specified destination. This command is exclusive to the streamer and channel moderators.

`!ferry`
:   States the ferry's next destination, how many players are on board, who is in the captain seat and any ferry boost left.

`!ferry boost`
`!use ferry scroll`
:   Consumes a Ferry Scroll and makes the ferry sail faster for everyone for a while. Another scroll while the boost runs adds to its time (75% of a scroll's time, up to two hours), and the boost lasts through a game restart.

`!teleport <destination>`
:   Consumes a Tome of Teleportation or the Tome of the specified island (Home, Away, Ironhill, Kyo, Heim, Atria or Eldara) and instantly arrive there. You cannot teleport during a raid, dungeon, duel, arena fight, raid war or on Ravebridge.

### Your own boat

See [[Boats]].

`!boat`
:   Says where your boat is and how fast it sails.

`!boat list`
:   Shows what each boat needs.

`!boat build <boat>`
:   Has the shipwright on Away build a boat from crafted parts and coins: the fishing boat, sloop, brigantine or galleon (`!boat buy` works too). Boats go in their own equipment slot.

`!boat invite <username>`
`!boat join <username>`
:   Asks a player aboard your boat, or asks to come aboard theirs.

`!boat accept`
`!boat decline`
`!boat leave`
:   Answers a request, or gets a guest off a boat.

`!boat look`
`!boat looks`
:   Shows what your boat wears, and the looks you have earned.

`!boat <part> <number>`
:   Changes a part of your boat's look, for example `!boat sails 3` or `!boat flag 2`. The parts depend on the boat (hull, front, middle, back, figurehead, ram, sails, flag, wood). `none` takes a part off, and `clan` puts your clan's logo on the flag or sails.

## Resting

`!rest`
`!onsen`
:   Starts resting at the onsen, which builds up rested time: you gain 2x exp for two seconds for every second you rest. Onsens are on Kyo, Heim, Atria and Eldara; in the tower's towns you rest by the campfire instead.
:   Message: *Resting areas are available on Kyo, Heim, Atria and Eldara only. You're currently on [island].*

`!rested`
:   Shows your current resting status.
    - Message: *You're rested and gain 2x more exp for [time]*
    - Message: *You're currently resting and will have 2x more exp for [time]*

`!rest leave`
`!onsen leave`
`!leave onsen`
:   Your character leaves the onsen and resumes training the most recently trained skill. Issuing a command to train or sail will also remove the player from resting.

`!auto rest [start] [stop]`
:   Rests by itself: when your rested time falls to the start minutes, your character goes resting until it has the stop minutes, for example `!auto rest 10 120`. Without numbers it rests whenever your rested time runs out, up to 120 minutes. Auto rest costs {{value:autorest.cost}} while you rest.

Auto rest waits 5 minutes after you leave the tower, stop resting, pick a new task or make items, so it does not get in the way of crafting.

`!auto rest status`
`!auto rest off`
:   Shows whether auto rest is on, or turns it off.

## Scrolls

`!exp [number]`
:   Uses Exp Multiplier Scrolls: each one adds 1 to the stream's exp multiplier for everyone and extends its time by 15 minutes. The maximum multiplier is x100.

`!scrolls`
:   Checks how many exp, raid and dungeon scrolls your character has.

### Auto use

Auto use keeps using an item for you, up to 50 at a time. It is open to everyone.

`!auto use <potion or food> [count]`
:   Uses the next one each time the last one's effect runs out, for example `!auto use strength potion`. Ferry Scrolls work the same way. It waits while you rest.

`!auto use raid scroll [count]`
`!auto use dungeon scroll [count]`
:   Reads up to that many raid or dungeon scrolls, one whenever nothing else is running, for example `!auto use raid scroll 10`. `all` is 50. Scrolls started by hand go first, and the queue takes turns between players, so one player with many scrolls does not shut the others out. `!raid start 50` and `!dungeon start 50` do the same.

`!auto use`
`!auto use status`
:   Says what you have on auto use and how many have been used.

`!auto use stop`
`!auto use <item> stop`
:   Ends all of your auto use, or just that item's.

`!auto use clear`
:   Ends auto use for everyone on the stream. Streamer and moderators only.

Auto use stops by itself when you run out of the item or reach the count. The streamer can turn it off with Settings > Game > World > Turn off auto use; queued items then wait until it is on again.

## Raids

Raids are **breaks**: a guardian from the tower and a horde of its floor's monsters out on an island, which go for anyone there until the break is beaten. See [[Raids]].

`!raid`
`!raid join`
:   Joins the active [raid](/wiki/Raids). Players can only join a raid while the guardian has more than 10% health. When the raid is over, the player is teleported back. Players who change the skill they are training during a raid will revert back after the raid is over. Joining by hand from the tower takes you out of the tower and into the raid.

`!raid <word>`
:   When the streamer has turned on join codes (Settings > Game > World > Join with a code), the raid shows a word on stream and you join by typing it, such as `!raid apple`.

`!raid start`
:   Consumes a raid scroll and initiates a new raid for players to join. The player starting the raid automatically joins the raid.

`!raid start <count>`
:   Puts that many raid scrolls on [auto use](#auto-use), up to 50: one is read whenever nothing else is running. For example `!raid start 50`.

`!raid stop`
:   Forcibly stops a raid and returns everyone to their [islands](/wiki/Islands). Streamer and moderators only.

`!raid auto status`
`!raid join status`
:   States whether the player has automatic joining enabled.

`!raid auto on`
`!raid join on`
`!auto raid on`
:   Enables automatic joining of raids until the player disables it. Each automatic join costs {{value:autojoin.raid}} (see [Auto join](#auto-join)). The player will still fail to join if they don't have enough coins.

`!raid auto off`
`!raid join off`
`!auto raid off`
:   Disables automatic joining of raids.

`!raid auto <count>`
`!raid join <count>`
`!auto raid <count>`
:   Specifies a number of raids to automatically join. The player will still fail to join if they don't have enough coins.

`!raid skill [skill]`
:   Sets a combat skill to train during raids (attack, defense, strength, all, ranged, magic or healing), or tells you which skill you currently train during raids. Training will switch back after the raid is over.

`!raid skill reset`
:   Resets the skill being trained during raids. The player will no longer change what skill they train during a raid, but will instead continue training the skill they trained on the island.

`!loot [filter]`
:   Lists the items you have found, newest first. Filter it with `raid` or `dungeon`, `last raid` or `last dungeon`, part of an item name (`sword`), or a time span (`10 minutes`), and combine filters with "and" or "or". `!loot clear` empties the list.

### Raiding streamers

*Streamer only: whenever you're done streaming, you have the option to raid someone! Alternatively, you can leave your client running while the stream is offline and players will continue to play and gain EXP.*

`!raid <streamer name>`
:   Bring all your players into the target streamer's Ravenfall server without having them use the `!join` command. These players will have your logo/profile picture above their names in-game.

`!raidwar <streamer name>`
:   Much like `!raid`, this will bring all players to another stream, but it will declare war against them and both sides will clash and fight each other. A great fun event for whenever you raid a streamer with an equal amount of players.

## Dungeons

Dungeons are **gates**: rifts from the tower floors your stream has reached, ranked E to S, each with a goal and one of the floor's guardians at the end. A gate nobody joins breaks out as a raid. See [[Dungeons]].

`!dungeon`
`!dungeon join`
:   Joins the open [gate](/wiki/Dungeons). Players can only join a gate before it has begun. Players who are knocked out in it are sent back to where they were training, but still receive rewards if the gate is cleared; in a red gate they get back up inside instead. When the dungeon is over, the player is teleported back. Players who change the skill they are training during a dungeon will revert back after the dungeon is over. A player in the tower who joins keeps climbing until the dungeon starts. With join codes turned on, join with `!dungeon <word>`.

`!dungeon start`
:   Consumes a dungeon scroll and initiates a new dungeon for players to join. The player starting the dungeon automatically joins the dungeon.

`!dungeon start <count>`
:   Puts that many dungeon scrolls on [auto use](#auto-use), up to 50: one is read whenever nothing else is running. For example `!dungeon start 50`.

`!dungeon stop`
:   Forcibly stops a dungeon and returns everyone to their [islands](/wiki/Islands). Streamer and moderators only.

`!dungeon auto status`
`!dungeon join status`
:   States whether the player has automatic joining enabled.

`!dungeon auto on`
`!dungeon join on`
`!auto dungeon on`
:   Enables automatic joining of dungeons until the player disables it. Each automatic join costs {{value:autojoin.dungeon}} (see [Auto join](#auto-join)). The player will still fail to join if they don't have enough coins.

`!dungeon auto off`
`!dungeon join off`
`!auto dungeon off`
:   Disables automatic joining of dungeons.

`!dungeon auto <count>`
`!dungeon join <count>`
`!auto dungeon <count>`
:   Specifies a number of dungeons to automatically join. The player will still fail to join if they don't have enough coins.

`!dungeon skill [skill]`
:   Sets a combat skill to train during dungeons, or tells you which skill you currently train during dungeons. Training will switch back after the dungeon is over.

`!dungeon skill reset`
:   Resets the skill being trained during dungeons. The player will no longer change what skill they train during a dungeon, but will instead continue training the skill they trained on the island.

`!loot`
:   Lists the items recently obtained from [dungeons](/wiki/Dungeons) and [raids](/wiki/Raids). See [Raids](#raids) for its filters.

## Auto join

Automatic joins cost by your combat level: a raid {{value:autojoin.raid}}, a dungeon {{value:autojoin.dungeon}}, charged once per raid or dungeon. Patrons get some auto joins free every day and a discount on the rest:

{{table:autojoin}}

Auto join leaves busy players alone: players in the tower, on Ravebridge, in a war, a duel or a running arena are not pulled into a raid or dungeon, or charged for one.

`!auto limit <amount>`
:   Caps what auto join may spend a day, for all your characters together, for example `!auto limit 50k`. When the limit is reached, auto join pauses until midnight UTC. The limit can also be set on the website's dashboard.

`!auto limit`
:   Shows what auto join has spent today and in the last 7 days, your own prices, and for patrons the free joins left today (or that every auto join is free for them).

`!auto limit off`
:   Removes your limit.

## The tower

A climb the whole stream makes together. The tower has floors, each a world with its own town, and every floor has parts. See [[The Tower]] and the website's [tower page](/tower).

`!tower`
:   Takes you to the part the climb is on, or to the town where everyone waits between parts. From the islet at the foot of the tower, you walk in through the gate first. In the tower, it brings you back to the climb.

`!tower leave`
:   Takes only you out of the tower, back to your training. With auto tower on, it keeps you out until the tower has emptied.

`!tower info`
:   Shows the floor and part, its objectives and the boss; what the floor's monsters deal, your own resistance to it and what they are weak to; and how many beaten bosses are back.

`!tower map`
:   Shows the floor's map on stream.

`!tower boss`
:   Challenges the part's guardian once its objectives are done, or a boss your stream beat before that is back on its part.

`!tower boss now`
:   Skips the boss countdown. Streamer and moderators only.

`!tower scroll`
:   Reads a Tower Boss Scroll, from anywhere: every boss your stream has beaten comes back at once. `!use tower boss scroll` does the same.

`!tower records`
`!tower records <floor>-<part>`
:   Your stream's fastest boss kills, or one boss's time beside the world's, for example `!tower records 1-10`.

`!tower skill [skill]`
`!tower skill clear`
:   Sets the combat skill you train on the tower's floors (attack, defense, strength, all, ranged, magic or healing), as `!dungeon skill` and `!raid skill` do, or tells you which one is set. You start on it when you go in (also with `!auto tower`) and go back to what you trained before when you leave. In a tower town you train your normal skill. Kept with your character for every stream; `!tower skill clear` removes it.

`!auto tower on`
`!auto tower off`
`!auto tower status`
:   Goes into the tower by itself whenever someone in the stream climbs. Free, and kept with your character for every stream. `!tower auto on` works too.

`!tower climb`
:   After a clear, takes everyone from the town up to the next part.

`!tower rush`
`!tower rush <floor>`
`!tower rush <floor>-<part> [<floor>-<part>]`
`!tower rush all`
:   A boss rush: the group fights the stream's beaten bosses one after another, lowest first. Alone it goes from floor 3, part 1 to the highest part beaten; `!tower rush 4` is floor 4, `!tower rush 3-1` from part 3-1 up, `!tower rush 3-1 4-10` a range and `!tower rush all` every beaten boss. Rewards are those of a boss fought again. See [[The Tower#Boss rush|Boss rush]].

`!tower rush stop`
`!tower rush skip`
`!tower rush info`
:   Ends the boss rush (from viewers it takes most of the players), leaves out the boss it is on (streamer and moderators only), or says where the rush is and how long is left.

`!tower wait`
`!tower wait off`
:   The tower calls a part's boss by itself two minutes after its objectives are done, and climbs on by itself a few minutes after a clear. `!tower wait` asks for 5 more minutes. From the streamer or a moderator it holds the tower until `!tower boss`, `!tower climb` or `!tower wait off`.

`!tower part <number>`
`!tower <floor>-<part>`
`!tower floor <number>`
:   Takes only you to a part your stream has cleared, to train there: `!tower part 3` (a part of the floor you are on), `!tower 1-3` (floor 1, part 3), or `!tower floor 1` for a floor's latest part. Up to three parts are open at once.

`!tower all part <number>`
`!tower all`
:   The climbing group goes to that part, or back to the climb.

`!tower close`
:   Everyone out of the tower for now.

`!tower town [name]`
`!tower rest`
`!tower talk [name]`
:   Goes to the floor's town (Mossgate, Rimeholt, Galewharf, Lingerwick, Bellowsend, Mistwillow or Glimmerroot), rests by its campfire, or talks to its people.

The streamer or a moderator decides `!tower boss`, `!tower climb`, `!tower all`, `!tower rush` and `!tower close` at once. Anyone else in the tower opens a vote instead, which passes a minute later, or at once when most of the players who are at their keyboards vote too. The streamer can close the tower to chat with Settings > Game > World > Tower open to chat, and stop it from going on by itself with Settings > Game > World > Tower goes on by itself.

## Battle pets

Battle pets fight beside you, level up, learn skills and evolve. While a battle pet is out, your Taming skill trains by itself. See [[Battle pets]] and the website's [pets page](/pets).

`!pets starter <fox|bear|fawn>`
:   Gives you a first pet: the fox (damage), the bear (tank) or the fawn (healer).

`!pets`
`!battlepet`
:   Shows the pet that is out with you.

`!pets stable`
:   Lists all your battle pets.

`!pets use <name or number>`
`!pets away`
:   Sends a pet out, or puts it back.

`!pets rename <new name>`
`!pets skills`
`!pets slot <number> <skill>`
:   Renames your pet, shows its skills, or puts a skill in one of its slots, for example `!pets slot 2 howl`.

`!pets evolve`
:   Evolves your pet when it is ready.

`!pets wake [pet]`
:   Wakes a pet item you own so it fights too, for example `!pets wake diamond raven`. Alone, it wakes the cosmetic pet you have on.

`!pets hatch [egg]`
:   Puts an egg in your stable to hatch while you play.

`!pets release`
`!pets about <kind>`
:   Releases a pet, or tells you about a kind of pet.

`!tame <creature>`
:   Starts taming a kind of creature: while you fight, each one of that kind you defeat is a try, and every try trains Taming. Creatures only (bunnies, cows, metalons, dragons...), never people. Taming stops when you tame one; use `!tame` again for the next.

`!tame`
`!tame stop`
:   Says what you are taming, or stops it.

## Quests

See [[Quests]] and the website's quest page.

`!quest`
`!quests`
:   Lists the quests you have, today's offers and the weekly quest. On a quest chain it shows the chain's current step.

`!quest list`
:   Shows every quest and today's offers, even while you are on a chain.

`!quest accept <1|2|3|weekly|seasonal>`
:   Takes one of today's offers, the weekly quest or the event quest.

`!quest chains [page]`
`!quest begin <chain>`
:   Lists the quest chains, and begins one by its name or its key in the list.

`!quest deliver`
:   Hands in the items a chain step asks for, like "Bring 150 Logs", straight from your inventory.

`!quest answer <number>`
`!quest answer yes`
`!quest answer no`
:   Answers a chain step's question; `yes` and `no` answer a yes or no question, as in The honest woodcutter (`!quest begin honest`).

`!quest abandon <number>`
`!quest abandon chain`
:   Gives up a quest, or leaves your quest chain.

`!quest village`
`!quest give`
`!quest vote <number>`
:   Shows the streamer's village story, brings it the items it asks for, and votes on its choices.

`!quest stream`
:   Shows the stream quest everyone works on together. The streamer and moderators can use `!quest stream start <1-3>` and `!quest stream stop`.

`!title [number|off]`
`!titles`
:   Lists the titles you have earned from achievements and quest chains; `!title 2` wears one, `!title off` none. Titles show on your name tag.

`!achievements`
:   Shows your achievements and the closest next ones.

## Village

See [[Village]].

`!village [skill]`
`!town [skill]`
:   Shows the village's level and the exp boost its huts give. The streamer and moderators can name a skill to set every hut to boost that skill.

`!village res`
`!village stats`
:   Shows the village's resources, or its level and the exp it needs to level up.

`!townres`
`!townresources`
:   Shows the village's resources: wood, ore, fish, wheat and coins.

`!villagers`
`!huts`
:   Lists the players assigned to huts, with their stats in the skill being boosted.

`!decor gift <piece>`
`!decor price <piece>`
:   Gives the streamer's village a decor piece with your loyalty points, or shows what a piece costs. The streamer places it in build mode.

## Ravebridge and hero mode

See [[Ravebridge]] and [[Hero mode]].

`!ravebridge`
`!rb`
:   Joins Ravebridge while it is open.

`!ravebridge leave`
`!ravebridge status`
:   Takes you back home, or tells whether Ravebridge is open and how many are there.

`!ravebridge follow`
`!ravebridge heal`
`!ravebridge stop`
:   Fight beside the streamer's hero, heal the hero, or stop helping.

`!ravebridge revive`
:   Votes to get a downed hero back up.

`!ravebridge start`
`!ravebridge end`
:   Opens or closes Ravebridge. Streamer and moderators only.

`!hero`
:   Joins the fight beside the streamer's hero.

`!hero heal`
`!hero taunt`
`!hero cheer`
`!hero revive`
:   Heals the hero, pulls enemies off the hero, gives the hero more damage for a while, or votes to get a downed hero back up.

`!hero <1|2|3>`
:   Votes for a boon between waves.

`!hero elite`
:   Sends an elite enemy at the hero during a wave, for 1,500 coins. Send it twice to pay.

`!hero start`
`!hero end`
:   Starts or ends hero mode. Streamer only.

## Mangrove

The banana island; see [[Mangrove]].

`!banana`
`!bananas`
:   Shows how the monkeys' banana pile stands.

`!banana feed [amount]`
`!banana golden`
:   Gives the monkeys your own bananas (10 unless you name an amount), or a Golden Banana. Well fed monkeys steal less and the island gives more exp.

`!dig`
:   Helps dig up a pirate's treasure when someone has found a map. Everyone who digs shares the chest.

`!regatta`
`!regatta leave`
:   Joins the boat race round the banana island with your own boat (the first one opens the sign-up), or drops out. Places pay coins and Sailing exp.

`!regatta start`
:   Begins the race now. Streamer or moderator only.

`!regatta keg [racer]`
`!regatta wind [racer]`
:   During a race: throws a powder keg in a racer's way, or fills a racer's sails. Free at a random racer once a minute; aiming at a racer costs 2,000 coins (doubling each time you aim in the same race, up to 8,000), and you send the command again to pay. Half of every paid meddle goes to the prize pot.

`!regatta swim [racer]`
`!regatta propeller [racer]`
:   Free pranks: swim sends a racer overboard to tow their boat, propeller makes them its propeller.

`!regatta kraken`
:   Wakes the Kraken, once a race. Streamer or moderator only.

`!pirates`
:   Calls the pirates' raid on the banana island: three waves come for the banana pile. Streamer or moderator only.

## Status Effects

`!status`
`!effects`
:   Displays the current status effects on your character, like potion and food boosts, and how long they last.

## Clans

- `!clan info` - Gets information about your clan: its owner, how many of each role and the total count.
- `!clan stats` - Gets stats about your clan, what level it is and what level [enchanting](/wiki/Enchanting) it has (and any other clan skills it may have).
- `!clan rank` - Tells you your role in the clan.
- `!clan invite {player name}` - Invite target player by their name.
- `!clan accept` - Accepts the latest received clan invite
- `!clan decline` - Declines the latest received clan invite
- `!clan leave` - It is time to say goodbye.
- `!clan kick|remove {player name}` - Removes a player from the clan
- `!clan join (optional: {clan name} | {player name})` - Joins a clan that needs no invite, by the clan's full name or a player in it; leave it out to join the streamer's clan. A clan that takes members by request gets your request (its officers answer on the website).
- `!clan promote {player name} (optional: {new role})` - Promotes a member to a higher ranked role.
- `!clan demote {player name} (optional: {new role})` - Demotes a member to a lower ranked role.

## PvP

`!duel <player name>`
:   Sends a duel request to a player for a 1-on-1 fight. Great if you want to relieve some stress against someone else. If you already have an active request from that player, you can accept a duel with this command as well.

`!duel accept`
:   Accepts a pending duel request.

`!duel decline`
:   Rejects a pending duel request.

`!duel cancel`
:   Takes your own request back.

`!arena`
`!arena join`
:   Join the arena to fight a free-for-all type of PvP. Last person standing wins! You can only join the arena while on the island that has it. The fight starts once at least two have joined.

`!arena leave`
:   Takes you out before the fight starts.

`!arena start`
`!arena end`
`!arena kick <player>`
`!arena add <player>`
:   Streamer and moderators only: start the fight without waiting, call it off with no rewards, or take out or sign up a player.

## Tavern

`!shop`
:   Lists what is for sale on the streamer's tavern shelves.

`!redeem <shelf> [amount]`
`!redeem <item name> [amount]`
:   Buys the item on the specified tavern shelf. The coins go into the village treasury, and buyers earn loyalty points with the streamer.

`!shop remove <shelf>`
`!shop price <shelf> <coins>`
`!shop report`
:   Streamer only: takes a shelf down, changes its price, or shows what the shelves have made for the village.

`!race`
`!racing`
:   Joins the pet race in the tavern with your equipped pet, while the streamer is there. Once two pets have joined, a countdown starts. `!race reset` sets up a new race once one is over.

### Tokens

`!redeem <item>`
`!claim <item>`
:   Redeems event pets and items with your [seasonal tokens](/wiki/Seasonal_Tokens). Most can be redeemed at any time, so there is no need to rush. The winter festival's looks, its two new pets and the Santa Hat are sold only during the festival (December 1 to January 6). `!redeem snowball` gives 10 snowballs for one Christmas Token.
:   The redeemables are displayed in the Tavern. Ask your favorite streamer to enter the Tavern and show you your options.

Messages:
    - *You need to specify what to redeem, like: item, exp. See the options available in the Tavern.*
    - *Could not find a redeemable item matching the query 'invalid pet*'
    - *Unable to redeem Yeti Pet. You don't have enough Yeti Pet to redeem this item; You need 20 more.*

`!token`
`!tokens`
:   Shows how many [Tokens](/wiki/Seasonal_Tokens) you have.

### Tic Tac Toe

Inside the Tavern is a Tic Tac Toe board which anyone can play while the streamer has the camera there.

`!ttt [1-9]`
`!tictactoe [1-9]`
:   Starts a game, or makes your move on any of the grid slots between 1 to 9.

`!ttt reset`
`!tictactoe reset`
:   Reset the current game.

See also: [[Streamer Controls]], [[Settings]], [[Streamer Setup Guide]]
