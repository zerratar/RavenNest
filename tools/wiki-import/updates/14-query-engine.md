---
title: Query engine
date: 2026-12-13T12:00:00Z
summary: v0.9.8.4a: the players table's tower part, tower town and auto joins, and the new mangrove table (the banana pile, pirate raids, treasure hunts). v0.9.8.3a: damage per second (players Combat columns and the new meters table), the weather table's Snow and Blizzard, Snowfall and SnowCover. Before that, new page: the game's local web API for stream overlays, every table and column, brought up to v0.9.8 (tower, gates, breaks, battle pets, quests, Ravebridge, weather, equipment)
categories: Ravenfall
aliases: Query server; Overlay API; Query Engine API
---
The **query engine** is a small web API the game runs on your own computer. Stream overlays and tools ask it for the game's data with a simple SQL query and get JSON back. It only answers on your computer (or your network, if you set the address that way); nothing goes to the internet.

It is on by default. The [settings](/wiki/Settings) turn it off and on (Game tab, Stream overlays: **Query engine**) and set where it listens (**Query engine address**, `localhost:8888/ravenfall/` by default). A change applies when the game reloads.

## Asking it something

Put the query after the address, in a browser or from your overlay:

```
http://localhost:8888/ravenfall/select * from tower
```

You can also send the query as the body of a POST request to the address. The answer is JSON: one object when one row comes back, a list when there are more, and `{}` when there are none. To always get a list, set `queryEngineAlwaysReturnArray` to `true` in `game-settings.json` in the game folder.

What a query can do:

- `select * from players` for every column, or name the columns: `select name, training from players`
- `select boss from dungeon` gives the whole group (`boss.name`, `boss.health` and the rest)
- `where`: `select name from players where stats.combatlevel > 100 and indungeon = false`
- `order by`: `select name, stats.combatlevel from players order by stats.combatlevel desc`
- `limit` and `offset`: `select name from players limit 10 offset 20`
- `count(*)`: `select count(*) from players where intower = true`
- `as` renames a column: `select name as who from players`

Column names are not case sensitive. Names with a dot come back nested: `boss.health` is `"boss": { "health": ... }`. A misspelled table or column gets an error that suggests the closest name. `select * from tables` lists every table with its columns.

## Tables

### players
Every character in the game, one row each. `observed` has the same columns for the character the camera follows.

| Column | What it is |
|---|---|
| Id, Name | The character |
| Training | The skill it trains |
| TaskArgument | What it trains on (the tree, the ore, the fish) |
| Island | The island it is on |
| Sailing, Resting, RestedTime | On the ferry, in the onsen, rested time left in seconds |
| InArena, InDuel, InDungeon, InRaid | Taking part in one of these |
| Away | Where it is away: Tower, Dungeon and the like, empty when on the islands |
| InTower, InTowerTown, TowerFloor | In [the tower](/wiki/The_Tower), in its town, the floor it is on |
| TowerPart, TowerStep | The part of the floor it is on (1 to 10) and the climb's step counted from floor 1, part 1; 0 in a tower town or outside the tower (from v0.9.8.4a) |
| TowerTown, TowerTownFloor | The tower town it is in, such as Mossgate, and that town's floor; empty and 0 elsewhere (from v0.9.8.4a) |
| AutoJoin.Dungeon, AutoJoin.Raid | Dungeons and raids it still joins by itself: -1 for always, 0 for off (from v0.9.8.4a) |
| AutoJoin.Tower, AutoJoin.Rest | Whether `!auto tower` and auto rest are on (from v0.9.8.4a) |
| InRavebridge | On [Ravebridge](/wiki/Ravebridge) |
| Title | Its [quest](/wiki/Quests) title, such as "the Lumberjack" |
| Clan | Its clan's name |
| Pet.Name, Pet.Species, Pet.Level | The [battle pet](/wiki/Battle_Pets) that is out |
| Pets | How many battle pets it has |
| Combat.DPS, Combat.HPS | Damage and healing per second right now; 0 once it has done nothing for 10 seconds (from v0.9.8.3a) |
| Combat.TotalDamage, Combat.TotalHealing | All its damage and healing this session |
| Combat.BiggestHit, Combat.BiggestHeal, Combat.Kills | Its biggest hit and heal, and how many monsters it has killed this session |
| Coins | Its coins |
| CommandIdleTime | Seconds since its last chat command |
| Stats.CombatLevel | Its combat level |
| Stats.*skill*.Level, .CurrentValue, .MaxLevel, .Experience | Every skill, such as `Stats.Woodcutting.Level` |

