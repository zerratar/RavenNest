using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RavenNest.BusinessLogic.Game;
using RavenNest.Models;
using RavenNest.Protocol;

namespace RavenNest.BusinessLogic.Net.V2
{
    /// <summary>
    /// What a command handler gets: the session it runs for, and <see cref="Watch"/> to name the characters whose
    /// inventories it may change, so the result can carry those changes.
    /// </summary>
    public sealed class CommandContext
    {
        private readonly PlayerInventoryProvider inventories;
        internal readonly Dictionary<Guid, Dictionary<Guid, InventoryStack>> Before = new Dictionary<Guid, Dictionary<Guid, InventoryStack>>();

        public CommandContext(SessionToken sessionToken, PlayerInventoryProvider inventories)
        {
            SessionToken = sessionToken;
            this.inventories = inventories;
        }

        public SessionToken SessionToken { get; }

        /// <summary>Takes a snapshot of the character's inventory now, to compare with after the command.</summary>
        public void Watch(Guid characterId)
        {
            if (characterId == Guid.Empty || Before.ContainsKey(characterId))
            {
                return;
            }
            Before[characterId] = Snapshot(inventories, characterId);
        }

        internal static Dictionary<Guid, InventoryStack> Snapshot(PlayerInventoryProvider inventories, Guid characterId)
        {
            var result = new Dictionary<Guid, InventoryStack>();
            var inventory = inventories.Get(characterId);
            if (inventory == null)
            {
                return result;
            }

            foreach (var item in inventory.GetAllItems())
            {
                result[item.Id] = new InventoryStack
                {
                    Id = item.Id,
                    ItemId = item.ItemId,
                    Amount = item.Amount,
                    Equipped = item.Equipped,
                    Soulbound = item.Soulbound,
                    Name = item.Name,
                    Enchantment = item.Enchantment,
                    Sockets = item.Sockets,
                    Tag = item.Tag,
                    TransmogrificationId = item.TransmogrificationId,
                    Flags = item.Flags
                };
            }
            return result;
        }
    }

    /// <summary>
    /// Runs the commands of <see cref="Commands"/>: each reads its arguments, names the inventories it touches and
    /// calls the same PlayerManager method its REST endpoint calls, so the rules are the same on both paths.
    /// </summary>
    public sealed class CommandDispatcher
    {
        private delegate Task<object> Handler(CommandContext context, byte[] args);

        private readonly Dictionary<string, Handler> handlers = new Dictionary<string, Handler>(StringComparer.Ordinal);
        private readonly PlayerInventoryProvider inventories;

