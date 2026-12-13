---
title: Combat skills
date: 2026-12-13T18:00:00Z
summary: v0.9.8.4a: daggers (faster blows and less threat, best in pairs, !equip daggers), threat never below half. Before that, v0.9.8: dual wielding (Twin Blades, !equip offhand), classes closer in groups (area skills), Charge and Lunge, endings from skill level 500 and mastery at 999, milestone auras; gates and breaks
categories: Skills
---
Most skills can be directly trained by the player by typing *`!train <skill name>`* into chat once their character has joined a server. `!train all` trains Attack, Defense and Strength together.

Your combat level is determined by the following formula, rounded down:

> ((Attack + Defense + Strength + Vitality) / 4) + ((Magic + Ranged + Healing) / 8)

Slayer, Taming and the gathering and crafting skills do not count towards your combat level.

A player can change into any of the combat skills during a gate (dungeon) or raid. The originally trained skill will still gain the exp by the completed gate or raid.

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

Enemies hit whoever worries them most. Damage builds threat, and heals build some too. Tanks build more threat with the Threat attribute, the Bulwark tree and Taunt, and fighting in melee with a one-handed sword draws two and a half times the threat. Damage dealers can draw less: a [dagger](/wiki/Weapons#daggers) takes 10% off your threat, and the Rogue leathers take off more, but threat never falls below half. So a tank in front, damage dealers behind and a healer keeping everyone up works, most of all against bosses.

The classes need not deal the same damage, but none runs far ahead in a group. Every damage tree has area skills for packs of monsters: Cleave and Multishot hit five enemies at full strength, Whirlwind hits every enemy around you and Arrow Rain the enemies around your target, Fireball and Chain Lightning hit four enemies, and the Attack tree has Sweeping Strike and Thousand Cuts. Melee fighters can learn **Charge** (Might) or **Lunge** (Precision) to dash to a target out of reach, so bows and staffs do not fell everything before a blade gets there. See [[Skill trees]].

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

Your levels give you skill points, which you spend in a skill tree for each combat skill (Precision, Might, Bulwark, Vitality, Marksman, Elements, Restoration, and Hunter for Slayer). Passives work all the time; actives go in your loadout and your character uses them by itself in fights. A tree's tiers open as its skill levels up ({{value:skilltrees.tiers}}), and each tree ends in three endings (capstones) at the last of these levels, of which you can learn only one. With the skill at 999 you master your ending: it is a quarter stronger.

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

*`!equip offhand <weapon>`*
:   Puts a one-handed sword, axe or dagger in your off-hand, in the shield's place. Needs Twin Blades (see [Dual wielding](#dual-wielding)).

*`!equip daggers`*
:   Puts on your best pair of [daggers](/wiki/Weapons#daggers), or your best dagger if you have not learned Twin Blades.

*`!equip tank`*, *`!equip melee`*, *`!equip ranger`*, *`!equip mage`*, *`!equip healer`*
:   Puts on your best class gear for that role, whatever you are training. A line's name works too (`!equip rogue`, `!equip paladin`), and `!equip plate` puts on metal armor. See [Armor](/wiki/Armor#class-gear).

*`!unequip all`*
:   Unequips all items currently equipped, moving them to your inventory.

*`!unequip <item name>`*
:   Unequips a specific item, moving it to your inventory.

What you wore the last time you trained a skill comes back when you train it again: your outfit follows what you train. `!outfit` shows the outfit of what you train, `!outfit save` keeps what you wear now for it, and `!outfit pin` stops better gear from replacing it.

## Dual wielding

Melee fighters can hold a one-handed sword or axe in each hand. Learn [[Talent:Twin Blades]] in the Precision (Attack) tree, then use `!equip offhand <weapon>`. The off-hand weapon takes the shield's place.

- You swing 25% faster, and a tenth of the off-hand weapon's power and aim counts. The blows are lighter than a two-handed weapon's and there are more of them, for about the same damage over time.
- [[Talent:Off-hand Mastery]] (3 ranks) makes more of the off-hand weapon count, up to a quarter. [[Talent:Twin Strike]] (3 ranks) gives up to a 15% chance that a swing also lands an off-hand blow, half as strong as the swing.
- A two-handed weapon takes the off-hand weapon off.
- Your outfits remember the off-hand weapon, and `!equip all` keeps you dual wielding.
- **Daggers** go in either hand. A dagger in each hand counts both daggers' speed (7.5% each) and threat (10% less each) in full; beside a sword the off-hand dagger counts only its share. A pair of daggers deals about what a pair of swords does, in more and smaller hits, without the sword's extra threat. `!equip daggers` puts on your best pair. See [[Weapons#Daggers|Daggers]].

Two named one-handed axes, the Golden Axe and the Silver Axe, wake a bond when held together. See [[Bonds]].

## Milestone auras

A character with a combat skill at 250 gets a ring of light at its feet: bronze at 250, silver at 500, gold at 750, and another at 999. Settings > Graphics > Milestone auras turns them off; they are off in potato mode.

See also: [[Skill trees]], [[Weapons]], [[Armor]], [[Accessories]], [[Enchanting]], [[Gems]], [[Other skills]]