### dungeon
The dungeon now, one row. Since v0.9.8 dungeons are tower gates ([dungeons](/wiki/Dungeons)).

| Column | What it is |
|---|---|
| Started, SecondsUntilStart | Running; seconds until it starts |
| Name | Its name, such as "A B-rank gate to the Ice Vault" |
| Room | The room the group is in |
| Players, PlayersAlive, Enemies, EnemiesAlive | The fighters and the monsters (the guardian not counted) |
| Elapsed | Seconds since it started |
| Count | How many dungeons this session |
| Boss.Name, Boss.Health, Boss.MaxHealth, Boss.HealthPercent, Boss.CombatLevel | The guardian; name and level are known before it comes out |
| InBossFight | The guardian fight is on |
| IsGate | It is a tower gate |
| Gate.Rank, Gate.Goal, Gate.Red, Gate.Level | Its rank (E to S), goal (Boss, Race, Vault, Escort, Waves), whether it is a red gate, its level |
| Gate.Phase | Loading, Waiting, Fighting, Boss or Over |
| Gate.Wave, Gate.Waves | The wave now and how many there are |
| Gate.ChestsOpened, Gate.Chests | A vault's chests |
| Gate.RaceSecondsLeft, Gate.RedSecondsLeft | A race's clock, a red gate's clock |
| Progress | The panel's line: "Room 2 of 4", "Guardian, 5:51", "Room 1 of 4, Wren 95%" |

### raid
The raid now, one row. Since v0.9.8 raids are breaks from the tower ([raids](/wiki/Raids)).

| Column | What it is |
|---|---|
| Started, Players, TimeLeft | Running, raiders, seconds left |
| Count | How many raids this session |
| Name | Its name, such as "A E-rank break: Old Rotbelly" |
| Boss.Name, Boss.Health, Boss.MaxHealth, Boss.HealthPercent, Boss.CombatLevel | The guardian or raid boss |
| Boss.Island | The island it is on |
| IsBreak | It is a break |
| Break.Rank, Break.Stage, Break.Calm | Its rank, how far it has spread, whether it is still calm |
| Break.SpreadIsland | The island it spread to, if it did |
| Break.Elapsed | Seconds since it came out |

### tower
The stream's climb of [the tower](/wiki/The_Tower), one row.

| Column | What it is |
|---|---|
| Phase | Closed, Loading, Open, Countdown or Fight |
| Floor, Part, Label | The part the stream is on: "Floor 4, part 5" |
| Step, Steps | The same counted through the whole tower, and how many parts there are |
| Name, Level | The part's name and the level it is made for |
| IsFloorBoss | Its guardian is the floor's boss |
| AllCleared | The stream has cleared the whole tower |
| SecondsLeft | Seconds left of a boss countdown or fight |
| PlayersOnFloors, PlayersInTown | Characters on the tower's floors and in its town |
| Town | The town the stream can visit |
| Sigils.Have, Sigils.Need | The sigils gates have brought for this part |
| Boss.Name, Boss.Health, Boss.MaxHealth, Boss.HealthPercent, Boss.CombatLevel | The part's guardian (health during a fight) |

### pets
The battle pets that are out, one row each.

| Column | What it is |
|---|---|
| Id, Name | The pet |
| OwnerId, Owner | Its owner |
| Species, Stage | What it is at its evolution, and the evolution (0 to 2) |
| Role, Element, Tier | Its role, element and tier |
| Level, Experience | Its level |
| Health, MaxHealth, KnockedOut | In a fight |

