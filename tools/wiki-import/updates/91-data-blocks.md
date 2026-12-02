---
title: Ravenfall Wiki:Data blocks
date: 2026-12-02T15:00:00Z
summary: How to show live item data on a page: item cards, item links, prices and stats, recipes, item and recipe tables
categories: Ravenfall Wiki
aliases: Data blocks; Help:Data blocks
---
Numbers typed into a page go stale the moment the game changes. **Data blocks** show the game's own data instead: write a block in a page, and every time the page is shown it is filled from the game, so prices, stats, levels and recipes are always right.

A block is written in double curly brackets, like `{{item:Rune Sword}}`. Item names are written as the game writes them (capitals and apostrophes do not matter). If a name is wrong, the page shows a dashed box saying so, so you see it in the preview.

## An item's card

`{{item:Rune Sword}}`

{{item:Rune Sword}}

The card shows the item's picture, what kind it is, what it needs, its stats, enchantment slots and gem sockets, what the vendor pays, how it is made and where it is found, with a link to the item list.

## An item in a sentence

`[[Item:Rune Sword]]` or `[[Item:Rune Sword|the sword]]`

The best one-handed sword for most players at that level is the [[Item:Rune Sword]]. Point at it to see its stats.

## One number

`{{price:Rune Sword}}` gives what the vendor pays: {{price:Rune Sword}}.

`{{stat:Rune Sword|power}}` gives one stat: power {{stat:Rune Sword|power}}, accuracy {{stat:Rune Sword|aim}}. The stats are `aim`, `power`, `armor`, `level` (what it needs) and `price`.

## How something is made

`{{recipe:Golden Leaf}}`

{{recipe:Golden Leaf}}

The recipe shows the skill and level, the ingredients, how many one make gives, the chance it works (and what you get when it does not) and the price.

## A table of items

`{{items:type=bow}}` lists every bow:

{{items:type=bow|levels=1-100}}

Choose the items with:

- `type`: sword, 2h sword, axe, 2h axe, spear, bow, staff, melee (all melee weapons), weapon, helmet, chest, gloves, leggings, boots, shield, armor (all armor), ring, amulet, jewelry, food, potion, pet, hat, mask, and the resource kinds mining, woodcutting, fishing, farming, gathering, crafting, cooking, alchemy. Several are written with commas: `type=ring,amulet`.
- `material`: bronze, iron, steel, black, mithril, adamantite, rune, dragon, abraxas, phantom, lionsbane, ether, ancient, atlarus and the elder ones (`material=elder dragon`).
- `name`: part of the name (`name=dragon`).
- `levels`: what the items need, like `levels=100-300`.
- `sort`: level (the default), name, price or power.

Put options after a bar: `{{items:type=armor|material=rune}}`

{{items:type=armor|material=rune}}

The table only shows the columns some row has, so a table of food has no armor column.

## A table of recipes

`{{recipes:cooking|levels=130-150}}`

{{recipes:cooking|levels=130-150}}

The skill is cooking, crafting or alchemy; `levels` and `name` narrow it down.

## Skill trees

`{{tree:Bulwark}}` lists a tree's talents: when each opens, how many ranks and points, what it does and what it needs. The trees are Bulwark, Restoration, Might, Precision, Marksman, Elements, Vitality, Hunter, Beastmaster, Gathering and Artisan.

{{tree:Vitality}}

`[[Talent:Iron Skin]]` names a talent in a sentence with a hover card: [[Talent:Iron Skin]].

## Battle pets

`{{pet:Bunny}}` is a battle pet's card (any of its names works):

{{pet:Bunny}}

`{{pets:tameable}}` lists the pets you can tame (or `companions`, `starters`, `all`), and `[[Pet:Bunny]]` names one in a sentence: [[Pet:Bunny]].

## Gems

`{{gem:Ruby}}` shows what a gem does at every tier in a weapon, in armor and in jewelry:

{{gem:Ruby}}

## Highscores

`{{highscore:Healing|5}}` shows the top players of a skill right now:

{{highscore:Healing|5}}

## The game's numbers

`{{value:autojoin.dungeon}}` shows one of the game's numbers: a dungeon costs {{value:autojoin.dungeon}} to auto join and a raid {{value:autojoin.raid}}; resting automatically costs {{value:autorest.cost}}. The names are autojoin.dungeon, autojoin.raid, autorest.cost, gems.combine, skilltrees.tiers and rookery.stable; more can be added.

`{{table:autojoin}}` shows the auto join perks by Patreon tier:

{{table:autojoin}}

## Pictures

Only pictures the website already has, and for places only real screenshots from the game (never drawn or generated ones). Two ways to show them:

- `![The island of Home](/imgs/islands/home.jpg "thumb")`: a thumbnail beside the text on the right, its caption under it.
- `![The Foundry](/imgs/wiki/tower-foundry.jpg "shot")`: a captioned card in a row. Several in one paragraph sit side by side, as a gallery; a click opens the picture.

## Showing a block without filling it

Put it in code, between backticks, as this page does: `` `{{item:Rune Sword}}` ``.

See also: [[Ravenfall Wiki:Wiki rules]], [[Commands]]
