using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.BusinessLogic.Game;
using RavenNest.DataModels;

namespace RavenNest.UnitTests
{
    /// <summary>What a skin or a recipe uses up: never enchanted gear (ZaCarry's Atlarus Dagger, 2026-12-31).</summary>
    [TestClass]
    public class SkinPickTests
    {
        private static readonly Guid Dagger = new Guid("b4e24ef4-d455-c23a-884a-c6a47a058ba7");
        private static readonly Guid Cane = new Guid("72d7cc46-32b9-4e76-9c80-64796a6657e2");

        private static InventoryItem Stack(string enchantment = null, string sockets = null, Guid? look = null, bool worn = false, long amount = 1, Guid? item = null) => new InventoryItem
        {
            Id = Guid.NewGuid(), ItemId = item ?? Dagger, Amount = amount, Equipped = worn, Enchantment = enchantment, Sockets = sockets, TransmogrificationId = look,
        };

        [TestMethod]
        public void AnEnchantedPiece_IsNeverUsedAsASkin()
        {
            // as it was: the dagger that just came off, enchanted, gemmed and with the Candy Cane on it, and the one still worn
            var bag = new[] { Stack("HEALING:22%", "a,b,c", Cane), Stack("AIM:17%", "a,b,c", Cane, worn: true) };
            Assert.IsNull(PlayerInventory.PickSkin(bag, Dagger, Guid.NewGuid(), gemsToo: false));
            Assert.IsNull(PlayerInventory.PickSkin(bag, Dagger, Guid.NewGuid(), gemsToo: true));

            var plain = Stack();
            Assert.AreSame(plain, PlayerInventory.PickSkin(bag.Append(plain), Dagger, Guid.NewGuid(), gemsToo: true));
        }

        [TestMethod]
        public void ThePlainestPiece_IsUsedFirst()
        {
            var gems = Stack(sockets: "a");
            var looked = Stack(look: Cane);
            var plain = Stack(amount: 3);
            Assert.AreSame(plain, PlayerInventory.PickSkin(new[] { gems, looked, plain }, Dagger, Guid.NewGuid(), gemsToo: true));
            Assert.AreSame(looked, PlayerInventory.PickSkin(new[] { gems, looked }, Dagger, Guid.NewGuid(), gemsToo: true));
            // gems only when the player picked it by hand, never for an outfit
            Assert.AreSame(gems, PlayerInventory.PickSkin(new[] { gems }, Dagger, Guid.NewGuid(), gemsToo: true));
            Assert.IsNull(PlayerInventory.PickSkin(new[] { gems }, Dagger, Guid.NewGuid(), gemsToo: false));
        }

        [TestMethod]
        public void WornOtherAndTheTargetItself_AreLeftAlone()
        {
            var target = Stack();
            Assert.IsNull(PlayerInventory.PickSkin(new[] { target, Stack(worn: true), Stack(item: Cane), Stack(amount: 0), null }, Dagger, target.Id, gemsToo: true));
        }

        [TestMethod]
        public void ARecipe_NeverTakesAnEnchantedOrWornRing()
        {
            var bag = new[] { Stack("ALCHEMY:22%", worn: true), Stack("ALCHEMY:4%"), Stack(sockets: "a"), Stack(look: Cane), Stack(worn: true) };
            Assert.IsNull(PlayerInventory.PickIngredient(bag, Dagger));
            var few = Stack(amount: 1);
            var many = Stack(amount: 5);
            Assert.AreSame(many, PlayerInventory.PickIngredient(bag.Append(few).Append(many), Dagger));
        }

        [TestMethod]
        public void WhatComesBack_IsReadAsEnchantedGear()
        {
            foreach (var piece in UsedUpGear.Pieces)
            {
                Assert.AreEqual(piece.Enchantment.Split(';').Length, PlayerInventory.GetItemEnchantments(piece.Enchantment).Count, piece.Name);
                Assert.IsTrue(piece.Sockets.Split(',').All(x => RavenNest.Combat.Gems.IsGem(Guid.Parse(x))), piece.Name);
            }
        }
    }
}
