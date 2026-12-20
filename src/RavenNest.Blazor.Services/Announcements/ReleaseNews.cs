using System;
using System.Collections.Generic;

namespace RavenNest.Blazor.Services.Announcements
{
    /// <summary>
    ///     News that ships with the server: a post written ahead of a release, put on the site by itself once the game
    ///     version it is about is out (<see cref="AnnouncementService.SeedReleaseNews"/>).
    /// </summary>
    /// <remarks>
    ///     A post goes in once, the first time the server sees the game at <see cref="ReleaseNewsPost.Version"/> or
    ///     newer (the release watcher updates that from GitHub), so a server deployed ahead of the release does not show
    ///     it early. After that it is an ordinary post: it can be edited, unpinned or deleted in the admin panel, and a
    ///     deleted one does not come back (the ids that went in are kept beside the posts). Discord is still sent by
    ///     hand from the admin panel, as for every post.
    /// </remarks>
    public static class ReleaseNews
    {
        public static readonly IReadOnlyList<ReleaseNewsPost> Posts = new[]
        {
            new ReleaseNewsPost
            {
                Id = new Guid("3f2b9c1e-7a4d-4e58-9b0c-097a0f1d2e01"),
                Version = new Version(0, 9, 7),
                Pinned = true,
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.7: the new combat, the tower, battle pets and gear for your role",
                    Summary = "Fights now come down to roles, elements and the skills you choose. Streams can climb a tower together, floor by floor, battle pets fight at your side, and your gear and outfit follow your role. Here is what changes for you and how to start.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"Your character keeps everything it has: levels, items, coins, all of it. What changes is how a fight plays out, and three ideas cover most of it.

**Roles.** What you train and what you wear decide your part in a fight. Defense and heavy armor hold the enemy's attention, Healing keeps the others standing, and everyone else deals the damage. Enemies hit whoever worries them most, so a tank in front matters, most of all against bosses.

**Elements.** Many enemies now strike with fire, ice, lightning or poison, and each has a weakness. Gear can carry element damage and resistances, and gems in your gear's sockets add more. Bring fire against ice and you hit harder; resist what an enemy throws and you take less.

**Skills.** Your levels give you skill points to spend in skill trees. Passives always count, and the active skills in your loadout are used by your character on its own in fights. Each tree ends in three capstones and you pick one. Gatherers and crafters have trees of their own (Gathering and Artisan), and so do tamers (Beastmaster). There is nothing to type during a fight: plan a build on the website or in chat, and your character fights with it.

## Health is now Vitality

The Health skill is called Vitality now (`!train vitality`, and `!train health` still works). Your health is 8 per Vitality level plus what your armor adds, so the numbers look different from before. Nothing was taken away.

## The tower

A climb for the whole stream: `!tower` takes you in. The tower stands in the sea south of Home, and you can sail there with `!sail tower` to see your stream's best climbers carved in stone. It has floors, each a world of its own with a town, and every floor has parts. A part has objectives that count by themselves while the stream plays (its monsters defeated, materials gathered wherever you train, hidden things found) and then a guardian: a mini boss, or the floor boss on a floor's last part, which opens the next floor. The first {top} floors are open, and more come with later updates.

Every floor asks for higher levels than the one below, and pays more for the climb: 5% more experience for every floor, never less than your island would pay, and Slayer experience from every guardian you help defeat. The fights follow the group: more players, or stronger ones, meet tougher monsters and guardians, and a small stream meets smaller ones.

Every floor's town has people to talk to, quests of your own and a campfire to rest at. The streamer or a moderator decides when to fight the guardian and when to climb on, or the players in the tower vote: `!tower boss`, `!tower climb`, `!tower close`. A part your stream has cleared stays open: `!tower part 3` takes you back there to train while the climb goes on. The tower panel has a map of the floor (`!tower map`). `!tower leave` takes only you out, any time.

## Gear for your role

Thirteen lines of class gear, from Mage robes and Healer vestments to Tank plate, Rogue leathers and Beastmaster furs, crafted from Linen (woven from Flax, a new crop) and Leather (tanned from Hide you find while fighting). `!equip tank`, `!equip mage` or `!equip healer` dresses you for a role, and your outfit follows what you train: robes for Magic, plate for Defense, whatever you like for Fishing. `!outfit` shows and pins it.

## Rare finds

The hardest bosses hide rare things: Dark Fortress weapons, armor looks and helmets, and for the strongest players five Legendary weapons, each with a power of its own, in the [Hall of Legends](/legends). And now and then a piece of gear with **Substitution**, or a **Shadowstone** gem: when a boss's slam or spit lands, you might vanish in a puff of smoke or slip out as a shadow and take no damage at all.

## Battle pets

Pick a first pet with `!pets starter fox` (damage), `bear` (tank) or `fawn` (healer), tame creatures you fight with `!tame bunny`, and hatch eggs from quests, raids, dungeons and the tower with `!pets hatch`. A pet that is out fights beside you, levels up and evolves. `!pets` shows yours.

**Taming** is a new skill, and it trains by itself while a battle pet is out: it gets a quarter of the experience of whatever you train (a tenth once it has caught up with that skill), and every `!tame` try adds more. Taming decides which creatures you can tame, how high your pets can level, how many pets your stable holds and when they can evolve, and its levels add skill points for the Beastmaster tree.

**The Rookery** is a new clan skill for clans of level 20 and up. Nobody has to do anything for it: it grows from the time the clan's members have a battle pet out, and it gives their pets up to 50% more experience, faster hatching eggs, evolutions that take fewer gems, and one more stable place at level 100 and another at 300.

## Your character page

The Equipment tab shows your character in 3D in what it wears, with a card that compares every piece and your outfits per skill. The Inventory tab is grouped by kind, with big or small tiles, or everything at once.

## Auto join for patrons

Patrons now get free auto joins every day, and a discount on every paid one after that:

- Mithril: 6 raids and 4 dungeons free a day, then 10% off
- Rune: 10 raids and 7 dungeons free, then 20% off
- Dragon: 15 raids and 10 dungeons free, then 30% off
- Abraxas: 20 raids and 14 dungeons free, then 40% off
- Phantom: 25 raids and 18 dungeons free, then 50% off

Anyone can cap what auto join spends in a day with `!auto limit 50k` (or on the dashboard, which also shows what auto join cost you today and this week). Coins belong to your account, so the free joins and the limit are shared by all your characters. Auto join also leaves players in the tower or on Ravebridge where they are; `!raid join` still takes them along if they want to go.

## Commands to try

- `!tree` shows your skill points and loadout, `!learn cleave` spends them, `!respec` gives them back
- `!gems` lists your gems and what they do, `!socket rune sword ruby` puts one in
- `!equip tank` and `!outfit` for your role's gear
- `!pets` and `!tame` for battle pets
- `!tower` for the tower, `!sail tower` to visit it
- `!auto limit 50k` caps what auto join spends in a day, `!auto limit` shows what it spent

## Read more

- [How combat works](/combat)
- [Skill trees and the build planner](/skill-trees)
- [The tower](/tower)
- [Battle pets](/pets)
- [Hall of Legends](/legends)
"
                }
            },
            // v0.9.8.0a (published 2026-12-02 16:07Z): written after the fact on 2026-12-04, when the owner noticed
            // no news had gone up since 0.9.7. Not pinned: newer releases come first (the owner, 2026-12-04).
            new ReleaseNewsPost
            {
                Id = new Guid("8c41d7a2-5e3b-4f19-a6d0-098a0f1d2e01"),
                Version = new Version(0, 9, 8),
                Released = new DateTime(2026, 12, 2, 16, 7, 59, DateTimeKind.Utc),
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.8: gates, breaks, three new tower floors and dual wielding",
                    Summary = "Dungeons and raids now come out of the tower: gates to clear and breaks to stop. The tower gains three floors, beaten bosses come back for rematches, you can hold a weapon in each hand, and skill trees, Legendaries and auto join are much easier to reach.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"Everything you have stays as it is. This update ties the world to the tower: what your stream reaches up there decides what opens down here.

## Gates (dungeons, reworked)

Dungeons are now **gates**: rifts from the tower floors your stream has reached, opening as portals on the islands. A gate looks like its floor, has that floor's monsters, and one of the floor's guardians that your stream has already beaten waits at the end. Join with `!dungeon` as before.

- **Ranks E to S**, by level. The players who are around pick the rank, and your stream's climb caps it, so climbing higher opens better gates.
- **Goals**: fight through to the guardian, hold out against waves, race the clock, open a vault's chests, or walk a lost villager home alive. Each has something extra to earn.
- **Red gates** (about one in twelve) let nobody out until the guardian falls, with stronger monsters and better loot.
- **Sigils**: every fifth part of the tower and each floor boss asks for its floor's sigils, and cleared gates bring them back.

## Breaks (raids, reworked)

Raids are now **breaks**: a gate's guardian and a horde of its floor's monsters burst out onto an island. Join with `!raid`. While a break stands, its monsters go for anyone on that island and the village loses its bonus. It grows every five minutes and spreads to a second island after ten. A gate nobody goes into breaks too. While the whole stream is up in the tower, a break stays quiet. Streamers can turn breaks off in Settings > Game > World.

## The tower

- **Three new floors**: the haunted **Dread Citadel** (town: Lingerwick), the **Emberforge Deeps** inside a volcano (Bellowsend) and the **Moonblossom Keep** under the cherry trees (Mistwillow). Each has six different places to fight through and three new town stories.
- **Know your floor**: `!tower info` says what the floor's monsters deal, how much of that resistance you have, and what they are weak to.
- **Rematches**: beaten bosses come back after a while. Go to their part and use `!tower boss`. The **Tower Boss Scroll** calls every beaten boss back at once (`!tower scroll`).
- **Records**: every won boss fight is timed. `!tower records` shows your stream's fastest kills beside the world's.
- **`!auto tower on`** takes your character along whenever someone in the stream climbs. It is free.
- **Keepsakes**: beating a floor's boss gives the streamer's village decor pieces from that floor for good.
- The tower has its own music, and its camera now takes turns with the world when players are in both.

## Dual wielding

Learn **Twin Blades** in the Attack tree, then `!equip offhand <sword or axe>`. You swing 25% faster with lighter blows, for about the damage of a two-handed weapon. **Off-hand Mastery** and **Twin Strike** make the second weapon count for more.

## Bonds

Some gear is stronger together. Wear both pieces of a bond and it wakes an extra power. The first two: **Hellfire Bastion** (the Hellhorn Mace with the Spiked Bulwark), and the **Honest Edge**, from the Golden and Silver Axes. Get the axes from a new quest at the hot spring on Kyo (`!quest begin honest`), and be honest.

## Balance, after your feedback

- **Skill trees open sooner**: tiers at skill level 1, 60, 180 and 350, endings at **500**, and at 999 you master your ending. A point every 25 combat levels after 1,000, and everyone got a **free respec**.
- **Legendaries from level 666**, growing with your level until 950.
- **Tower rings and amulets work for every class**, and classes are closer in groups.
- **New skills**: Sweeping Strike and Thousand Cuts in the Attack tree, Charge and Lunge to close the distance.
- A ring of light at your feet when a combat skill reaches 250, 500, 750 or 999.

## Auto join is cheaper

Auto join now costs by level: 5 coins per combat level for a dungeon and 3 for a raid, at most 2,500 and 1,500. A level 100 character pays 500 and 300. Patrons get many more free auto joins a day, and from Dragon up every auto join is free. `!auto limit` shows your own prices.

## Also new

- **Our own wiki** at [ravenfall.stream/wiki](/wiki), with prices, stats and recipes filled in from the game.
- **Strange doors** (`!quest begin whatsnew`): the barkeep's short quest through what is new.
- Recipes that make more than one now do, every tower monster fights back, the banners at the top no longer pile up, bits and subs count for loyalty again, and Cabbage can be farmed.

## Commands to try

- `!dungeon` and `!raid` for gates and breaks
- `!tower info`, `!tower boss`, `!tower scroll`, `!tower records`
- `!auto tower on`
- `!equip offhand <weapon>`
- `!quest begin honest`, `!quest begin whatsnew`

## Read more

- [The tower](/tower)
- [Skill trees and the build planner](/skill-trees)
- [How combat works](/combat)
- [The wiki](/wiki)
"
                }
            },

