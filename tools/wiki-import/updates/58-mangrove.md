---
title: Mangrove
date: 2026-12-02T14:08:00Z
summary: New page: the banana island (Mangrove): how the stream opens it, the monkeys and their banana pile, treasure digging, the regatta, the pirate raid, bananas and mangoes
categories: Ravenfall
aliases: Banana island; Mangrove island
---
Mangrove, the banana island, lies north east of Home. A sign floats over it saying *insufficient bananas*, and the stream has to open it before anyone can go there. Once it is open it is a training island for every level, with monkeys, a banana pile to keep full, pirate treasure to dig up, a boat race for [[Boats|own boats]] and a pirate raid to fight off.

Sail there with `!sail mangrove`.

## Opening the island

The island opens through the streamer's story *Insufficient bananas*, one of the village stories in the quest window (see [[Quests]]). The streamer talks to the monkey chief on the jetty, and the viewers do the work:

1. Find 25 wild bananas while gathering.
2. Have 5 players in the stream at once.
3. Bring 150 Raw Sprat (`!quest give`).
4. Win two raids.
5. Name the chief: Bonzo, Sir Bananas or Kevin. The streamer picks, or lets chat vote with `!quest vote`.

Finishing it opens the island for the stream, gives the village 5% more Fishing and Gathering experience, and gives the streamer the title *the Monkey Friend* and a statue of the chief for the village.

## Training on Mangrove

Mangrove is open to every level, and everyone gets the full island experience there, plus 10% on top. While the banana pile is abundant (see below) the island gives 5% more again.

Bananas and mangoes grow only here:

| Picture | Item | How |
|---|---|---|
| ![Banana](/imgs/items/banana.png) | Banana | Gathering 1, only on Mangrove |
| ![Mango](/imgs/items/mango.png) | Mango | Gathering 15, only on Mangrove |
| ![Suuuuper Juicy Mango](/imgs/items/suuuuper-juicy-mango.png) | Suuuuper Juicy Mango | A rare find while gathering on Mangrove |

## The monkeys and the banana pile

A troop of monkeys lives in the palms and stilt huts, and the chief stands on the jetty under the name the stream gave him. Now and then a monkey runs up to someone training on the island, snatches something and runs off, and the player chases it. It is only a show: nothing ever leaves your inventory.

The sign over the island shows the monkeys' banana pile. They eat about 600 bananas an hour. Every gathering round on the island adds one, and viewers can feed them their own bananas.

| Pile | Sign | Monkeys |
|---|---|---|
| 700 and more | abundant bananas | happy, steal rarely; 5% more experience on the island |
| 300 to 699 | sufficient bananas | steal now and then |
| 100 to 299 | barely sufficient bananas | steal more often |
| under 100 | insufficient bananas | grumpy, steal often |

The pile holds at most 1,000 bananas.

`!banana`
`!bananas`
:   Shows how the pile stands.

`!banana feed <amount>`
:   Gives the monkeys that many of your own bananas (10 if you leave the amount out). Each banana adds 5 to the pile.

`!banana golden`
:   Gives the monkeys a Golden Banana: 250 to the pile, and the whole troop cheers.

## Pirate treasure

The island's pirates sometimes drop a torn treasure map when they fall, and very rarely a fish caught on the island comes up with one. A red X then appears on a beach or in the shallows, and the finder walks over to dig. Anyone else on the island can help: the more diggers, the faster the chest comes up (one digger takes 40 seconds, four take 10). When it is up, everyone who dug gets coins by their combat level and one roll on the island's treasure table:

| Chance | Find |
|---|---|
| 50% | 3 to 10 Bananas |
| 20% | 2 to 4 Banana Bread |
| 19% | 1 or 2 Banana Splits |
| 8% | a Golden Banana |
| 2% | the Bananarang |
| 1% | the Monkey Pet |

Diggers sometimes find a new flag for their boat, more rarely a figurehead (see [[Boats]]). There is one map at a time, and a few minutes between maps.

`!dig`
:   Joins the dig while a treasure is waiting. You have to be on Mangrove.

## The regatta

