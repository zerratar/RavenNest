using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.Combat;
using RavenNest.DataModels;
using RavenNest.Models;
using Character = RavenNest.DataModels.Character;
using ItemCategory = RavenNest.DataModels.ItemCategory;
using Item = RavenNest.DataModels.Item;
using ClanSkill = RavenNest.DataModels.ClanSkill;
using RavenNest.BusinessLogic.Extensions;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     Battle pets on the server (docs/battle-pets-design.md in the game repo): the stable kept in the Pet table,
    ///     taming (the game rolls the chance on each kill of the creature being tamed and asks for the pet here), pet items
    ///     woken to fight, which pet is out, names, skill slots, evolving and experience. The species and rules are
    ///     RavenNest.Combat.BattlePets, shared with the game and the website.
    /// </summary>
    /// <summary>A gatherer pet's help while its owner gathers (BattlePetManager.GatherBonusOf).</summary>
    public struct PetGatherBonus
    {
        public double ExtraResource;
        public double RareDrop;
        public double BonusItem;
    }

    public class BattlePetManager
    {
        /// <summary>A character tames at most one creature in this many seconds: a check on the game's rolls.</summary>
        public const double SecondsBetweenTames = 20;

        /// <summary>The most experience one report may carry: a pet's share of a few minutes of play.</summary>
        public const double MaxExperiencePerReport = 50_000_000;

        private readonly GameData gameData;
        private readonly PlayerInventoryProvider inventories;
        private readonly ILogger<BattlePetManager> logger;
        private readonly ConcurrentDictionary<Guid, DateTime> lastTame = new ConcurrentDictionary<Guid, DateTime>();
        // one for the whole server (there is one manager): the outfits' own way to send a pet out (SendOut) shares it
        private static readonly object mutex = new object();

        /// <summary>When each clan's members last reported pet experience: the members out at once, and the minutes each report covers.</summary>
        private readonly Dictionary<Guid, Dictionary<Guid, DateTime>> rookeryReports = new Dictionary<Guid, Dictionary<Guid, DateTime>>();

        /// <summary>When each character last reported their eggs' minutes.</summary>
        private readonly Dictionary<Guid, DateTime> incubateReports = new Dictionary<Guid, DateTime>();

        public BattlePetManager(GameData gameData, PlayerInventoryProvider inventories, ILogger<BattlePetManager> logger)
        {
            this.gameData = gameData;
            this.inventories = inventories;
            this.logger = logger;
        }

        public PetResult List(SessionToken token, Guid characterId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            // the slots follow the owner's skill tree (Trick Training): a new one is filled, one taken back is emptied.
            // The game asks for the list when its character's build changes.
            lock (mutex)
            {
                foreach (var pet in gameData.GetPets(characterId).Where(p => IsBattlePet(p) && !PetEggs.IsUnhatched(p.Level)))
                    FillSlots(pet, BattlePets.GetSpecies(pet.Species), SlotCount(character, pet));
            }
            return Ok(character, null);
        }

        /// <summary>A pet's skill slots: Taming's and its stage's, and Trick Training's from its owner's skill tree (Beastmaster).</summary>
        private int SlotCount(Character character, Pet pet) => BattlePets.SkillSlots(TamingLevel(character), pet.Stage) + Build(gameData, character.Id).ExtraPetSkillSlots;

        private static SkillBuild Build(GameData gameData, Guid characterId) => SkillBuild.Parse(gameData.GetCharacterSkillBuild(characterId)?.Build);

        /// <summary>The stable of any character, for the website.</summary>
        public BattlePet[] Stable(Guid characterId) => StableOf(gameData, characterId);

        public static BattlePet[] StableOf(GameData gameData, Guid characterId) => gameData.GetPets(characterId).Where(p => IsBattlePet(p) && !p.AtHome).OrderByDescending(p => p.Active).ThenByDescending(p => p.Level).Select(Map).ToArray();

        /// <summary>The pets a character keeps in the pet home (docs/pet-home-design.md in the game repo), the strongest first.</summary>
        public BattlePet[] HomeOf(Guid characterId) => gameData.GetPets(characterId).Where(p => IsBattlePet(p) && p.AtHome).OrderByDescending(p => p.Level).ThenBy(p => p.Name).Select(Map).ToArray();

        /// <summary>The first game version with the pet home (!pets home); the website tells about it from then on.</summary>
        public static readonly Version HomeAfterVersion = new Version(0, 9, 8, 6);

        /// <summary>Whether players have a game with the pet home.</summary>
        public bool HomeOpen => gameData.GetClientVersion() > HomeAfterVersion;

        /// <summary>The battle pet a character has out; an empty id for none.</summary>
        public static Guid ActiveOf(GameData gameData, Guid characterId)
        {
            foreach (var p in gameData.GetPets(characterId))
            {
                if (IsBattlePet(p) && p.Active && !PetEggs.IsUnhatched(p.Level)) return p.Id;
            }
            return Guid.Empty;
        }

        /// <summary>
        ///     Sends a character's pet out with its outfit (docs/outfits-design.md in the game): what <see cref="Use"/>
        ///     does, by the same rules (one pet out; not an egg, not a pet whose item is gone), for a caller that has
        ///     already checked whose character it is.
        /// </summary>
        public static PetResultStatus SendOut(GameData gameData, PlayerInventoryProvider inventories, Guid characterId, Guid petId)
        {
            lock (mutex)
            {
                var chosen = gameData.GetPet(petId);
                if (chosen == null || chosen.CharacterId != characterId || !IsBattlePet(chosen)) return PetResultStatus.NoSuchPet;
                if (chosen.ItemId != null && !inventories.Get(characterId).GetAllItems().Any(x => x.ItemId == chosen.ItemId.Value && x.Amount > 0)) return PetResultStatus.ItemMissing;
                if (PetEggs.IsUnhatched(chosen.Level)) return PetResultStatus.NotHatched;
                if (chosen.AtHome) return PetResultStatus.AtHome;
                foreach (var p in gameData.GetPets(characterId))
                {
                    if (IsBattlePet(p)) p.Active = p == chosen;
                }
                return PetResultStatus.Ok;
            }
        }

        public PetResult Tame(SessionToken token, Guid characterId, string speciesId, Guid treatItemId = default)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            var species = BattlePets.GetSpecies(speciesId);
            if (species == null || species.Source != PetSource.Tamed) return PetResult.Fail(PetResultStatus.NoSuchSpecies);

            var taming = TamingLevel(character);
            if (taming < species.TameLevel) return PetResult.Fail(PetResultStatus.TamingTooLow, species.TameLevel.ToString());

            lock (mutex)
            {
                if (lastTame.TryGetValue(characterId, out var last) && (DateTime.UtcNow - last).TotalSeconds < SecondsBetweenTames)
                    return PetResult.Fail(PetResultStatus.TooSoon);
                if (Count(characterId) >= StableSize(character)) return PetResult.Fail(PetResultStatus.StableFull, StableSize(character).ToString());

                lastTame[characterId] = DateTime.UtcNow;
                if (treatItemId != Guid.Empty) EatTreat(character, species, treatItemId);
                var pet = Create(character, species, PetSource.Tamed, null);
                QuestTracker.Tamed(character); // quest steps that ask for a tame
                return Ok(character, pet);
            }
        }

        /// <summary>A starter pet (fox, bear or fawn) for a character whose stable is empty.</summary>
        public PetResult Starter(SessionToken token, Guid characterId, string speciesId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            var species = BattlePets.FindStarter(speciesId);
            if (species == null) return PetResult.Fail(PetResultStatus.NoSuchSpecies);
            lock (mutex)
            {
                // those in the pet home count too: a first pet is one for good
                if (gameData.GetPets(characterId).Any(IsBattlePet)) return PetResult.Fail(PetResultStatus.StableFull, "starter");
                var pet = Create(character, species, PetSource.Egg, null);
                return Ok(character, pet);
            }
        }

        /// <summary>A pet item the character has, woken to fight: one battle pet per kind of item.</summary>
        public PetResult Wake(SessionToken token, Guid characterId, Guid itemId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            var item = gameData.GetItem(itemId);
            if (item == null) return PetResult.Fail(PetResultStatus.NoSuchItem);
            if (item.Category != (int)ItemCategory.Pet) return PetResult.Fail(PetResultStatus.NotAPetItem);
            var species = BattlePets.SpeciesForItem(item.GenericPrefab) ?? BattlePets.SpeciesForItem(item.Name);
            if (species == null) return PetResult.Fail(PetResultStatus.NotAPetItem);
            if (!Has(character, itemId)) return PetResult.Fail(PetResultStatus.NoSuchItem);

            lock (mutex)
            {
                var awake = gameData.GetPets(characterId).FirstOrDefault(p => IsBattlePet(p) && p.ItemId == itemId);
                if (awake != null) return new PetResult { Status = PetResultStatus.AlreadyAwake, Pet = Map(awake) };
                if (Count(characterId) >= StableSize(character)) return PetResult.Fail(PetResultStatus.StableFull, StableSize(character).ToString());
                var pet = Create(character, species, PetSource.Companion, item);
                return Ok(character, pet);
            }
        }

        /// <summary>Sends a pet out (the one out before goes back), or puts the pet away (an empty id).</summary>
        public PetResult Use(SessionToken token, Guid characterId, Guid petId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            lock (mutex)
            {
                Pet chosen = null;
                if (petId != Guid.Empty)
                {
                    chosen = Find(characterId, petId);
                    if (chosen == null) return PetResult.Fail(PetResultStatus.NoSuchPet);
                    if (chosen.ItemId != null && !Has(character, chosen.ItemId.Value)) return new PetResult { Status = PetResultStatus.ItemMissing, Pet = Map(chosen) };
                    if (PetEggs.IsUnhatched(chosen.Level)) return new PetResult { Status = PetResultStatus.NotHatched, Pet = Map(chosen) };
                    if (chosen.AtHome)
                    {
                        // straight from the pet home, when the stable has a place for it
                        if (Count(characterId) >= StableSize(character)) return new PetResult { Status = PetResultStatus.StableFull, Pet = Map(chosen), Missing = StableSize(character).ToString() };
                        chosen.AtHome = false;
                    }
                }

                foreach (var p in gameData.GetPets(characterId))
                {
                    if (IsBattlePet(p)) p.Active = p == chosen;
                }
                return Ok(character, chosen);
            }
        }

        public PetResult Rename(SessionToken token, Guid characterId, Guid petId, string name)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            var clean = CleanName(name);
            if (clean == null || !NameFilter.IsFine(name) || !NameFilter.IsFine(clean)) return PetResult.Fail(PetResultStatus.BadName);
            var pet = Find(characterId, petId);
            if (pet == null) return PetResult.Fail(PetResultStatus.NoSuchPet);
            pet.Name = clean;
            return Ok(character, pet);
        }

        /// <summary>Puts a learned skill in a slot (0 based), or clears it; a skill already in another slot moves.</summary>
        public PetResult Slot(SessionToken token, Guid characterId, Guid petId, int slot, string skillId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            lock (mutex)
            {
                var pet = Find(characterId, petId);
                if (pet == null) return PetResult.Fail(PetResultStatus.NoSuchPet);
                var species = BattlePets.GetSpecies(pet.Species);
                if (species == null) return PetResult.Fail(PetResultStatus.NoSuchSpecies);
                var count = SlotCount(character, pet);
                if (slot < 0 || slot >= count) return PetResult.Fail(PetResultStatus.NoSuchSlot, count.ToString());

                var slots = Slots(pet, count);
                if (!string.IsNullOrWhiteSpace(skillId))
                {
                    var skill = BattlePets.FindSkill(skillId);
                    if (skill == null || !species.Skills.Contains(skill.Id, StringComparer.OrdinalIgnoreCase)) return PetResult.Fail(PetResultStatus.NoSuchSkill);
                    if (!species.SkillsAt(pet.Level, pet.Stage).Any(s => s.Id == skill.Id)) return PetResult.Fail(PetResultStatus.NotLearned, skill.Name + ":" + skill.LearnLevel);
                    for (var i = 0; i < slots.Length; ++i) if (slots[i] == skill.Id) slots[i] = "";
                    slots[slot] = skill.Id;
                }
                else
                {
                    slots[slot] = "";
                }
                pet.Slots = string.Join(",", slots);
                return Ok(character, pet);
            }
        }

        public PetResult Evolve(SessionToken token, Guid characterId, Guid petId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            lock (mutex)
            {
                var pet = Find(characterId, petId);
                if (pet == null) return PetResult.Fail(PetResultStatus.NoSuchPet);
                if (PetEggs.IsUnhatched(pet.Level)) return new PetResult { Status = PetResultStatus.NotHatched, Pet = Map(pet) };
                if (!BattlePets.CanEvolve(pet.Stage, pet.Level, TamingLevel(character), out var missing))
                    return new PetResult { Status = PetResultStatus.CannotEvolve, Pet = Map(pet), Missing = missing };

                // the raw gems of the pet's kind (RavenNest.Combat.PetEvolution), fewer with the clan's Rookery
                var species = BattlePets.GetSpecies(pet.Species);
                var gemName = Gems.RawName(PetEvolution.GemFor(species));
                var gem = gameData.GetItems().FirstOrDefault(x => x.Name == gemName && x.Category == (int)ItemCategory.Resource);
                var need = PetEvolution.GemsFor(pet.Stage, RookeryOf(character)?.Level ?? 0);
                if (need > 0)
                {
                    if (gem == null) return new PetResult { Status = PetResultStatus.CannotEvolve, Pet = Map(pet), Missing = need + " " + gemName };
                    var inventory = inventories.Get(character.Id);
                    var stacks = inventory.GetAllItems().Where(x => x.ItemId == gem.Id && !x.Equipped && x.Amount > 0).ToList();
                    var have = stacks.Sum(x => x.Amount);
                    if (have < need)
                        return new PetResult { Status = PetResultStatus.CannotEvolve, Pet = Map(pet), Missing = need + " " + gem.Name + " (you have " + have + ")" };
                    var left = (long)need;
                    foreach (var stack in stacks)
                    {
                        if (left <= 0) break;
                        var take = Math.Min(left, stack.Amount);
                        inventory.RemoveItem(stack, take);
                        left -= take;
                    }
                }

                var oldName = species?.NameAt(pet.Stage);
                pet.Stage++;
                // a pet still called by its kind's name takes the new one
                if (species != null && string.Equals(pet.Name, oldName, StringComparison.OrdinalIgnoreCase)) pet.Name = species.NameAt(pet.Stage);
                FillSlots(pet, species, SlotCount(character, pet));
                return Ok(character, pet);
            }
        }

        /// <summary>
        ///     An egg from the inventory into the stable (RavenNest.Combat.PetEggs): it takes a place and warms while its
        ///     owner plays (Incubate), then hatches. Hatching a kind needs its Taming level.
        /// </summary>
        public PetResult Hatch(SessionToken token, Guid characterId, Guid itemId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            var species = PetEggs.SpeciesForEgg(itemId);
            if (species == null) return PetResult.Fail(PetResultStatus.NoEgg);
            if (TamingLevel(character) < species.TameLevel) return PetResult.Fail(PetResultStatus.TamingTooLow, species.TameLevel.ToString());
            lock (mutex)
            {
                var inventory = inventories.Get(character.Id);
                var stack = inventory.GetAllItems().FirstOrDefault(x => x.ItemId == itemId && !x.Equipped && x.Amount > 0);
                if (stack.IsNull()) return PetResult.Fail(PetResultStatus.NoEgg);
                if (Count(characterId) >= StableSize(character)) return PetResult.Fail(PetResultStatus.StableFull, StableSize(character).ToString());
                inventory.RemoveItem(stack, 1);
                var egg = new Pet
                {
                    Id = Guid.NewGuid(),
                    CharacterId = character.Id,
                    Name = species.EggName,
                    DateOfBirth = DateTime.UtcNow,
                    Level = 0, // an egg until it has had its minutes
                    Experience = 0,
                    Health = 1,
                    Happiness = 1,
                    PlayTime = TimeSpan.Zero,
                    Prefab = species.ModelAt(0),
                    Species = species.Id,
                    Stage = 0,
                    Source = (int)PetSource.Egg,
                    Slots = "",
                    Active = false,
                };
                gameData.Add(egg);
                return Ok(character, egg);
            }
        }

        /// <summary>
        ///     The game reports once a minute while a character with eggs plays: every egg in the stable gets the minutes
        ///     since the last report (a minute for the first, at most PetEggs.MaxMinutesPerReport), and hatches once it has
        ///     its species' minutes. A hatched pet goes straight out when none is. The hatched pet is the answer's Pet.
        /// </summary>
        public PetResult Incubate(SessionToken token, Guid characterId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            lock (mutex)
            {
                var eggs = gameData.GetPets(characterId).Where(p => IsBattlePet(p) && PetEggs.IsUnhatched(p.Level)).ToList();
                var now = DateTime.UtcNow;
                if (eggs.Count == 0) { incubateReports.Remove(characterId); return Ok(character, null); }
                var minutes = incubateReports.TryGetValue(characterId, out var last) ? Math.Clamp((now - last).TotalMinutes, 0, PetEggs.MaxMinutesPerReport) : 1d;
                incubateReports[characterId] = now;
                var rookery = RookeryOf(character)?.Level ?? 0;
                Pet hatched = null;
                foreach (var egg in eggs)
                {
                    var species = BattlePets.GetSpecies(egg.Species);
                    if (species == null) continue;
                    egg.PlayTime += TimeSpan.FromMinutes(minutes);
                    if (egg.PlayTime.TotalMinutes < PetEggs.HatchMinutes(species, rookery)) continue;
                    egg.Level = 1;
                    egg.PlayTime = TimeSpan.Zero;
                    egg.Name = species.NameAt(0);
                    egg.DateOfBirth = now;
                    egg.Active = !gameData.GetPets(characterId).Any(p => IsBattlePet(p) && p.Active);
                    FillSlots(egg, species, SlotCount(character, egg));
                    hatched ??= egg;
                }
                return Ok(character, hatched);
            }
        }

        /// <summary>
        ///     A pet from the stable to the pet home, or back (docs/pet-home-design.md in the game repo). At home it takes no
        ///     place in the stable, does not go out and earns nothing; its level, stage, skills and name are kept.
        /// </summary>
        public PetResult Home(SessionToken token, Guid characterId, Guid petId, bool home)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            lock (mutex)
            {
                var pet = Find(characterId, petId);
                if (pet == null) return PetResult.Fail(PetResultStatus.NoSuchPet);
                if (PetEggs.IsUnhatched(pet.Level)) return new PetResult { Status = PetResultStatus.NotHatched, Pet = Map(pet) };
                if (pet.AtHome == home) return Ok(character, pet);
                if (home)
                {
                    if (gameData.GetPets(characterId).Count(p => IsBattlePet(p) && p.AtHome) >= BattlePets.HomePlaces)
                        return PetResult.Fail(PetResultStatus.HomeFull, BattlePets.HomePlaces.ToString());
                    pet.Active = false;
                }
                else if (Count(characterId) >= StableSize(character))
                {
                    return new PetResult { Status = PetResultStatus.StableFull, Pet = Map(pet), Missing = StableSize(character).ToString() };
                }
                pet.AtHome = home;
                return Ok(character, pet);
            }
        }

        public PetResult Release(SessionToken token, Guid characterId, Guid petId)
        {
            var character = GetCharacter(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            lock (mutex)
            {
                var pet = Find(characterId, petId);
                if (pet == null) return PetResult.Fail(PetResultStatus.NoSuchPet);
                var mapped = Map(pet);
                gameData.Remove(pet);
                // an egg that never hatched goes back in the bag, so nothing is lost
                if (PetEggs.IsUnhatched(pet.Level) && BattlePets.GetSpecies(pet.Species)?.Hatches == true)
                    inventories.Get(character.Id).AddItem(PetEggs.ItemId(pet.Species), 1);
                var result = Ok(character, null);
                result.Pet = mapped;
                return result;
            }
        }

        /// <summary>Experience the pet earned while out: levels up to the owner's Taming level, new skills fill empty slots.</summary>
        public PetResult AddExperience(SessionToken token, Guid characterId, Guid petId, double experience)
        {
            var character = GetCharacter(token, characterId) ?? JustLeft(token, characterId);
            if (character == null) return PetResult.Fail(PetResultStatus.Error);
            if (double.IsNaN(experience) || experience <= 0) return PetResult.Fail(PetResultStatus.Error);
            lock (mutex)
            {
                var pet = Find(characterId, petId);
                if (pet == null) return PetResult.Fail(PetResultStatus.NoSuchPet);
                if (PetEggs.IsUnhatched(pet.Level)) return PetResult.Fail(PetResultStatus.NotHatched);
                var cap = BattlePets.LevelCap(TamingLevel(character));
                var gained = 0;
                experience = Math.Min(experience, MaxExperiencePerReport);
                // the clan's Rookery: more for the pet, and the clan's skill grows from the time the pet was out
                var rookery = RookeryOf(character);
                if (rookery != null)
                {
                    experience *= 1 + Rookery.ExperienceBonus(rookery.Level);
                    GrowRookery(rookery, characterId);
                }
                var exp = pet.Experience + (long)experience;
                while (pet.Level < cap && pet.Level < GameMath.MaxLevel)
                {
                    var need = (long)GameMath.ExperienceForLevel(pet.Level + 1);
                    if (exp < need) break;
                    exp -= need;
                    pet.Level++;
                    gained++;
                }
                // at the cap, the experience is kept and spent once Taming is higher: the game saves Taming's level a
                // little after it reports the pet's experience, so a pet at the cap would otherwise lose some every time
                pet.Experience = Math.Max(0, exp);
                if (gained > 0) FillSlots(pet, BattlePets.GetSpecies(pet.Species), SlotCount(character, pet));
                return new PetResult { Status = PetResultStatus.Ok, Pet = Map(pet), LevelsGained = gained, StableSize = StableSize(character) };
            }
        }

        // ---------------------------------------------------------------- Rookery, the clan skill

        /// <summary>The character's clan's Rookery, or null (no clan, or the clan is below its level).</summary>
        private ClanSkill RookeryOf(Character character)
        {
            var membership = gameData.GetClanMembership(character.Id);
            if (membership == null) return null;
            var skill = gameData.GetSkills().FirstOrDefault(x => x.Name == Rookery.Name);
            if (skill == null) return null;
            return gameData.GetClanSkills(membership.ClanId)?.FirstOrDefault(x => x.SkillId == skill.Id);
        }

        /// <summary>
        ///     A member's pet report: the minutes since this member's last one (a minute for the first, at most
        ///     Rookery.MaxMinutesPerReport), shared with the members out at once (RavenNest.Combat.Rookery: from time,
        ///     not experience, so it grows slower than Enchanting however many members a clan has). Called inside the lock.
        /// </summary>
        private void GrowRookery(ClanSkill skill, Guid characterId)
        {
            if (skill.Level >= GameMath.MaxLevel) return;
            var now = DateTime.UtcNow;
            if (!rookeryReports.TryGetValue(skill.ClanId, out var members)) rookeryReports[skill.ClanId] = members = new Dictionary<Guid, DateTime>();
            var minutes = members.TryGetValue(characterId, out var last) ? Math.Clamp((now - last).TotalMinutes, 0, Rookery.MaxMinutesPerReport) : 1d;
            members[characterId] = now;
            foreach (var gone in members.Where(x => (now - x.Value).TotalMinutes > 2).Select(x => x.Key).ToList()) members.Remove(gone);
            var experience = Rookery.ShareOfLevel(skill.Level, members.Count, minutes) * GameMath.ExperienceForLevel(skill.Level + 1);
            if (experience <= 0) return;
            skill.Experience += experience;
            var next = GameMath.ExperienceForLevel(skill.Level + 1);
            while (skill.Experience >= next && skill.Level < GameMath.MaxLevel)
            {
                skill.Experience -= next;
                ++skill.Level;
                next = GameMath.ExperienceForLevel(skill.Level + 1);
            }
        }

        /// <summary>The stable's places: Taming's, and the clan's Rookery's.</summary>
        public int StableSize(Character character) =>
            BattlePets.StableSize(TamingLevel(character)) + Rookery.ExtraStablePlaces(RookeryOf(character)?.Level ?? 0);

        /// <summary>The treat that helped is eaten: one of it, if it is one the species loves and the character has it.</summary>
        private void EatTreat(Character character, PetSpecies species, Guid itemId)
        {
            var item = gameData.GetItem(itemId);
            if (item == null || !species.Treats.Any(t => string.Equals(t, item.Name, StringComparison.OrdinalIgnoreCase))) return;
            var inventory = inventories.Get(character.Id);
            var stack = inventory.GetAllItems().FirstOrDefault(x => x.ItemId == itemId && !x.Equipped && x.Amount > 0);
            if (stack.IsNull()) return;
            inventory.RemoveItem(stack, 1);
        }

        // ---------------------------------------------------------------- gatherer pets

        /// <summary>
        ///     What the pet out with a character adds to its gathering (the gather skills in its slots, added up): a
        ///     chance of one more of a drop, better drop odds, and the chance of a find when nothing dropped.
        /// </summary>
        /// <summary>A woken pet whose pet item the character no longer has, worn or carried (sold, gifted, banked): it sleeps again.</summary>
        public static bool ItemGone(GameData gameData, Pet pet) =>
            pet.ItemId != null && !gameData.GetAllPlayerItems(pet.CharacterId).Any(x => x.ItemId == pet.ItemId.Value && x.Amount > 0);

        /// <summary>The battle pet a character woke from this kind of pet item (in the stable or the pet home), or null.</summary>
        public static Pet WokenFrom(GameData gameData, Guid characterId, Guid itemId) =>
            gameData.GetPets(characterId)?.FirstOrDefault(p => IsBattlePet(p) && p.ItemId == itemId);

        /// <summary>How many of <paramref name="asked"/> may be sold so that one of the <paramref name="owned"/> stays for its pet.</summary>
        public static long Spare(long owned, long asked) => Math.Max(0, Math.Min(asked, owned - 1));

        public static PetGatherBonus GatherBonusOf(GameData gameData, Guid characterId)
        {
            var pet = gameData.GetActivePet(characterId);
            if (pet == null || string.IsNullOrEmpty(pet.Species) || ItemGone(gameData, pet)) return default;
            var bonus = new PetGatherBonus();
            // its owner's skill tree (Beastmaster): Trick Training's slot counts, and Keen Senses makes the skills stronger
            var build = SkillTreeManager.BuildOf(gameData, characterId); // kept parsed: this runs every gathering round
            var taming = Math.Max(1, gameData.GetCharacterSkills(gameData.GetCharacter(characterId)?.SkillsId ?? Guid.Empty)?.TamingLevel ?? 1);
            var count = BattlePets.SkillSlots(taming, pet.Stage) + build.ExtraPetSkillSlots;
            // and what the owner wears (the Beastmaster line's PET_GATHERING), added to the tree's as in a fight
            var stronger = 1 + Math.Max(0, build.Passives()[GearStat.PetGathering] + WornPetStat(gameData, characterId, GearStat.PetGathering));
            foreach (var id in (pet.Slots ?? "").Split(',').Take(count))
            {
                var skill = BattlePets.GetSkill(id);
                if (skill == null) continue;
                switch (skill.Gather)
                {
                    case RavenNest.Combat.PetGatherBonus.ExtraResource: bonus.ExtraResource += skill.GatherAmount * stronger; break;
                    case RavenNest.Combat.PetGatherBonus.RareDrop: bonus.RareDrop += skill.GatherAmount * stronger; break;
                    case RavenNest.Combat.PetGatherBonus.BonusItem: bonus.BonusItem += skill.GatherAmount * stronger; break;
                }
            }
            return bonus;
        }

        /// <summary>
        ///     A pet stat summed over what a character wears (the Beastmaster line, docs/taming-gear-design.md in the
        ///     game repo). Pieces without it are skipped before any parsing: this runs every gathering round.
        /// </summary>
        public static double WornPetStat(GameData gameData, Guid characterId, GearStat stat)
        {
            var key = GearStats.Key(stat);
            var total = 0d;
            foreach (var stack in gameData.GetEquippedItems(characterId))
            {
                var item = stack != null ? gameData.GetItem(stack.ItemId) : null;
                var text = item?.ExtraStats;
                if (string.IsNullOrEmpty(text) || text.IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
                total += GearStats.Parse(text)[stat];
            }
            return total;
        }

        // ---------------------------------------------------------------- helpers

        private Pet Create(Character character, PetSpecies species, PetSource source, Item item)
        {
            var pet = new Pet
            {
                Id = Guid.NewGuid(),
                CharacterId = character.Id,
                Name = species.NameAt(0), // its kind's name (not "... Pet"), so evolving renames it too
                DateOfBirth = DateTime.UtcNow,
                Level = 1,
                Experience = 0,
                Health = 1,
                Happiness = 1,
                Prefab = item?.GenericPrefab ?? species.ModelAt(0),
                Species = species.Id,
                Stage = 0,
                Source = (int)source,
                ItemId = item?.Id,
                // the first pet goes straight out
                Active = !gameData.GetPets(character.Id).Any(p => IsBattlePet(p) && p.Active),
            };
            FillSlots(pet, species, SlotCount(character, pet));
            gameData.Add(pet);
            return pet;
        }

        /// <summary>Learned skills not in a slot go into the empty ones, in learning order.</summary>
        private static void FillSlots(Pet pet, PetSpecies species, int count)
        {
            if (species == null) return;
            var slots = Slots(pet, count);
            foreach (var skill in species.SkillsAt(pet.Level, pet.Stage))
            {
                if (slots.Contains(skill.Id)) continue;
                var free = Array.IndexOf(slots, "");
                if (free < 0) break;
                slots[free] = skill.Id;
            }
            var filled = string.Join(",", slots);
            if (pet.Slots != filled) pet.Slots = filled;
        }

        private static string[] Slots(Pet pet, int count)
        {
            var parts = (pet.Slots ?? "").Split(',').Select(s => s.Trim()).ToList();
            while (parts.Count < count) parts.Add("");
            return parts.Take(Math.Max(count, 0)).ToArray();
        }

        private static string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var chars = name.Trim().Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '\'' || c == '-' || c == '_').ToArray();
            var clean = string.Join(" ", new string(chars).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (clean.Length == 0) return null;
            return clean.Length > BattlePets.MaxNameLength ? clean.Substring(0, BattlePets.MaxNameLength).Trim() : clean;
        }

        private static bool IsBattlePet(Pet p) => p != null && !string.IsNullOrEmpty(p.Species);

        // the pets in the stable, eggs too; those in the pet home take no place
        private int Count(Guid characterId) => gameData.GetPets(characterId).Count(p => IsBattlePet(p) && !p.AtHome);

        private Pet Find(Guid characterId, Guid petId)
        {
            var pet = gameData.GetPet(petId);
            return pet != null && pet.CharacterId == characterId && IsBattlePet(pet) ? pet : null;
        }

        private bool Has(Character character, Guid itemId) =>
            inventories.Get(character.Id).GetAllItems().Any(x => x.ItemId == itemId && x.Amount > 0);

        private int TamingLevel(Character character) => Math.Max(1, gameData.GetCharacterSkills(character.SkillsId)?.TamingLevel ?? 1);

        private PetResult Ok(Character character, Pet pet) =>
            new PetResult { Status = PetResultStatus.Ok, Pet = pet != null ? Map(pet) : null, Pets = Stable(character.Id), StableSize = StableSize(character), Home = HomeOf(character.Id), HomeSize = BattlePets.HomePlaces };

        public static BattlePet Map(Pet p) => new BattlePet
        {
            Id = p.Id,
            CharacterId = p.CharacterId,
            Name = p.Name,
            DateOfBirth = p.DateOfBirth,
            Level = p.Level,
            Experience = p.Experience,
            Prefab = p.Prefab,
            Species = p.Species,
            Stage = p.Stage,
            Slots = p.Slots,
            Source = p.Source,
            ItemId = p.ItemId,
            Active = p.Active,
            AtHome = p.AtHome,
            PlayTime = p.PlayTime,
        };

        /// <summary>
        ///     A character that has just left this session: a leaving player's last pet experience is sent as they go,
        ///     and the remove can be handled first (each command runs on its own), so it would be lost otherwise.
        /// </summary>
        private Character JustLeft(SessionToken token, Guid characterId)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return null;
            var character = gameData.GetCharacter(characterId);
            return character != null && character.UserIdLock == null && character.PrevUserIdLock == session.UserId ? character : null;
        }

        private Character GetCharacter(SessionToken token, Guid characterId)
        {
            var session = gameData.GetSession(token.SessionId);
            if (session == null) return null;
            return gameData.GetActiveSessionCharacters(session)?.FirstOrDefault(x => x.Id == characterId);
        }
    }
}
