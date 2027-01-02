using System;
using System.Linq;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    ///     Enchanted gear that was used up as a skin before PlayerInventory.PickSkin (until 2026-12-31): an outfit putting
    ///     its looks on, or the website's skin list, took the first piece of that item it found, enchanted or not. The
    ///     pieces that are known to have gone that way come back as they were, from the backup before it happened.
    /// </summary>
    public sealed class UsedUpGear
    {
        public sealed class Piece
        {
            public Guid Character;
            public Guid Item;
            public string Name;
            public string Enchantment;
            public string Sockets;
            public Guid? Look;
        }

        public static readonly Piece[] Pieces =
        {
            new Piece
            {
                Character = new Guid("11aac174-7ce6-4c88-85ae-9c37e14e793b"),
                Item = new Guid("b4e24ef4-d455-c23a-884a-c6a47a058ba7"),
                Name = "Atlarus Dagger of Healing +63",
                Enchantment = "DEFENSE:12%;CRIT_CHANCE:1%;WOODCUTTING:10%;HEALING:22%;ATTACK_SPEED:1%;GATHERING:3%;CRIT_DAMAGE:11%;AIM:3%",
                Sockets = "0b8a05fa-2572-633f-98fe-c375f709a74f,0b8a05fa-2572-633f-98fe-c375f709a74f,0b8a05fa-2572-633f-98fe-c375f709a74f",
                Look = new Guid("72d7cc46-32b9-4e76-9c80-64796a6657e2"), // the Candy Cane
            },
            new Piece
            {
                Character = new Guid("b1df9e00-2476-44bf-9068-a768a3101de0"),
                Item = new Guid("3f53fecf-b913-4dda-8c63-08b724d4914c"),
                Name = "Ether Gloves of Slayer +17",
                Enchantment = "SLAYER:17%",
                Sockets = "2413fa12-d6a1-bc3d-ad5f-454eafba9f5c,6a9c99b7-7a0a-4731-ad47-5663c8fc070f",
            },
            new Piece
            {
                Character = new Guid("b1df9e00-2476-44bf-9068-a768a3101de0"),
                Item = new Guid("c3fae08a-a72a-4d86-b213-bb3ca4786f8c"),
                Name = "Ether Boots of Woodcutting +78",
                Enchantment = "ALCHEMY:16%;ARMOR:14%;ATTACK:15%;WOODCUTTING:23%;DEFENSE:10%",
                Sockets = "2413fa12-d6a1-bc3d-ad5f-454eafba9f5c,6a9c99b7-7a0a-4731-ad47-5663c8fc070f",
            },
            // the other one of the first character's two, the same way two days later (2027-01-01)
            new Piece
            {
                Character = new Guid("11aac174-7ce6-4c88-85ae-9c37e14e793b"),
                Item = new Guid("b4e24ef4-d455-c23a-884a-c6a47a058ba7"),
                Name = "Atlarus Dagger of Aim +81",
                Enchantment = "FARMING:10%;HEALING:5%;GATHERING:12%;ARMOR_PENETRATION:11%;ATTACK_SPEED:7%;AIM:17%;CRIT_DAMAGE:17%;ATTACK:2%",
                Sockets = "0b8a05fa-2572-633f-98fe-c375f709a74f,0b8a05fa-2572-633f-98fe-c375f709a74f,0b8a05fa-2572-633f-98fe-c375f709a74f",
                Look = new Guid("72d7cc46-32b9-4e76-9c80-64796a6657e2"), // the Candy Cane
            },
        };

        private readonly ILogger<UsedUpGear> logger;
        private readonly GameData gameData;
        private readonly PlayerInventoryProvider inventories;

        public UsedUpGear(ILogger<UsedUpGear> logger, GameData gameData, PlayerInventoryProvider inventories)
        {
            this.logger = logger;
            this.gameData = gameData;
            this.inventories = inventories;
        }

        /// <summary>Puts them in the bag, each once: a server setting marks every piece that was given.</summary>
        public void GiveBack()
        {
            for (var i = 0; i < Pieces.Length; i++)
            {
                var piece = Pieces[i];
                try
                {
                    var setting = gameData.GetOrCreateServerSettings("grant:used-up-gear:2026-12-31:" + i);
                    if (setting.Value == "done") continue;
                    if (gameData.GetCharacter(piece.Character) == null || gameData.GetItem(piece.Item) == null) continue;
                    if (!inventories.Get(piece.Character).TryAddItem(piece.Item, 1, out _, soulbound: true, enchantment: piece.Enchantment,
                        name: piece.Name, transmogrificationId: piece.Look, sockets: piece.Sockets))
                    {
                        logger.LogError("Could not give back " + piece.Name + " to character " + piece.Character + ".");
                        continue;
                    }
                    setting.Value = "done";
                    logger.LogWarning("Gave back " + piece.Name + " to character " + piece.Character + " (it was used up as a skin).");
                }
                catch (Exception exc)
                {
                    logger.LogError("Could not give back " + piece.Name + ": " + exc);
                }
            }
        }
    }
}
