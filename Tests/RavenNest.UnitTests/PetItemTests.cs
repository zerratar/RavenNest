using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Blazor.Services;
using RavenNest.BusinessLogic.Game;
using RavenNest.Combat;
using RavenNest.Models;

namespace RavenNest.UnitTests
{
    [TestClass]
    public class PetItemTests
    {
        [TestMethod]
        public void One_of_a_woken_pets_item_is_not_sold()
        {
            Assert.AreEqual(12, BattlePetManager.Spare(13, 13));
            Assert.AreEqual(4, BattlePetManager.Spare(13, 4));
            Assert.AreEqual(0, BattlePetManager.Spare(1, 1));
            Assert.AreEqual(0, BattlePetManager.Spare(0, 1));
        }

        [TestMethod]
        public void One_pet_goes_with_every_outfit_and_back_again()
        {
            var state = new CharacterOutfits();
            state.GetOrAdd(Skill.Attack).Pet = Guid.NewGuid();
            state.GetOrAdd(Skill.Mining).AnyPet = true;
            var pet = Guid.NewGuid();
            OutfitRules.PetForAll(state, pet);
            foreach (var o in state.Outfits) { Assert.AreEqual(pet, o.Pet); Assert.IsFalse(o.AnyPet); }

            OutfitRules.PetForAll(state, Guid.Empty);
            foreach (var o in CharacterOutfits.Parse(state.ToString()).Outfits) { Assert.AreEqual(Guid.Empty, o.Pet); Assert.IsTrue(o.AnyPet); }
        }

        [TestMethod]
        public void Eggs_and_seeds_are_found_together()
        {
            var seeds = 0;
            foreach (var s in PetEggs.Species)
            {
                var id = PetEggs.ItemId(s.Id);
                if (s.EggName.Contains("Seed", StringComparison.OrdinalIgnoreCase)) seeds++;
                Assert.AreEqual(GearKind.Eggs, GearRules.KindOf(new Item { Id = id, Name = s.EggName, Category = ItemCategory.Resource }));
                Assert.IsTrue(GearRules.Found(id, s.EggName, "egg"), s.EggName);
                Assert.IsTrue(GearRules.Found(id, s.EggName, " Seeds "), s.EggName);
            }
            Assert.IsTrue(seeds > 0);
            Assert.IsFalse(GearRules.Found(Guid.NewGuid(), "Iron Sword", "egg"));
            Assert.IsTrue(GearRules.Found(Guid.NewGuid(), "Iron Sword", "iron"));
        }
    }
}
