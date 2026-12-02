---
title: Boats
date: 2026-12-02T14:07:00Z
summary: New page: your own boats (Rowboat to Galleon), the shipwright, sailing and fishing at sea, guests, looks and the !boat commands
categories: Items
aliases: Own boats; Boat; Shipwright
---
Besides the ferry, you can have a boat of your own. With a boat equipped, `!sail <island>` goes straight to that island instead of waiting for the ferry's loop, `!sail` alone roams the sea, and `!fish` drops anchor so you can fish out at sea. There are five boats: the Rowboat from the shipwright's quest chain, and the Fishing Boat, Sloop, Brigantine and Galleon, which the shipwright on [Away](/wiki/Islands#away) builds for you.

A boat goes in its own equipment slot. It changes none of your stats and is not drawn on your character.

## The boats

| Picture | Boat | How you get it | Seats | Speed (m/s) |
|---|---|---|---|---|
| ![Rowboat](/imgs/items/rowboat.png) | Rowboat | Finish the shipwright's quest chain | 1 | 12 to 24 |
| ![Fishing Boat](/imgs/items/fishing-boat.png) | Fishing Boat | Built at the shipwright: Sailing 50, Fishing 30 | 2 | 16 to 36 |
| ![Sloop](/imgs/items/sloop.png) | Sloop | Built at the shipwright: Sailing 100, Crafting 50 | 4 | 20 to 50 |
| ![Brigantine](/imgs/items/brigantine.png) | Brigantine | Built at the shipwright: Sailing 300, Crafting 120 | 6 | 24 to 60 |
| ![Galleon](/imgs/items/galleon.png) | Galleon | Built at the shipwright: Sailing 500, Crafting 200 | 10 | 28 to 70 |

Seats count the owner. The speed is the boat's speed at Sailing level 0 and at the top: your Sailing level fills the gap, about half of it at level 100 and most of it by level 300. For comparison, the ferry sails at 20 to 80 m/s by its captain's Sailing level. Since your own boat sails straight to the island and never stops at other docks, it is the fast way round at high Sailing levels.

### The Rowboat

A shipwright on Away wants to build something better than the old ferries. Start her quest chain with `!quest begin shipwright` (see [[Quests]]). She asks you to sail to Away, chop trees, bring 150 Logs, 60 Iron Ore and 40 Resin, win a raid and bring 30 Coal. At the end your own Rowboat is waiting in your inventory: `!equip rowboat`.

### Building a boat

Go to Away and use `!boat build <boat>`. The shipwright needs your levels, the parts and a coin fee. `!boat list` says what each boat asks for. Crafted boats can be traded and sold.

| Boat | Parts | Fee (coins) |
|---|---|---|
| Fishing Boat | 1 Boat Hull, 1 Mast, 1 Sailcloth, 4 Rope | 50,000 |
| Sloop | 1 Large Hull, 2 Mast, 3 Sailcloth, 8 Rope | 250,000 |
| Brigantine | 1 Keel, 2 Mast, 4 Canvas, 2 Iron Fittings, 12 Rope | 1,000,000 |
| Galleon | 2 Keel, 1 Large Hull, 3 Mast, 8 Canvas, 6 Iron Fittings, 24 Rope | 5,000,000 |

The parts are made with [Crafting](/wiki/Crafting):

| Picture | Part | Crafting level | Ingredients |
|---|---|---|---|
| ![Rope](/imgs/items/rope.png) | Rope | 20 | 3 String |
| ![Boat Hull](/imgs/items/boat-hull.png) | Boat Hull | 30 | 20 Mystwood Logs, 6 Resin, 2 Iron Bar |
| ![Sailcloth](/imgs/items/sailcloth.png) | Sailcloth | 30 | 4 String, 6 Hemp |
| ![Mast](/imgs/items/mast.png) | Mast | 35 | 8 Pineheart Logs, 1 Iron Bar, 1 Rope |
| ![Large Hull](/imgs/items/large-hull.png) | Large Hull | 60 | 25 Ironbark Logs, 12 Resin, 4 Steel Bar |
| ![Keel](/imgs/items/keel.png) | Keel | 120 | 40 Ebonshade Logs, 8 Steel Bar, 16 Resin |
| ![Canvas](/imgs/items/canvas.png) | Canvas | 140 | 3 Sailcloth, 2 Rope |
| ![Iron Fittings](/imgs/items/iron-fittings.png) | Iron Fittings | 160 | 6 Iron Bar, 4 Steel Bar, 2 Mithril Bar |

## Sailing your boat

With a boat equipped, the sailing commands use it instead of the ferry. You walk to the dock of the island you are on and set out from there. Everyone aboard earns Sailing experience while the boat moves, none while it lies at anchor or in a dock.

If you would rather take the ferry (its captain bonus, or a ferry boost scroll), unequip your boat.

`!sail <island>`
:   Your boat goes straight to that island.

`!sail`
:   Your boat roams the sea until you name an island.

`!disembark`
:   Lands your boat at the nearest dock, with everyone aboard.

`!fish`
:   At sea: drops anchor and you fish. `!sail` weighs anchor again.

### Fishing at sea

Out at sea you catch the usual fish for your Fishing level, and a few that only bite out there. You earn Fishing experience while anchored. The odd Message in a Bottle comes up too: `!use bottle` opens it.

| Picture | Sea fish | Level |
|---|---|---|
| ![Raw Mackerel](/imgs/items/raw-mackerel.png) | Raw Mackerel | 15 |
| ![Raw Tuna](/imgs/items/raw-tuna.png) | Raw Tuna | 60 |
| ![Raw Marlin](/imgs/items/raw-marlin.png) | Raw Marlin | 150 |
| ![Raw Anglerfish](/imgs/items/raw-anglerfish.png) | Raw Anglerfish | 260 |
| ![Raw Giant Squid](/imgs/items/raw-giant-squid.png) | Raw Giant Squid | 450 |
| ![Raw Sea Serpent](/imgs/items/raw-sea-serpent.png) | Raw Sea Serpent | 800 |
| ![Message in a Bottle](/imgs/items/message-in-a-bottle.png) | Message in a Bottle | 1 |

## Guests aboard

Every boat but the Rowboat has room for guests. Both of you must be ashore on the same island, and both have to agree.

`!boat invite <player>`
:   Asks someone aboard your boat. They have 30 seconds to answer.

`!boat join <player>`
:   Asks to come aboard someone else's boat.

`!boat accept`
`!boat decline`
:   Answers a boat request.

`!boat leave`
:   As a guest: gets you off at the nearest dock. The owner lands with `!disembark` instead.

The owner steers; guests board at the dock when the owner sets sail, and fish over the side when the owner drops anchor. Guests help at the oars: the boat goes 10% faster with one guest and 5% more for each one after, never past the boat's top speed. The owner earns 10% more Sailing experience for each guest, and while fishing at anchor now and then lands a fish of their own when a guest catches one. Carrying guests from setting out to stepping ashore counts toward the titles **the Ferryman** (50 trips) and **the Sea Captain** (500 trips).

## Your boat's look

Every boat can change its flag. The Fishing Boat can also change its sails, and the Sloop, Brigantine and Galleon every part: hull, front, middle, back, figurehead, ram, sails, flag and wood. Looks are never bought, they are earned, and once earned they work on all your boats.

- **Sailing levels** give new wood, rams, hulls and decks (from Sailing 50 up to 500).
- **The shipwright's chain** gives a flag.
- **The Ferryman** and **the Sea Captain** titles give figureheads and a flag.
- **Winning the regatta** gives a new sail (the rest of the podium and other finishers sometimes get one too). See [[Mangrove]].
- **Digging up treasure** on the banana island sometimes gives a flag, more rarely a figurehead.
- **Holding off the pirates' raid** on the banana island gives the pirates' black sails and skull flag.
- **Your clan**: any clan member can fly the clan's logo on the flag and the sails.

`!boat look`
:   What your equipped boat wears now.

`!boat looks`
:   What you own of each part.

`!boat <part> <number>`
:   Changes one part, for example `!boat sails 3` or `!boat flag 2`. The parts are hull, front, middle, back, figurehead, ram, sails, flag and wood. `none` takes a figurehead, ram or flag off, and `clan` puts your clan's logo on the flag or the sails.

The boat designer on the website (/boats, signed in) shows every look on every boat and changes them for any of your boats, equipped or not.

## Other commands

`!boat`
:   Your boat and what it is doing (at the dock, sailing, roaming or at anchor) and its speed at your Sailing level.

`!boat build <boat>`
:   Has the shipwright on Away build a Fishing Boat, Sloop, Brigantine or Galleon.

`!boat list`
:   What each boat needs.

`!regatta`
:   Races your boat round the banana island. See [[Mangrove#The regatta|the regatta]].

`!sail tower`
:   Sails to the pier at the foot of [[The Tower]]. Your own boat can dock there too.

See also: [[Other skills#Sailing|Sailing]], [[Islands]], [[Fishing]], [[Mangrove]].
