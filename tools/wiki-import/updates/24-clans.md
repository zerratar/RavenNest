---
title: Clans
date: 2026-12-02T14:24:00Z
summary: Brought up to v0.9.7: who can found a clan, join policies and requests, the public clan list and clan pages, logo and cape uploads, clan level, Enchanting and Rookery, the clan bank, the news permission, !clan rank and joining the streamer's clan
categories: Ravenfall
---
**Clans** are groups of players. A clan can be founded on the website by anyone with the Mithril Patreon tier or higher, and an account can own one clan. Joining one is free. A player's character gets the clan tag below their name and the clan's cape. Clan members share the clan's level and its clan skills: [Enchanting](/wiki/Enchanting) for gear and gems, and the Rookery for [[Battle pets]].

Clans are managed on the website under [Clan](https://www.ravenfall.stream/clan): its overview, ranks, bank, look, page and news.

## Joining a clan

Every clan has a join policy, set by the owner and by ranks with the permission for it:

- **Open**: anyone can join at once with `!clan join`, or with the Join button on the clan's page.
- **On request**: `!clan join` or the clan page sends a request, and the clan's officers accept or decline it on the website.
- **Invite only**: only an invite gets you in.

Invites come from `!clan invite` in game or from the website, and show up on your [invites page](https://www.ravenfall.stream/clan-invites). A new member starts in the lowest rank. A player may need to leave and rejoin the stream before the clan tag and cape show.

## Clan pages

The [clan list](https://www.ravenfall.stream/clans) shows every clan with members: its logo, owner, clan level, Enchanting level, members and how many are playing right now. You can search it by clan or owner name and sort it, by Enchanting level first.

Each clan has its own page with its level, clan skills, ranks and members, and a Join or Request to join button. The owner can add an about text, news posts (public or for members only, with one pinned), a banner, an accent color and a Top 8 of featured members, and can hide parts of the page such as the member list or who is playing. A visitor counter sits at the bottom.

## Logo and cape

A clan's logo and cape show the owner's Twitch picture until the owner uploads their own. Clan owners who support Ravenfall on Patreon can upload a logo and, separately, a cape image under **Clan > Look**, with an editor to crop, zoom, rotate and place the image and a 3D preview of the cape. The owner also picks the cape's shape (long, pointed, short or tattered), and each rank can wear its own. Without a cape image the cape shows the logo on dark cloth.

`!toggle cape` hides your cape and shows it again.

## Clan level and clan skills

A clan gains experience while its members play, and its level grows with it.

- **Enchanting**: clan members can [enchant](/wiki/Enchanting) their gear and gems. `!clan stats` shows your clan's Enchanting level.
- **Rookery**: clans of level 20 and up get it. It grows from the time the clan's members have a battle pet out, and gives every member's pets more experience, eggs that hatch faster, cheaper evolutions and extra stable places. See [[Battle pets]].

## Clan bank

The clan bank holds items for the clan. Any member above Inactive can put items in; soulbound items cannot go in. Taking items out is limited per rank and day. By default:

| Rank | Items a day |
|---|---|
| Inactive, Recruit | 0 |
| Member | 50 |
| Officer | 500 |
| Owner | No limit |

The owner can change these.

## Roles

Individual roles have permissions to do different things. The permissions are as following:

- Rename clan
- Add roles
- Remove roles
- Rename roles
- Assign roles sudo - this can change to any role
- Assign roles - this can change to only roles lower level of themselves
- Kick members - this can only kick members with roles lower than yourself
- Kick all members - this can kick any member
- Change who may join - the clan's join policy
- Create invite
- Delete invite
- Use clan skills
- See clan details
- Use the clan bank
- Post news on the clan page

Each individual Role can be customized to allowing any, all or none of the permissions above. A custom "clan admin" role can also be created by making a new role that has permission to do everything. The owner can always do everything. As per default, the following Roles have the following permissions:

- **Level 0 (Inactive)**
    - All false
- **Level 1 (Recruit)**
    - Can see clan details
    - Can use clan skills
    - Can use the clan bank (put items in)
- **Level 2 (Member)**
    - Everything a Recruit can
    - Can create invites
- **Level 3 (Officer)**
    - Everything a Member can
    - Can assign roles (lower rank than self)
    - Can delete invite
    - Can kick members (lower rank than self)
    - Can post news

## Commands

Note that you and the target player have to be in game for certain commands to work.

- `!clan info` - Gets information about the members of the clan, how many of each role and total count.
- `!clan stats` - Gets stats about your clan, what level it is and the levels of its clan skills.
- `!clan rank` - Your rank in the clan and when you joined. Also `!clan role`.
- `!clan invite {player name}` - Invite target player by their name.
- `!clan accept` - Accepts the latest received clan invite
- `!clan decline` - Declines the latest received clan invite
- `!clan leave` - It is time to say goodbye.
- `!clan kick|remove {player name}` - Removes a player from the clan
- `!clan join (optional: {clan name} | {clan owner name})` - Joins a clan by its full name or its owner's name, following the clan's join policy. Without a name you join the streamer's clan.
- `!clan promote {player name} (optional: {new role})` - Promotes a member to a higher ranked role.
- `!clan demote {player name} (optional: {new role})` - Demotes a member to a lower ranked role.

See also: [[Enchanting]], [[Battle pets]], [Clans list](/clans)
