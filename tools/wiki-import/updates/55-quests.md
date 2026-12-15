---
title: Quests
date: 2026-12-15T22:00:00Z
summary: v0.9.8.5a: Glimmerroot's three chains, The ship's log, and experience quests that go by training time. Before that, v0.9.8.4a: each day's seasonal quest gives a holiday token, and The sleigh that fell a pouch of 10 Christmas Tokens once per account. v0.9.8.3a: the winter festival chain The sleigh that fell (the Reindeer Calf, the Sleigh Mender, the Mended sleigh). v0.9.8: The honest woodcutter (the Golden and Silver Axes), Strange doors (a Tower Boss Scroll), the town stories of Lingerwick, Bellowsend and Mistwillow, the stream quest for two tower bosses, gates and breaks in quests, yes and no answers, the setting that turns the bot's achievement messages off
categories: Ravenfall
aliases: Quest; Quest chains; Daily quests; Achievements; Titles
---
Quests give you something to aim for beyond training. Every character has its own daily and weekly quests and can follow quest chains with a story. The whole stream works together on stream quests and on the village's stories, and the streamer can post quests of their own. Achievements count your lifetime milestones and give you titles to wear on your name tag.

Everything counts by itself while you play: there is nothing to click in the game. Progress is kept on the server, so it follows your character from stream to stream. The barkeep's quest giver in the tavern talks about your quests too, and quest marks show who has something for you.

## Commands

`!quest`
`!quests`
:   Shows the quests you have taken with their progress, today's three offers and this week's quest, and what each pays. While you are on a quest chain, a plain `!quest` answers with the chain's step only.

`!quest list`
:   Shows everything at once: your quests, today's offers, the weekly quest, the seasonal quest and your chain.

`!quest accept <1-3>`
`!quest accept weekly`
`!quest accept seasonal`
:   Takes one of today's three offers, the weekly quest or today's seasonal quest.

`!quest abandon <number>`
`!quest abandon chain`
:   Gives up a quest you have taken. A daily you give up is gone for the day. A chain you give up starts again from its first step next time.

`!quest chains`
`!quest chains 2`
:   Lists the chain you are on and the chains you can begin now, eight at a time. It also counts the ones you have finished, the ones given in the tower's towns and the sequels that are still locked.

`!quest begin <name>`
:   Begins a quest chain. The name can be the chain's short name (`!quest begin cat`), part of its title or its number in `!quest chains`.

`!quest deliver`
:   Hands in the items the chain's step asks for, as many as you have. The rest can follow later.

`!quest answer <number>`
`!quest answer yes`
`!quest answer no`
:   Answers a chain's riddle or choice; `yes` and `no` answer a yes or no question. A wrong answer can usually be tried again, but not in The honest woodcutter (see below).

`!quest stream`
:   Shows the stream quest under way, or today's offers.

`!quest stream start <1-3>`
`!quest stream stop`
:   Starts or stops a stream quest. Streamer and moderators only.

`!quest village`
:   Shows the step the village's story is on.

`!quest give`
:   Brings the items the village's story asks for from your inventory to the village.

`!quest vote <number>`
:   Votes on the village story's choice when the streamer lets chat decide.

`!title`
`!titles`
:   Lists the titles you have earned.

`!title <number>`
`!title off`
:   Wears a title from the list on your name tag, or none.

`!achievements`
:   Shows the achievements you have reached and the ones you are closest to.

## Daily and weekly quests

Every day you are offered **three daily quests**, picked for your character: gather a number of rounds of a gathering skill, gain experience in one of your best skills or one of your weakest, craft, cook or brew, defeat enemies, help with a break (raid) or close a gate (dungeon), gain Taming experience, or (once you have been in the tower when one of its guardians fell) defeat monsters in [[The Tower]] or clear a part of it. You can have up to three dailies taken at once.

Every week there is also **one weekly quest**, a bigger version of the same kinds of tasks. It pays about as much as six dailies, and every finished weekly also gives a **Tome of Forgetting** (a free respec of your [[Skill trees]]).