        public CommandDispatcher(PlayerManager players, PlayerInventoryProvider inventories, Game.StreamerShop.StreamerShopManager shop, InventoryFeed feed, Game.GemManager gems, Game.BattlePetManager pets, Game.OutfitManager outfits)
        {
            this.inventories = inventories;
            var p = players;

            // joining and leaving
            Add(Commands.PlayerJoin, async (c, a) => { CommandArgs.Unpack(a, out PlayerJoinData d); return await p.AddPlayer(c.SessionToken, d); });
            Add(Commands.PlayerRestore, async (c, a) => { CommandArgs.Unpack(a, out PlayerRestoreData d); return await p.RestorePlayersToGame(c.SessionToken, d); });
            Add(Commands.PlayerRemove, async (c, a) => { CommandArgs.Unpack(a, out Guid ch); return await p.RemovePlayerFromActiveSession(c.SessionToken, ch); });
            Add(Commands.PlayerRemoveFailed, async (c, a) => { CommandArgs.Unpack(a, out Guid ch, out string reason); return await p.PlayerRemoveFailed(c.SessionToken, ch, reason); });

            // items
            Add(Commands.AddItem, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid item); c.Watch(ch); return p.AddItem(c.SessionToken, ch, item, out _); });
            Add(Commands.AddItemInstance, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out AddItemRequest item); c.Watch(ch); return p.AddItem(c.SessionToken, ch, item); });
            Add(Commands.Produce, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid recipe, out long amount); c.Watch(ch); return p.ProduceItems(c.SessionToken, ch, recipe, (int)Math.Clamp(amount, 0, int.MaxValue)); });
            Add(Commands.Craft, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid item, out int amount); c.Watch(ch); return p.CraftItems(c.SessionToken, ch, item, amount); });
            Add(Commands.Redeem, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid item); c.Watch(ch); return p.RedeemItem(c.SessionToken, ch, item); });
            Add(Commands.ShopBuy, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid listing, out long amount); c.Watch(ch); return shop.Buy(c.SessionToken, ch, listing, amount); });
            Add(Commands.UseItem, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv, out string arg); c.Watch(ch); return p.UseItem(c.SessionToken, ch, inv, arg); });
            Add(Commands.Vendor, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv, out long amount); c.Watch(ch); return p.SellItemInstanceToVendor(c.SessionToken, ch, inv, amount); });
            Add(Commands.Gift, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid receiver, out Guid inv, out long amount); c.Watch(ch); return p.GiftInventoryItem(c.SessionToken, ch, receiver, inv, amount); });
            Add(Commands.SendItem, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out string alias, out Guid inv, out long amount); c.Watch(ch); return p.SendInventoryItem(c.SessionToken, ch, alias, inv, amount); });
            Add(Commands.SendCoins, (c, a) => { CommandArgs.Unpack(a, out Guid from, out Guid to, out long amount); return p.SendCoins(c.SessionToken, from, to, amount); });
            Add(Commands.AddTokens, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out int amount); return p.AddTokens(c.SessionToken, ch, amount); });

            // equipment
            Add(Commands.Equip, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv); c.Watch(ch); return p.EquipItemInstance(c.SessionToken, ch, inv); });
            Add(Commands.EquipOffHand, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv); c.Watch(ch); return p.EquipOffHand(c.SessionToken, ch, inv); });
            Add(Commands.SkinItem, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv, out Guid look); c.Watch(ch); return p.SkinItem(c.SessionToken, ch, inv, look); });
            Add(Commands.UnskinItem, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv); c.Watch(ch); return p.UnskinItem(c.SessionToken, ch, inv); });
            Add(Commands.EquipItem, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid item); c.Watch(ch); return p.EquipItem(c.SessionToken, ch, item); });
            // the outfit is optional (v0.9.7, "!equip tank"): a game that sends only the character gets the plain equip best
            // (the word is kept with the outfit that is on, whose pinned pieces go back on: Game.OutfitManager)
            Add(Commands.EquipBest, (c, a) =>
            {
                CommandArgs.Unpack(a, out Guid ch, out string outfit);
                c.Watch(ch);
                var done = p.EquipBestItems(c.SessionToken, ch, outfit);
                // not after "!equip daggers": it is no outfit, and the outfit's pinned pieces would go back on
                if (done && !PlayerManager.IsDaggersWord(outfit)) outfits.EquippedBest(c.SessionToken, ch, outfit);
                return done;
            });
            Add(Commands.Unequip, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv); c.Watch(ch); return p.UnequipItemInstance(c.SessionToken, ch, inv); });
            Add(Commands.UnequipAll, (c, a) => { CommandArgs.Unpack(a, out Guid ch); c.Watch(ch); return p.UnequipAllItems(c.SessionToken, ch); });
            Add(Commands.ToggleHelmet, (c, a) => { CommandArgs.Unpack(a, out Guid ch); c.Watch(ch); return p.ToggleHelmet(c.SessionToken, ch); });
            Add(Commands.ToggleCape, (c, a) => { CommandArgs.Unpack(a, out Guid ch); c.Watch(ch); return p.ToggleCape(c.SessionToken, ch); });

            // outfits per skill: gear that follows what is trained (the changes to what is worn come with the result)
            Add(Commands.OutfitGet, (c, a) => { CommandArgs.Unpack(a, out Guid ch); return outfits.Get(c.SessionToken, ch); });
            Add(Commands.OutfitFollow, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out int trained, out bool fighting, out int from); c.Watch(ch); return outfits.Follow(c.SessionToken, ch, trained, fighting, from); });
            Add(Commands.OutfitWear, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out int skill); c.Watch(ch); return outfits.Wear(c.SessionToken, ch, skill); });
            Add(Commands.OutfitSave, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out int skill, out int mode); return outfits.Save(c.SessionToken, ch, skill, mode); });
            Add(Commands.OutfitSwitches, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out int follow, out int upgrade); return outfits.Switches(c.SessionToken, ch, follow, upgrade); });
            Add(Commands.OutfitOffer, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv, out Guid item); return outfits.Offer(c.SessionToken, ch, inv, item); });

            // enchanting
            Add(Commands.Enchant, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv); c.Watch(ch); return p.EnchantItemInstance(c.SessionToken, ch, inv); });
            Add(Commands.Disenchant, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv); c.Watch(ch); return p.DisenchantItemInstance(c.SessionToken, ch, inv); });
            Add(Commands.EnchantmentCooldown, (c, a) => { CommandArgs.Unpack(a, out Guid ch); return p.GetEnchantmentCooldown(c.SessionToken, ch); });
            Add(Commands.ClearEnchantmentCooldown, (c, a) => { CommandArgs.Unpack(a, out Guid ch); c.Watch(ch); return p.ClearEnchantmentCooldown(c.SessionToken, ch); });

            // gems
            Add(Commands.GemEnchant, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out int kind, out int amount); c.Watch(ch); return gems.Enchant(c.SessionToken, ch, kind, amount); });
            Add(Commands.GemCombine, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out int kind, out int tier, out int times); c.Watch(ch); return gems.Combine(c.SessionToken, ch, kind, tier, times); });
            Add(Commands.GemSocket, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv, out int kind, out int tier, out int socket, out bool confirm); c.Watch(ch); return gems.Socket(c.SessionToken, ch, inv, kind, tier, socket, confirm); });
            Add(Commands.GemUnsocket, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid inv, out int socket, out bool confirm); c.Watch(ch); return gems.Unsocket(c.SessionToken, ch, inv, socket, confirm); });

            // battle pets
            Add(Commands.PetList, (c, a) => { CommandArgs.Unpack(a, out Guid ch); return pets.List(c.SessionToken, ch); });
            Add(Commands.PetTame, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out string species, out Guid treat); return pets.Tame(c.SessionToken, ch, species, treat); });
            Add(Commands.PetStarter, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out string species); return pets.Starter(c.SessionToken, ch, species); });
            Add(Commands.PetWake, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid item); return pets.Wake(c.SessionToken, ch, item); });
            Add(Commands.PetUse, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid pet); return pets.Use(c.SessionToken, ch, pet); });
            Add(Commands.PetRename, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid pet, out string name); return pets.Rename(c.SessionToken, ch, pet, name); });
            Add(Commands.PetSlot, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid pet, out int slot, out string skill); return pets.Slot(c.SessionToken, ch, pet, slot, skill); });
            Add(Commands.PetEvolve, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid pet); c.Watch(ch); return pets.Evolve(c.SessionToken, ch, pet); });
            Add(Commands.PetHome, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid pet, out bool home); c.Watch(ch); return pets.Home(c.SessionToken, ch, pet, home); });
            Add(Commands.PetRelease, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid pet); c.Watch(ch); return pets.Release(c.SessionToken, ch, pet); });
            Add(Commands.PetExperience, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid pet, out double exp); return pets.AddExperience(c.SessionToken, ch, pet, exp); });
            // eggs: one from the inventory into the stable, and the minutes they warm while their owner plays
            Add(Commands.PetHatch, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out Guid item); c.Watch(ch); return pets.Hatch(c.SessionToken, ch, item); });
            Add(Commands.PetIncubate, (c, a) => { CommandArgs.Unpack(a, out Guid ch); return pets.Incubate(c.SessionToken, ch); });

            // raids and dungeons
            Add(Commands.AutoJoinRaid, (c, a) => { CommandArgs.Unpack(a, out Guid[] ids); return p.AutoJoinRaid(c.SessionToken, ids ?? Array.Empty<Guid>()); });
            Add(Commands.AutoJoinDungeon, (c, a) => { CommandArgs.Unpack(a, out Guid[] ids); return p.AutoJoinDungeon(c.SessionToken, ids ?? Array.Empty<Guid>()); });
            Add(Commands.AutoJoinRaidCost, (c, a) => PlayerManager.AutoJoinRaidCost);
            Add(Commands.AutoJoinRaidResults, (c, a) => { CommandArgs.Unpack(a, out Guid[] ids); return p.AutoJoinRaidResults(c.SessionToken, ids ?? Array.Empty<Guid>()); });
            Add(Commands.AutoJoinDungeonResults, (c, a) => { CommandArgs.Unpack(a, out Guid[] ids); return p.AutoJoinDungeonResults(c.SessionToken, ids ?? Array.Empty<Guid>()); });
            Add(Commands.AutoJoinLimit, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out string limit); return p.AutoJoinLimit(c.SessionToken, ch, limit); });

            // other
            Add(Commands.Highscore, (c, a) => { CommandArgs.Unpack(a, out Guid ch, out string skill); return p.GetHighscore(c.SessionToken, ch, skill); });
            Add(Commands.LoyaltyUpdate, (c, a) => { CommandArgs.Unpack(a, out LoyaltyUpdate d); return p.AddLoyaltyData(c.SessionToken, d); });

            // inventory: the whole of it, for a game whose copy stopped adding up (the result's Inventory, see RunAsync)
            Add(Commands.InventoryGet, (c, a) =>
            {
                CommandArgs.Unpack(a, out Guid ch);
                return feed.SnapshotFor(c.SessionToken, ch);
            });
        }

        public bool Knows(string command) => command != null && handlers.ContainsKey(command);

        public IReadOnlyCollection<string> Names => handlers.Keys;

        private void Add(string name, Func<CommandContext, byte[], object> handler)
        {
            handlers[name] = (c, a) => Task.FromResult(handler(c, a));
        }

        private void Add(string name, Func<CommandContext, byte[], Task<object>> handler)
        {
            handlers[name] = (c, a) => handler(c, a);
        }

        /// <summary>
        /// Runs a command. Never throws: failures become a result with a status. The inventory changes are those of
        /// the characters the handler watched, numbered by <paramref name="nextRevision"/>.
        /// </summary>
        public async Task<CommandResult> RunAsync(SessionToken sessionToken, CommandRequest request, Func<Guid, long> nextRevision)
        {
            var result = new CommandResult { RequestId = request.RequestId };
            if (request.Command == null || !handlers.TryGetValue(request.Command, out var handler))
            {
                result.Status = CommandStatus.UnknownCommand;
                result.Error = "Unknown command '" + request.Command + "'.";
                return result;
            }

            var context = new CommandContext(sessionToken, inventories);
            object value;
            try
            {
                value = await handler(context, request.Args);
            }
            catch (MessagePack.MessagePackSerializationException exc)
            {
                result.Status = CommandStatus.BadArguments;
                result.Error = "The arguments for '" + request.Command + "' could not be read: " + exc.Message;
                return result;
            }
            catch (Exception exc)
            {
                result.Status = CommandStatus.Error;
                result.Error = exc.Message;
                result.Inventory = Changes(context, nextRevision);
                throw new CommandFailedException(result, exc);
            }

            result.Status = CommandStatus.Ok;
            if (value is InventoryUpdate snapshot)
            {
                result.Inventory = new[] { snapshot };
                return result;
            }

            if (value != null)
            {
                result.Value = MessagePack.MessagePackSerializer.Serialize(value.GetType(), value, ProtocolSerializer.Values);
            }
            result.Inventory = Changes(context, nextRevision);
            return result;
        }

        private InventoryUpdate[] Changes(CommandContext context, Func<Guid, long> nextRevision)
        {
            if (context.Before.Count == 0)
            {
                return null;
            }

            List<InventoryUpdate> updates = null;
            foreach (var (characterId, before) in context.Before)
            {
                var after = CommandContext.Snapshot(inventories, characterId);
                var changed = new List<InventoryStack>();
                foreach (var (id, stack) in after)
                {
                    if (!before.TryGetValue(id, out var old) || !Same(old, stack))
                    {
                        changed.Add(stack);
                    }
                }

                foreach (var (id, old) in before)
                {
                    if (!after.ContainsKey(id))
                    {
                        changed.Add(new InventoryStack { Id = id, ItemId = old.ItemId, Amount = 0 });
                    }
                }

                if (changed.Count == 0)
                {
                    continue;
                }

                (updates ??= new List<InventoryUpdate>()).Add(new InventoryUpdate
                {
                    CharacterId = characterId,
                    Revision = nextRevision(characterId),
                    Stacks = changed.ToArray()
                });
            }
            return updates?.ToArray();
        }

        private static bool Same(InventoryStack a, InventoryStack b)
        {
            return a.ItemId == b.ItemId && a.Amount == b.Amount && a.Equipped == b.Equipped && a.Soulbound == b.Soulbound
                && a.Name == b.Name && a.Enchantment == b.Enchantment && a.Sockets == b.Sockets && a.Tag == b.Tag
                && a.TransmogrificationId == b.TransmogrificationId && a.Flags == b.Flags;
        }
    }

    /// <summary>A command threw; carries the result to send (status Error) so the caller can log and still answer.</summary>
    public sealed class CommandFailedException : Exception
    {
        public CommandFailedException(CommandResult result, Exception inner) : base(inner.Message, inner)
        {
            Result = result;
        }

        public CommandResult Result { get; }
    }
}