### meters
The meters of the current or last dungeon run and tower boss fight, one row per player who did something in it, as the meters window shows them (from v0.9.8.3a). A fight that has not run this session has no rows.

| Column | What it is |
|---|---|
| Fight | `dungeon` (a gate) or `tower` (a boss fight) |
| Title, Running, Seconds | The fight's name, whether it still goes on, and how long it has lasted |
| PlayerId, Player, Style | The player and how they fought: Melee, Ranged, Magic or Healing |
| Damage, Healing, Taken | Their damage, healing and damage taken in the fight |
| DPS, HPS | Damage and healing per second over the fight |
| DamageShare | Their share of the group's damage, in percent |

For the top damage dealer of a boss fight: `select player, dps from meters where fight = 'tower' order by dps desc limit 1`

### equipment
What every character wears, one row per item.

| Column | What it is |
|---|---|
| Id, ItemId | The item and its kind |
| PlayerId, Player | Who wears it |
| Name, Type, Category | The item, such as Amulet, TwoHandedSword |
| Skin | The look it wears, if any |
| Enchanted | It is enchanted |

### streamquest
The stream's [quest](/wiki/Quests), one row while one runs.

| Column | What it is |
|---|---|
| Text | "Chop 600 wood" |
| Objective, Amount, Progress, Percent | What counts, the goal, how far, and how far as 0 to 1 |
| MinutesLeft, TimeLeft | Time left as minutes and as text |
| Helpers, TopHelper | How many helped, and who helped most |
| Reward | What it pays |

### bounties
The streamer's quests (bounties) that run now, one row each: Id, Name, Text, Amount, Progress, Winners, Claimed, Helpers, Reward.

### ravebridge
[Ravebridge](/wiki/Ravebridge), one row: Active, Unlocked, Players, Hero (the streamer's character when it is there), SecondsLeft.

### weather
The weather over the islands, one row: Current and Coming (Clear, Fair, Cloudy, Overcast, Rain, HeavyRain, Thunderstorm, and Snow or Blizzard during the [[Winter festival]]), Enabled, Rain, Storm and Wetness (0 to 1), Snowfall (how hard it snows, 0 to 1 for a blizzard) and SnowCover (how much snow lies on the islands, 0 to 1; counted even with the Snow cover setting off).

### mangrove
The banana island ([Mangrove](/wiki/Mangrove)), one row (from v0.9.8.4a):

| Column | What it is |
|---|---|
| Bananas, BananasMost, BananaMood | The bananas on the pile, the most it holds, and the monkeys' mood (Insufficient, Barely, Sufficient, Abundant) |
| Pirates.Running, Pirates.Phase | A pirate raid under way, and where it is: Coming, Fighting or Breather |
| Pirates.Wave, Pirates.Waves, Pirates.Left, Pirates.Kills | The wave now and how many there are, pirates still to beat in this wave, pirates beaten |
| Pirates.Through, Pirates.ThroughToLose | Pirates that reached the pile, and how many it takes to lose the raid |
| Pirates.SecondsLeft, Pirates.Hero | Seconds until the ship lands or the next wave; the streamer's character when it defends the island by hand |
| Treasure.Running, Treasure.Finder | A treasure hunt under way, and who found the map |
| Treasure.Diggers, Treasure.Digging, Treasure.Progress | Who joined with `!dig`, who digs now, and how far the dig is (0 to 1) |

### The others
- **session**: Authenticated, SessionStarted, TwitchUserName, Players, GameVersion, SecondsSinceStart
- **village**: Name, Level, Tier, Boost
- **multiplier**: the exp multiplier: EventName, Active, Multiplier, Elapsed, Duration, TimeLeft, StartTime, EndTime
- **ferry**: Destination, Boost.IsActive, Boost.RemainingTime, Players, Captain.Name, Captain.SailingLevel
- **islands**: Name, Players, Level.Skill, Level.Combat
- **items**: every item in the game
- **redeemables**: what can be redeemed, and its cost
- **settings**: the game's settings
- **tables**: every table and its columns