Rewards grow with your character: the coins with your average skill level, and the experience is a share of the next level of the quest's skill (a daily pays 15% of a level). Daily offers end at midnight (UTC) and the weekly quest on Monday (UTC); a quest that is not finished by then is gone.

### The daily streak

Finishing a daily on days in a row builds a streak: **10% more coins and experience for every day, up to 50% after five days**. Miss a day and the streak starts over.

### Seasonal quests

During the holiday events there is also one seasonal quest a day, outside the three daily slots: Halloween (October 15 to November 5) and Christmas, the [[Winter festival]] (December 1 to January 6). It pays about one and a half dailies, and a token of its event (a Halloween or Christmas Token). See [[Seasonal Tokens]] for the other holiday events.

The experience quests ask for what you would train in about **30 minutes** at your level, 3 hours for the weekly one, without any boosts. They never ask for Slayer experience.

## Quest chains

A quest chain is a short story told one step at a time. Its steps ask for all kinds of things: bring items (`!quest deliver`), gather or kill, sail to an island, help with a break or close a gate, or answer a riddle (`!quest answer`). Quests say breaks and gates where they used to say raids and dungeons; they are the same events (see [[Raids]] and [[Dungeons]]). You can be on **one chain at a time**, and each chain can be finished once.

A chain pays about ten dailies in coins and half a level of experience in its skill, a **Tome of Forgetting**, and a title. The long chains for high levels (marked "long" below) ask for rare items and big amounts later on, and pay twice as much. Some chains are sequels and open once you have finished the first one. When a viewer finishes some of the chains, the streamer's [[Village]] gets a decor piece from the story.

| Chain | Begin with | Notes |
|---|---|---|
| The barkeep's lost cat | `!quest begin cat` | |
| Captain Whiskers | `!quest begin whiskers` | After The barkeep's lost cat |
| The one that got away | `!quest begin fish` | |
| The one that came back | `!quest begin bigfish` | Long. After The one that got away |
| The village founder | `!quest begin founder` | |
| The thing that knocks | `!quest begin knock` | Long. After The village founder |
| The shipwright | `!quest begin shipwright` | Ends with your own Rowboat (see [[Boats]]) |
| The very late mail | `!quest begin postman` | After The shipwright |
| The speckled egg | `!quest begin speckled` | Ends with a Dragon Spark Egg (see [[Battle pets]]) |
| The kennel master | `!quest begin kennel` | Teaches taming. Ends with a Wolf Pup Egg |
| The oak that said ow | `!quest begin oak` | Long |
| The critic | `!quest begin critic` | Cooking |
| The nine day hiccup | `!quest begin hiccup` | Alchemy |
| The suspiciously tall knight | `!quest begin tallknight` | Crafting |
| The magpie's ransom | `!quest begin magpie` | Asks for raw gems (see [[Gems]]) |
| The ballad of you | `!quest begin ballad` | Long. Raids and gates |
| The best drink in the tower | `!quest begin taster` | Long. Its steps are in the tower's first three towns |
| The honest woodcutter | `!quest begin honest` | Ends with the Golden Axe and the Silver Axe. A lie ends it for 20 hours |
| Strange doors | `!quest begin whatsnew` | Gates, breaks and tower bosses. Ends with a Tower Boss Scroll |
| The Pumpkin King | `!quest begin pumpkin` | Halloween only |
| The sleigh that fell | `!quest begin sleigh` | Winter festival only (December 1 to January 6). Ends with the Reindeer Calf |

| Picture | Reward |
|---|---|
| ![Reindeer Calf](/imgs/items/reindeer-calf.png) | Reindeer Calf |
| ![Golden Axe](/imgs/items/golden-axe.png) | Golden Axe |
| ![Silver Axe](/imgs/items/silver-axe.png) | Silver Axe |
| ![Tower Boss Scroll](/imgs/items/tower-boss-scroll.png) | Tower Boss Scroll |
| ![Rowboat](/imgs/items/rowboat.png) | Rowboat |
| ![Dragon Spark Egg](/imgs/items/dragon-spark-egg.png) | Dragon Spark Egg |
| ![Wolf Pup Egg](/imgs/items/wolf-pup-egg.png) | Wolf Pup Egg |
| ![Tome of Forgetting](/imgs/items/tome-of-forgetting.png) | Tome of Forgetting |