            // v0.9.8.1a (published 2026-12-02 18:42Z), the hotfix; written 2026-12-04.
            new ReleaseNewsPost
            {
                Id = new Guid("8c41d7a2-5e3b-4f19-a6d0-098a0f1d2e02"),
                Version = new Version(0, 9, 8, 1),
                Released = new DateTime(2026, 12, 2, 18, 42, 13, DateTimeKind.Utc),
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.8.1: a quick hotfix",
                    Summary = "Tower floor 4 no longer gets stuck on parts 4 and 8, items with a skin can be equipped by name again, and gems in an off-hand weapon count in full.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"A quick fix for 0.9.8, thanks to your fast reports.

- **Tower floor 4 no longer gets stuck.** On parts 4 and 8 (the Wall Walk and the Warrens in the Wall) the group walked into a walkway with no monsters, and nothing came back. You now train in the last room with monsters, and the walkway opens when the guardian is called.
- **Items with a skin work by name again.** `!equip`, `!equip offhand`, enchanting, gems and more could not find an item with a skin on it.
- **Gems in an off-hand weapon count in full**, like a shield's. An Onyx in your off-hand gives its full 4% life steal.

On the website: you can put a one-handed sword or axe in your off-hand from the Equipment tab, and climber titles are given again.
"
                }
            },

            // v0.9.8.2a (published 2026-12-04 18:14Z); written the same day, after the release.
            new ReleaseNewsPost
            {
                Id = new Guid("8c41d7a2-5e3b-4f19-a6d0-098a0f1d2e03"),
                Version = new Version(0, 9, 8, 2),
                Released = new DateTime(2026, 12, 4, 18, 14, 46, DateTimeKind.Utc),
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.8.2: pet skills, gem sockets, tower records and a thank-you",
                    Summary = "Battle pets learn more skills, only the weapon in your hands counts, two-handed weapons get twice the gem sockets, tower world records go up on the website, and the community gets a thank-you. Plus fixes for what you reported on Discord.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"A small update with fixes for what you reported on Discord, and a few new things.

## New

- **Battle pets learn more skills.** Every pet now learns 8: one at each evolution, by its role, and three late ones for every pet (Second Wind at pet level 200, Shake It Off at 300, and a burst of its element at 400). Pets already past those points learn them right away.
- **Only the weapon in your hands counts.** A bow's gems and stats count when you train Ranged, a staff's for Magic or Healing, and melee weapons, the off-hand and the shield in melee. Armor, rings and amulets count as before.
- **Two-handed weapons, staves and bows have twice the gem sockets** (2, 4 and 6), as many as a one-handed weapon and a shield together.
- **Tower world records** on [the records page](/tower/records): every boss's fastest kills with the whole team, and the fighters who did the most damage per second. Chat hears it when someone sets a new damage record.

## Thank you

- **Familiar faces in the tower towns.** Some of the people who made Ravenfall what it is have moved into the towns. Five of them have a quest chain (`!tower talk <name>`) with a keepsake and a title at the end.
- **A Thank You board in the tavern and the Founders' Wall on the town hall plaza** list everyone who supports Ravenfall on Patreon, by the Twitch name of their account. The [credits page](/credits) has the same list and the people who helped build Ravenfall.
- **A light on Home's coast**: Madgarou's Lantern, a lighthouse that lights at dusk.

## Fixes

- ""Win a break"" quests and the chain steps that ask for a break finish again (The shipwright, Strange doors and more).
- The new tower town quests can be finished: their last step found nobody to talk to.
- The damage meter works in gates.
- `!train farming` after leaving the tower gives experience again.
- `!tower map` says why it cannot show the map, for example when nobody is in the tower.
- `!stats` rounds its numbers.
- Characters end up where they are sent after a teleport.
"
                }
            },
            // v0.9.8.3a, the winter festival; written before the release.
            new ReleaseNewsPost
            {
                Id = new Guid("8c41d7a2-5e3b-4f19-a6d0-098a0f1d2e04"),
                Version = new Version(0, 9, 8, 3),
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.8.3: the winter festival",
                    Summary = "Snow on the islands, a festive quest chain with a reindeer calf, Christmas decor, snowballs, and two new Legendary swords forged as a pair. The festival runs until January 6.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"The winter festival is here, from December 1 to January 6.

## The festival

- **Snow.** Most rain falls as snow, and now and then a blizzard blows in. While it snows the islands slowly turn white: the ground, roofs, rocks, the tops of trees and the village plaza. When it stops it melts away again. Streamers and moderators can call it with `!weather snow` or `!weather blizzard`. Settings, Graphics, ""Snow cover"" turns the white ground off.
- **A quest chain: ""The sleigh that fell"".** A storm knocked a sleigh out of the sky, its reindeer calf is missing and thieves in tiny hats took the presents. Begin it with `!quest begin sleigh`. It ends with the **Reindeer Calf**, a pet with a glowing red nose (`!pets wake` turns it into the Sleigh Calf battle pet), the title ""the Sleigh Mender"" and the Mended sleigh for your village.
- **Home dresses up**: a decorated tree with presents and a snowman on the town hall plaza, and a wreath, lights, a little tree and another snowman at the tavern.
- **Six new Christmas decor pieces** unlock by streaming during the festival: festive lights (white or colored), a giant advent wreath, a toy train, a stocking line and a giant gingerbread man.
- **Snowballs.** Trade one Christmas Token for 10 with `!redeem snowball`, then throw one at another player on your island with `!snowball <name>`.
- **Christmas Tokens and Santa Hats drop for the whole festival**, to January 6.

## New

- **Two new Legendaries: Dawnbrand and Duskbrand**, one-handed swords forged as a pair and worn with Attack 666. Dawnbrand heals you for part of each hit's damage, Duskbrand lowers the target's armor. Hold one in each hand and they wake the bond **Eclipse**: every eighth blow bursts on every enemy close by. Dawnbrand is found with Healing 666, Duskbrand with Slayer 666, and owning one makes the other come twice as often.
- **A tower skill.** `!tower skill magic` sets the combat skill you train in the tower, as `!dungeon skill` and `!raid skill` do for theirs.
- **The query engine for stream overlays** has tables for the tower, battle pets, equipment, stream quests, bounties, Ravebridge and the weather, and damage per second: each player's now, and a `meters` table for dungeon runs and tower boss fights. Every table and column is on the wiki's Query engine page.

## Fixes

- Tower floors no longer pop out of sight when the camera zooms far out.
- `!auto tower` follows the climb up from the tower town when anyone goes up, not only after the streamer's `!tower climb`.
- Dragging the skill tree on the website with the mouse wheel held no longer scrolls the page, and the wheel over its panels no longer does either.
- The rings and amulets from the tower town quests have a gem socket, like older jewelry.
- The query engine's boss numbers work in gates and breaks, and decimal numbers in a query's `where` are read right.
- The climber titles from tower floors 4 to 6 have their names: the Gravewalker, the Bane of Osric, the Cinderwalker, the Bane of Cinderax, the Moonwalker and the Bane of Kagemori.
"
                }
            },
            // v0.9.8.4a, festival looks and pets, daggers, the tower boss rush, stacking; written before the release.
            new ReleaseNewsPost
            {
                Id = new Guid("8c41d7a2-5e3b-4f19-a6d0-098a0f1d2e05"),
                Version = new Version(0, 9, 8, 4),
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.8.4: festival looks, daggers and a tower boss rush",
                    Summary = "Santa and Elf looks, Christmas weapon looks, two festival pets and the old Santa pets back in the shop, more Christmas Tokens, daggers, a tower boss rush, and potions and scrolls that stack.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"More for the winter festival, daggers, a tower boss rush, and potions that stack.

## The festival shop

- **Santa and Elf looks.** The Christmas Token shop sells the Santa Coat, Trousers, Mittens and Boots (and the Santa Hat), and the Elf Hat, Tunic, Leggings and Shoes. Christmas weapon looks too: the **Candy Cane**, **Candy Cane Staff**, **Wreath Shield**, **Holly Bow** and **Icicle Greatsword**. Sold only during the festival, to January 6.
- **Looks go over your gear.** `!skin` lists yours, `!skin santa coat` puts one on (or `!equip santa coat`), `!skin off chest` takes it off. A look has no stats and stays on when you upgrade the gear under it.
- **Two festival pets**: the **Gingerbread Man**, an Epic healer that grows into a Knight and a King (80 tokens), and the **Frostwing**, a Legendary ice dragon whose breath slows its target (120 tokens). Epic and Legendary pets are a little stronger than others of their level.
- **The old Christmas pets are back**: the Santa Raven, Black and Magic Santa Raven, and the Red, Green and Purple Santa Metalon.
- **More Christmas Tokens**: one for each day's festival quest, a pouch of 10 for the sleigh chain (once per account, also if you finished it before), and better drops: 8% in dungeons and 5% in raids.
- The new **Winter festival** page has the dates, how to earn tokens and the whole shop.

## New

- **Daggers**, one for every sword metal, crafted from 2 bars and 1 Leather. They are 7.5% faster than their sword with 10% less threat, and a pair of daggers deals about what a pair of swords does in more, smaller hits, without pulling the boss off the tank. `!equip daggers` puts on your best pair, and Rogue gear lowers threat further.
- **Tower boss rush.** `!tower rush` fights the stream's beaten tower bosses one after another: `!tower rush 4` for floor 4, `!tower rush 3-1 4-10` for a range, `!tower rush all` for every one. The streamer or a moderator starts it, viewers vote for it.
- **The tower climbs on by itself**: a part's boss is called two minutes after its goals are done when enough of the group is there, and the group climbs on from the tower town a few minutes after a clear. `!tower wait` buys time.
- **Potions, food and ferry scrolls stack** up to two hours, each extra one adding 75% of its time. A weaker one never replaces a stronger buff by accident: use it twice to swap.
- **`!auto use`** for everyone: `!auto use strength potion` keeps one going, `!auto use raid scroll 10` reads scrolls one after another. `!raid start 50` and `!dungeon start 50` queue scrolls too.

## Fixes

- The query engine no longer freezes the game during tower boss fights.
- Tower towns train your normal skill again, and a boss vote on a beaten part calls that part's boss.
- Break bosses and their horde attack again, big bosses no longer circle their target, and sailors no longer end up at sea after the tower.
- `!ferry boost` no longer resets a boost that is running, and the ferry boost survives a restart.
- The tavern keeps its Christmas look until January 6.
"
                }
            },
            // Not a release: the first Ravenfall story on YouTube (Episode 0, 2026-12-13). Tied to 0.9.8.4, which is
            // already out, so it goes on the site with the deploy.
            new ReleaseNewsPost
            {
                Id = new Guid("23d4a3e5-6fae-4d63-8477-3eeb0509bb52"),
                Version = new Version(0, 9, 8, 4),
                Post = new Announcement
                {
                    Title = "Episode 0: What if you woke up in your own game?",
                    Summary = "The first episode of a new animated series set in Ravenfall is out on YouTube. Want to be in a future episode? Comment your in-game name on the video.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.News,
                    Body = @"On release night, Karl types `!join` one last time and wakes up as Zerratar: level one, no coins, standing in the game he spent years building. Somewhere above him, at the top of a ten-floor Tower, is an Exit door he put there himself. Half as a joke.

He made this world. Nobody in it seems very impressed.

https://www.youtube.com/watch?v=PEVVpxK_xR8

This is Episode 0, the opening of a new series set in Ravenfall, animated in our own 3D studio. It is part of **Odd Little Series**: small, strange, warm-hearted stories.

## Be in an episode

New episodes start next week, and they may feature players who volunteer. Want to be one of them? [Comment your in-game name on the video](https://www.youtube.com/watch?v=PEVVpxK_xR8).
"
                }
            },
            new ReleaseNewsPost
            {
                Id = new Guid("5e7b20c4-91ad-4c36-b8f2-098a0f1d2e06"),
                Version = new Version(0, 9, 8, 5),
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.8.5: the Starfall Court, bigger villages and a ship's log",
                    Summary = "The tower's seventh floor is an elven city where the stars are falling, with a new town and three stories. Villages grow to level 999, Admiral Ner needs a sailor, and a lot of your bug reports are fixed.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"The tower gets its seventh floor, villages grow to level 999, and a lot of what you reported on Discord is fixed.

**Streamers who run their own RavenBot need the new bot too.** It is with the game on the [release page](https://github.com/zerratar/Ravenfall-Legacy/releases/latest). The game updates itself, the bot does not. If you use the hosted bot you have nothing to do.

## Floor 7: the Starfall Court

An elven city of white stone in trees as tall as mountains, where the stars fall one by one. When the first one fell, the elves went cold. Ten parts for levels 784 to 863 and six new places, up to the Starfall Throne of Queen Ilyvaine, the Last Star. Ice is the floor's element: wear ice resistance and bring lightning. It gives 35% more experience.

Its town is **Glimmerroot**, a village in the roots of a great silver tree, where fallen stars are swept up every morning and sold as night lights. Warden Lirael, Tobias Sweep and Wren each have a story for you (`!tower talk lirael`). They end with the best ring and amulet in the game, and one very small star.

## New

- **The ship's log**, a sailing quest with Admiral Ner of the Sky Navy: `!quest begin shipslog`.
- **Villages grow to level 999**, with one hut for every 10 levels, up to 99. Seven milestones from level 450 on pay coins and resources, and each unlocks a monument to build.
- **`!show tavern`, `!show shop` and `!show shelves`**: anyone can send the camera to see what is for sale.
- **More names in crowds.** A name tag without room shows just the name instead of vanishing, and whoever just wrote in chat is shown first.
- **`!tower` says more**: that you are in already, where you are and what is next, or what keeps you out.
- **The tower's places have their own skies**, from the Storm Spire's storm to the Starfall Court's falling stars.
- **Experience quests** ask for about 30 minutes of training at your level (3 hours for the weekly one), and never for Slayer experience. The ones you already have are lowered too.

## Fixes

- Loading gates and tower floors should no longer get slower the longer the game runs, and the tower's first floor is much lighter on your graphics card.
- `!auto tower` takes you along on a boss rush, also when you left the tower before it started.
- `!raid start 10` and `!dungeon start 10` use that many scrolls with your own bot too.
- `!where` works in the tower, and `!tower rush 3 1` means part 3-1.
- `!auto use` waits while you rest, and auto rest gives you 5 minutes to craft after you leave the tower.
- A teleport tome calls off a trip by ship that has not left yet.
- The website shows when a character is in the tower or sailing, the characters' numbers when you send items from the stash, and sorts items inside a category.

Thank you to Admiral_Ner, abrokecube, Lenszel, Tiger2wild and Mary for the reports and ideas.
"
                }
            },
            new ReleaseNewsPost
            {
                Id = new Guid("8c1f4a2e-6b3d-4e70-9a15-d2c7e04b9f63"),
                Version = new Version(0, 9, 8, 6),
                Post = new Announcement
                {
                    Title = "Ravenfall 0.9.8.6: pets in every fight, and a tower that keeps going",
                    Summary = "Battle pets fight in gates, breaks and the tower, the town break counts down for streams on auto tower, and boss rushes never stand still. Plus Kick chat, linked accounts and skins for each outfit on the website.",
                    Author = "Zerratar",
                    Kind = AnnouncementKind.Update,
                    Body = @"A bug fix update for the tower, boss rushes and battle pets, and a look at what changed on the website since 0.9.8.5.

**Streamers who run their own RavenBot need the new bot too.** It is with the game on the [release page](https://github.com/zerratar/Ravenfall-Legacy/releases/latest). The game updates itself, the bot does not. If you use the hosted bot you have nothing to do.

## Fixes

- **Battle pets fight in gates, breaks and the tower.** They only got a target on the islands before. They also no longer jump onto other players' hats and weapons in a crowd.
- **The tower's town break counts down when everyone climbs with `!auto tower`.** It stood still when nobody had typed a command for a while. When nobody has typed and nobody has auto tower on, the bar says it is waiting for chat.
- **A boss rush never stands still.** A boss it can't reach within 6 minutes is skipped, and an error after a boss fell no longer freezes the tower.
- **`!reload` starts the tower over**, and the tower bar comes back.
- **Outfits follow the tower**, also when you go straight from a raid into it, or get a new tower skill on a floor.
- Someone knocked out while a boss rush moved on follows the group once they are up.
- Monsters of a break only come out where players can walk to them.
- `!sail to eldara` goes to Eldara.

## On the website

- **Play from Kick chat.** Streamers connect Kick under Connected accounts, and with the hosted bot their Kick viewers can `!join` and play beside the ones on Twitch.
- **Linked accounts.** Connect Twitch and Kick to one Ravenfall account. Two accounts can be merged and keep every character: 3 are active, more for patrons, and the rest are stored and can be swapped in.
- **Delete a character** at the bottom of the Characters page. Its items go to your stash, and you have 7 days to bring it back.
- **Skins for each outfit.** Every outfit keeps its own look for each slot, and a new Kept in outfits group on the Inventory tab holds what your outfits use. Pick all leaves it alone.
- `!gems enchant` and `!gems combine` are no longer capped at 100 at a time.
- The winter festival gives 3 tokens for each daily quest, and until January 6 half of all wins drop a festival token.

Thank you to Admiral_Ner, wcorbee, Spade, mikdawg, XTERMY and ZaCarry for the reports and ideas.
"
                }
            },
        };
    }

    public sealed class ReleaseNewsPost
    {
        /// <summary>Fixed, so the post goes in once whatever the title becomes.</summary>
        public Guid Id { get; set; }

        /// <summary>The game version it announces: it goes on the site once the server sees this version or newer.</summary>
        /// <remarks>In the body, {top} becomes the number of tower floors there are when it goes in.</remarks>
        public Version Version { get; set; }

        /// <summary>When the release was published, as the post's date; null for when it goes in.</summary>
        /// <remarks>For a post written after its release went out, so it sorts and reads as of that day.</remarks>
        public DateTime? Released { get; set; }

        /// <summary>Pinned on top, until a newer release's post is on the site: a release post never stands above a newer one.</summary>
        public bool Pinned { get; set; }

        public Announcement Post { get; set; }
    }
}
