---
title: Combat skills
date: 2026-12-02T13:30:00Z
summary: Brought up to v0.9.7: Health is Vitality, what each skill does in the new combat (accuracy, max hit, evasion, armor, health), roles and threat, gear stats and magical attributes, skill trees, outfits; combat level formula with Vitality
categories: Skills
---
Most skills can be directly trained by the player by typing *`!train <skill name>`* into chat once their character has joined a server. `!train all` trains Attack, Defense and Strength together.

Your combat level is determined by the following formula, rounded down:

> ((Attack + Defense + Strength + Vitality) / 4) + ((Magic + Ranged + Healing) / 8)

Slayer, Taming and the gathering and crafting skills do not count towards your combat level.

A player can change into any of the combat skills during a dungeon/raid. The originally trained skill will still gain the exp by the completed dungeon/raid.

The website's combat guide, [How combat works](/combat), explains every rule below with the game's own numbers and has a calculator for hit chance, max hit and health.
![Combat](/imgs/icons/skills/CombatLevel.png)

## How a blow works

Your character fights on its own. Every blow goes through the same steps:

1. **Does it hit?** Your accuracy (twice your Attack, Ranged or Magic level, plus your gear's accuracy) against the target's evasion (twice its Defense level, plus evasion from gear). Even numbers hit half the time, twice the accuracy hits three times in four. A blow always has at least a 5% and at most a 95% chance to hit.
2. **How hard?** The max hit comes from your Strength, Ranged or Magic level and your gear's power.
3. **Armor and resistance.** Armor takes a share off every physical hit (it no longer makes blows miss), and half that share off element damage. Each element is also cut by its resistance.
4. **Critical hits.** Every blow has a 5% chance to crit for 150% damage. Crit chance and crit damage on gear and in the skill trees raise both.

## Melee

Close combat. Divided into 3 skills.
![Attack](/imgs/icons/skills/Attack.png)

### Attack

Governs what melee [weapons](/wiki/Weapons) can be equipped. Attack is your accuracy with melee weapons: the higher it is, the more of your blows land. Its skill tree is **Precision**.
![Defense](/imgs/icons/skills/Defense.png)

### Defense

Governs what [armor](/wiki/Armor) can be equipped. Defense is your evasion: the higher it is, the more blows miss you. The armor you wear then takes a share off every blow that lands. Its skill tree is **Bulwark**, the tank's tree.
![Strength](/imgs/icons/skills/Strength.png)

### Strength

Governs how much damage a melee attack does. Strength raises the max hit of your melee weapons. Its skill tree is **Might**.

## Vitality

![Vitality](/imgs/icons/skills/health.png)
Vitality is the skill that used to be called Health. It decides how many hit points you have: 8 per Vitality level (7,992 at level 999). Every point of armor on your helmet, chest, gloves, boots, leggings and shield adds 0.8 more, and health from gear, gems and the skill trees comes on top. Your combat level adds nothing.

Vitality is trained passively: it gets a third of the experience of all your combat training. Its skill tree is also called **Vitality**.

## Magic

![Magic](/imgs/icons/skills/Magic.png)
Magic combat with a staff. Magic is both your accuracy and your max hit with magic attacks. Allows players to equip higher tier staffs. Its skill tree is **Elements**.

## Ranged

![Ranged](/imgs/icons/skills/ranged.png)
Ranged combat with a bow. Ranged is both your accuracy and your max hit with ranged attacks. Allows players to equip higher tier bows. Its skill tree is **Marksman**.

## Healing

![Healing](/imgs/icons/skills/healing.png)
Support skill. Governs how many hit points players can restore when healing other players or one's self. Heals grow with the Healing level and the power of your staff. A healer with nobody to heal heals itself and keeps earning experience. A Healing level also lets you wear staffs and gear that ask for a Magic level. Its skill tree is **Restoration**.

## Roles and threat

Enemies hit whoever worries them most. Damage builds threat, and heals build some too. Tanks build more threat with the Threat attribute, the Bulwark tree and Taunt, and fighting in melee with a one-handed sword draws two and a half times the threat. So a tank in front, damage dealers behind and a healer keeping everyone up works, most of all against bosses.

## Elements

There are five kinds of damage: physical, fire, ice, lightning and poison. Weapons, rings, amulets and gems can carry element damage, and enemies strike with elements too. Fire burns, ice chills (five chills freeze), lightning jumps to the next enemy and can stun, and poison stacks and is not stopped by armor. Each enemy shrugs off some elements and is weak to others: clicking an enemy shows what it is weak to and what it resists.

## Combat attributes

Gear gives the attributes that matter in a fight:

**Accuracy** (called aim before) raises your chance to hit. Weapons, rings and amulets have it.

**Power** raises your max hit. Weapons, rings and amulets have it.

**Armor** takes a share off the damage you take. Armor pieces, shields, rings and amulets have it, and on armor pieces and shields it also adds health.

Some gear has more on top: element damage, element resistance, critical hits, life steal, thorns, threat and others. The [weapons](/wiki/Weapons), [armor](/wiki/Armor) and [accessories](/wiki/Accessories) pages list them, and the [combat guide](/combat) explains each one and its cap.

[Enchantments](/wiki/Enchanting) can add AIM, POWER and ARMOR (a share more of the item's own), a bonus to a skill, or one of the magical attributes such as crit chance, life steal or thorns. [Gems](/wiki/Gems) in an item's sockets add stats or an element.

## Skill trees

Your levels give you skill points, which you spend in a skill tree for each combat skill (Precision, Might, Bulwark, Vitality, Marksman, Elements, Restoration, and Hunter for Slayer). Passives work all the time; actives go in your loadout and your character uses them by itself in fights. Each tree ends in three capstones, and you can learn only one of them.

`!tree`
:   Shows your points and your loadout. `!tree might` lists a tree, `!tree cleave` explains a skill.

`!learn <skill>`
:   Learns a skill in a tree.

`!loadout`
:   Sets the active skills your character uses.

`!respec`
:   Gives your points back. The first time is free.

See [[Skill trees]] for the whole story, and plan a build on the website's [skill tree planner](/skill-trees).

## Equipment

Equipment must be equipped to use it.

*`!equip all`*
:   Equips every slot with the best item from your inventory that you are able to equip. Gear made for the skill you are training wins over plain armor of its level.

*`!equip <item name>`*
:   Equips a specific item from your inventory, if you are able to equip it.

*`!equip tank`*, *`!equip melee`*, *`!equip ranger`*, *`!equip mage`*, *`!equip healer`*
:   Puts on your best class gear for that role, whatever you are training. A line's name works too (`!equip rogue`, `!equip paladin`), and `!equip plate` puts on metal armor. See [Armor](/wiki/Armor#class-gear).

*`!unequip all`*
:   Unequips all items currently equipped, moving them to your inventory.

*`!unequip <item name>`*
:   Unequips a specific item, moving it to your inventory.

What you wore the last time you trained a skill comes back when you train it again: your outfit follows what you train. `!outfit` shows the outfit of what you train, `!outfit save` keeps what you wear now for it, and `!outfit pin` stops better gear from replacing it.

See also: [[Skill trees]], [[Weapons]], [[Armor]], [[Accessories]], [[Enchanting]], [[Gems]], [[Other skills]]