A boat race twice round the island for everyone with an own boat equipped. Your boat comes to the start line wherever you are, and you go back to where you were afterwards. A race needs at least two boats and takes up to 12. The sign-up is open for 90 seconds, and after a race the boats need ten minutes before the next one.

Speed comes from your boat and Sailing level, but the race is evened out: a big boat is faster, not unbeatable. Along the way there are mystery bottles (a tailwind, a cannonball for the boat ahead, a banana peel to drop behind you, a barnacle shield), reefs and floating wreckage. The boats at the back get the better bottles.

Places pay coins and Sailing experience, more for the higher places and the higher Sailing levels. The winner gets a new sail for their boats, the rest of the podium sometimes, the other finishers now and then. Pet eggs turn up for the podium too. Best times and wins go on the board at the jetty.

`!regatta`
:   Joins the regatta, or opens the sign-up if none is open.

`!regatta leave`
:   Drops out.

`!regatta start`
:   Starts the race now. Streamer and moderators only.

### Meddling from chat

Players who are not racing can mess with the race:

`!regatta keg [racer]`
:   Lobs a powder keg in front of a racer. The boat that hits it spins round.

`!regatta wind [racer]`
:   Fills a racer's sails with a tailwind. A racer gets chat's wind at most twice a race.

`!regatta swim [racer]`
`!regatta propeller [racer]`
:   Free pranks that only look silly: the racer goes overboard and swims ahead towing the boat, or becomes its propeller.

`!regatta kraken`
:   Wakes the Kraken under the leader, once a race. Streamer and moderators only.

Without a name, a keg or wind goes to a random racer and is free once a minute; sooner than that it costs 500 coins. Aimed at a racer it costs 2,000 coins, doubling with each aimed one you send in the same race (up to 8,000). A paid one tells you the price first, and you send the same command again within 30 seconds to pay. Half of every paid meddle goes into a prize pot that the podium shares. Racers cannot meddle until the race is over.

## The pirate raid

Pirates want the bananas too. When the pile is big (650 or more) and people are on the island, a pirate ship now and then anchors off the south beach, and three waves of pirates row ashore and go for the pile. The streamer or a moderator can also call them with `!pirates`. After a raid they stay away for half an hour.

Everyone on the island training a combat skill fights them by themselves. The streamer can click the raid's bar to take their own character by hand and defend the village in [[Hero mode]].

- **Held**: the defenders share the pirates' chest (coins and items, sometimes a pet egg), and earn the pirates' black sails and skull flag for their boats.
- **Lost**: when eight pirates get through to the pile, or no defender is left standing, the pirates carry off half the pile.

`!pirates`
`!pirate`
:   Calls the pirates' raid. Streamer and moderators only.

## Banana and mango items

| Picture | Item | What it is |
|---|---|---|
| ![Banana Bread](/imgs/items/banana-bread.png) | Banana Bread | Food, [Cooking](/wiki/Cooking) 60: Banana, Flour, Sugar, Eggs. Can burn. |
| ![Banana Split](/imgs/items/banana-split.png) | Banana Split | Food, Cooking 320: Banana, Milk, Chocolate, Sugar |
| ![Mango Smoothie](/imgs/items/mango-smoothie.png) | Mango Smoothie | Food, Cooking 40: Mango, Milk, Sugar |
| ![Mango Salsa](/imgs/items/mango-salsa.png) | Mango Salsa | Food, Cooking 110: Mango, Tomato, Onion, Coriander |
| ![Mango Tart](/imgs/items/mango-tart.png) | Mango Tart | Food, Cooking 200: Mango, Flour, Butter, Sugar, Eggs. Can burn. |
| ![Golden Banana](/imgs/items/golden-banana.png) | Golden Banana | From treasure. Feed it to the monkeys with `!banana golden`. |
| ![Bananarang](/imgs/items/bananarang.png) | Bananarang | A bow, from treasure. It always comes back. |
| ![Monkey Pet](/imgs/items/monkey-pet.png) | Monkey Pet | A [pet](/wiki/Pets), from treasure |

See also: [[Islands]], [[Boats]], [[Hero mode]], [[Quests]], [[Resources]].