### The honest woodcutter

An old fable, at the hot spring on Kyo. An old woodcutter in the tavern swears a spirit lives in the spring: chop wood until your arms are tired, then sail to Kyo and wash your axe. A spirit rises from the water and asks you three questions. Answer with `!quest answer yes` or `!quest answer no`, and be honest: a lie ends the chain, and it cannot be begun again for 20 hours. The honest end gives you the **Golden Axe** and the **Silver Axe**, the first Fabled weapons, and held one in each hand they wake their bond, the Honest Edge. See [[Bonds]].

### Strange doors

The barkeep has heard about the gates. `!quest begin whatsnew` is a short chain through what is new: close a gate (`!dungeon`), help put a break back (`!raid`), be there when your stream beats a tower boss (`!tower`), and answer his last question. It gives a **Tower Boss Scroll**, which calls every tower boss your stream has beaten back at once (see [[The Tower#The Tower Boss Scroll|The Tower Boss Scroll]]).

### The ship's log

Admiral Ner of the Sky Navy keeps a log of every leak, squall and floating rock on these seas, and he needs a sailor. Begin it on any island with `!quest begin shipslog`: it sends you round the islands, asks for twenty Raw Salmon for the galley and one riddle, and ends on the pier at Home. It pays Sailing experience, the **Admirals Spyglass** and the title **Sky Navy Lookout**.

### The sleigh that fell

The [[Winter festival]]'s chain, open from December 1 to January 6 (UTC). A storm knocked a sleigh clean out of the sky: it came down by the village with its runners snapped, its reindeer calf is missing and thieves took the presents. Begin it with `!quest begin sleigh`.

1. Chop wood for new runners (80 rounds of Woodcutting).
2. Go and look for the calf on Heim, where someone saw small hoofprints in the snow.
3. Cook gingerbread to tempt the calf out (25 meals).
4. A snowman on the beach asks a riddle with three answers: answer with `!quest answer <number>`. A wrong answer gets you a snowball in the face, and you can try again.
5. Get the presents back from the thieves in tiny hats (defeat 50 enemies, any kind).
6. Bring it all home to the village on Home.

It pays like the other chains (coins, Woodcutting experience and a Tome of Forgetting), a pouch of 10 Christmas Tokens (once per account; if you finished it before v0.9.8.4a, you got yours when the server updated), and gives the **Reindeer Calf**, a pet whose red nose glows (see [[Pets]]), the title **the Sleigh Mender** and the **Mended sleigh**, a decor piece for the [[Village]] where you finish it.

### Chains in the tower's towns

The people in the towns of [[The Tower]] have chains of their own. They are not begun with `!quest begin`: go to the town (`!tower town`) and talk to them with `!tower talk <name>`. Each ends with an item found nowhere else.

| Town | Person | Chain | Reward |
|---|---|---|---|
| Mossgate | Warden Elm | The warden's watch | ![Wardens Thornband](/imgs/items/wardens-thornband.png) Wardens Thornband |
| Mossgate | Bramble | Bramble's remedies | ![Bramble Charm](/imgs/items/bramble-charm.png) Bramble Charm |
| Mossgate | Pip | Where is Nibbles? | ![Holy Hand Grenade](/imgs/items/holy-hand-grenade.png) Holy Hand Grenade |
| Rimeholt | Hilda Embersmith | Hilda's forge | ![Embersmith Band](/imgs/items/embersmith-band.png) Embersmith Band |
| Rimeholt | Old Tove | The old man and the ice | ![Frostbeard Amulet](/imgs/items/frostbeard-amulet.png) Frostbeard Amulet |
| Rimeholt | Ylva | Where is Sir Quacksalot? | ![Rubber Duck](/imgs/items/rubber-duck.png) Rubber Duck |
| Galewharf | Captain Brisa Windlass | Brisa's sails | ![Windlass Band](/imgs/items/windlass-band.png) Windlass Band |
| Galewharf | Tinker Volt | Lightning in a bottle | ![Bottled Lightning](/imgs/items/bottled-lightning.png) Bottled Lightning |
| Galewharf | Tessa | Where is Woolly? | ![Woollys Bell](/imgs/items/woollys-bell.png) Woollys Bell |
| Lingerwick | Mayor Morrow | The war is over | [[Item:Morrows Signet]] |
| Lingerwick | Wick | Lights out | [[Item:Wicks Ghostlight]] |
| Lingerwick | Little Dot | Here, Mittens | [[Item:Lucky Whisker]] |
| Bellowsend | Forgemaster Borin | One ring | [[Item:Borins Only Ring]] |
| Bellowsend | Dagny Cogsworth | Product recall | [[Item:Dagnys Regulator]] |
| Bellowsend | Nugget | Come back, Pebble | [[Item:Pebbles Pebble]] |
| Mistwillow | Gatekeeper Daigo | Forty years at the gate | [[Item:Daigos Thumb Ring]] |
| Mistwillow | Tea Master Oolong | The perfect cup | [[Item:Oolongs Jade Charm]] |
| Mistwillow | Mochi | The cat in the window | [[Item:Beckoning Cat]] |
| Glimmerroot | Warden Lirael | The wrong side of the gate | [[Item:Liraels Silver Band]] |
| Glimmerroot | Tobias Sweep | Swept up wishes | [[Item:Tobias Star Locket]] |
| Glimmerroot | Wren | The smallest star | [[Item:Pocket Star]] |

The rings and amulets among them are on the [[Accessories#Tower town rings and amulets|Accessories]] page.

## Experience books

A quest that would pay experience in a skill you already have at level 999 gives an experience book instead, worth what the quest would have paid: a **Small** book for a daily, a **Medium** one for a quest chain and a **Large** one for a weekly. A book belongs to a group of skills, and you can read it for any skill of its group:

| Book | Skills |
|---|---|
| Combat | Attack, Defense, Strength, Vitality, Ranged, Magic, Healing |
| Gathering | Woodcutting, Mining, Fishing, Farming, Gathering |
| Artisan | Crafting, Cooking, Alchemy |
| Adventure | Slayer, Sailing, Taming |

`!use gathering book fishing`
:   Reads a Gathering book for Fishing.

![Small Gathering Book](/imgs/items/small-gathering-book.png "thumb")

## Stream quests

A stream quest is one goal the whole stream works on together. Every day the streamer is offered three, and starts one from the quest window, a quest board in the world or with `!quest stream start`. Only one runs at a time.

The kinds are: gather wood, ore, fish or wheat, defeat enemies, make things (craft, cook or brew), gain levels, win raids, clear gates, beat two tower bosses together (first clears and bosses fought again both count), and hold waves in hero mode (only once the stream has opened [[Ravebridge]]). The target grows with the number of players in the stream, and there is a time limit of one or two hours.

Done in time, the [[Village]] gets coins (and for a gathering quest, as much again of what was gathered), and everyone who helped shares a pot of coins by how much each added (at least 100 coins each), with 10 loyalty points with the streamer. The player who added the most may find a pet egg. Out of time, the quest simply ends.

## Streamer quests

Streamers can write quests of their own in the quest window, with their own name and description:

- **Bounties** pay each viewer who reaches the target, up to a number of winners the streamer sets. Up to three run at once.
- **Stream goals** are worked on by everyone together. The reward is shared by how much each viewer added, and an item reward goes to the top helpers. A stream goal takes the stream quest's place while it runs.

The reward is set aside when the quest is posted: coins from the village treasury or one of the streamer's characters, items from the stash or a character, and loyalty points from a weekly budget of 2,500. Whatever is left when the quest ends goes back where it came from. A quest runs for 10 minutes to 7 days. `!quest` shows the streamer's quests running on the stream, with your own progress on the bounties.

## The village's stories

The streamer, as the village's leader, has stories of their own in the quest window's Village tab. Viewers do the work: kill, bring items with `!quest give`, gather (gatherers sometimes find the story's things, and the finder is named in chat), fill the stream with players, or win raids and dungeons. The streamer talks to the people and makes the choices, or lets chat vote with `!quest vote`. One story runs at a time, and the helpers share the coins at the end.

| Story | Where it starts | What it opens |
|---|---|---|
| The sleeping runestone | The runestone in the Ironhill cave | A blessing chosen for the village for good: +5% combat, crafting or gathering experience; the title the Runebreaker |
| Insufficient bananas | The monkey chief at the banana island's jetty | The [[Mangrove]] island, +5% fishing and gathering experience, the title the Monkey Friend |
| The road west | The awakened runestone (after The sleeping runestone) | [[Ravebridge]] |

Each story also gives the village a decor piece.

## The quest tracker

The stream quest, the village story's step (with chat's votes) and the streamer's goals and bounties are always on screen in the quest tracker. **F7**, or the button in the quest window's header, shows or hides it. You can move it, fold it, and pick its background, text size and what it shows under Settings.

## Achievements and titles

Achievements are lifetime milestones counted by the same tracker as quests, with nothing to accept. Most have three tiers (bronze, silver and gold), and every tier earns a title. Finished quest chains earn titles too.

| Achievement | Counts | Titles |
|---|---|---|
| Woodcutter | Rounds of Woodcutting | the Woodcutter, the Lumberjack, the Forest's Bane |
| Miner | Rounds of Mining | the Miner, the Prospector, the Earthshaker |
| Angler | Rounds of Fishing | the Angler, the Master Angler, the Fisher King |
| Farmer | Rounds of Farming | the Farmer, the Green Thumb, the Harvest Lord |
| Forager | Rounds of Gathering | the Forager, the Herbalist, the Wildwalker |
| Slayer | Enemies defeated | the Brave, the Slayer, the Unstoppable |
| Raider | Raids (breaks) won | the Raider, the Raid Leader, the Warlord |
| Delver | Gates (dungeons) cleared | the Delver, the Dungeon Diver, the Abyss Walker |
| Crafter | Items crafted | the Crafter, the Artisan, the Master Smith |
| Cook | Meals cooked | the Cook, the Chef, the Grand Chef |
| Alchemist | Potions brewed | the Brewer, the Alchemist, the Philosopher |
| Quester | Daily quests finished | the Helpful, the Adventurer, the Legend |
| Helper | Stream quests helped | the Team Player, the Village Hero, the Pillar of the Stream |
| Generous | Decor given to the village | the Kind, the Generous, the Patron |
| Ferryman | Guests carried in your own boat | the Ferryman, the Sea Captain |
| All-rounder | Your lowest skill reaching 50, 200 and 999 | the Well-Rounded, the Master of All, the Maxed |
| Storyteller | Quest chains finished (1, 3, 5) | the Curious, the Storyteller, the Living Saga |
| Climber | How high you have climbed in [[The Tower]] | the Climber, the Spire Walker, the Bane of Viridia and on |
| Last Blow | Last blows on a tower floor boss (1, 3, 10) | the Finisher, the Last Word, the Curtain Call |

The bot tells chat when a player earns an achievement. Streamers can turn those messages off under Settings > Bot > Messages > Achievements; players still earn the achievement and its title, and see it with `!achievements`.

A few achievements are hidden and only show once you have them. They are for the sillier things that happen in Ravenfall.

**Streamers** can also earn titles by updating quickly: the first stream in the world on a new version earns **the Trailblazer**, and every stream that starts on it within ten minutes of the release is an **Early Bird**. Both have higher titles for doing it again (the Pathfinder and the Vanguard, the Dawn Patrol and the Ever Ready). The village's stories give the streamer titles too.

Pick the title you wear with `!title`. It shows on your name tag in the game.

## On the website

The [quests page](/quests) shows your quests for today, the chains, your achievements and your stream's stories.

See also: [[Winter festival]], [[Village]], [[The Tower]], [[Skill trees]], [[Battle pets]], [[Commands]]
