using RavenNest.DataAnnotations;
using System;

namespace RavenNest.DataModels
{
    /// <summary>
    ///     One fighter's part in a won tower boss fight (the tower records, v0.9.8.2a; Luan on Discord, 2026-12-03):
    ///     the damage, healing and damage taken the game's meter counted, with the fight's step, length and stream, so
    ///     the website's records list the fastest kills with their team and the highest damage per second without
    ///     reading the clears again. Kept from v0.9.8.2a on; older kills have none.
    /// </summary>
    public partial class TowerClearFighter : Entity<TowerClearFighter>
    {
        [PersistentData] private Guid clearId;
        [PersistentData] private Guid userId;
        [PersistentData] private Guid characterId;
        [PersistentData] private int floor;
        [PersistentData] private long damage;
        [PersistentData] private long healing;
        [PersistentData] private long taken;
        [PersistentData] private double seconds;
        [PersistentData] private DateTime cleared;
    }
}
