---
title: Marketplace
date: 2026-12-02T14:25:00Z
summary: Brought up to v0.9.7: no fees, listings expire after 21 days and come back, what cannot be listed, !market buy|sell|value, cancelling on the website
categories: Ravenfall
---
The **Marketplace** allows players to buy and sell items with each other for coins. The amount can be specified by using x10 where the x is required, but if left out x1 is used per default. Prices can be written with the postfixes k, m and b (10k is 10,000). The marketplace can be found at https://www.ravenfall.stream/marketplace, where every listing is shown with its price, how much the whole lot costs, what the vendor would pay for the same item and when the listing expires.

## Rules

- There are no fees. The seller gets the whole price, and the coins go to the seller's account at once.
- A listing expires 21 days after it was posted, and the items go back to whoever listed them by themselves.
- You can cancel your own listings on the marketplace page of the website.
- Soulbound items, enchanted items and items with a transmogrification cannot be listed. Neither can [[Weapons#Legendary weapons|Legendary weapons]].
- A price must be under 1 billion coins per item.
- When you buy, you always get the cheapest listings first, from as many sellers as it takes. Gear you buy is equipped if it is better than what you wear.
- The seller and the buyer both get a notification on the website when something is bought.

## Commands

`!buy <item> <price per item>`
`!buy <item> [amount] <price per item>`
:   Buys the item from the [marketplace](/wiki/Marketplace), cheapest first, paying at most the price per item you give. The buy amount can be specified, but if left out you will only purchase one. If there is nothing at your price, you are told the cheapest one.

`!sell <item> <price per item>`
`!sell <item> [amount] <price per item>`
:   Puts the item on the marketplace for the price per item you give. The sell amount can be specified, but if left out you will only post one.

`!market buy <item> [amount] <price per item>`
`!market sell <item> [amount] <price per item>`
:   The same as `!buy` and `!sell`.

`!market value <item> [amount]`
:   Shows what the item goes for on the marketplace: the cheapest and the dearest listing, the average and how many are listed. With an amount, it tells you what that many would cost at the cheapest prices.

Example: `!sell Rune Chest x2 150k` lists two Rune Chests for 150,000 coins each.

See also: [[Vendor]]
