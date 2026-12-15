using System;
using System.Collections.Concurrent;

namespace RavenNest.BusinessLogic.Extensions
{
    /// <summary>
    ///     Which characters are in the tower right now, by their character state's id, from the flag the game sends with
    ///     each state update (CharacterFlags.InTower). Kept in memory only: it is for the website's "in the tower", and
    ///     the game sends the whole state again when it reconnects after a restart.
    /// </summary>
    public static class TowerPresence
    {
        private static readonly ConcurrentDictionary<Guid, byte> inside = new ConcurrentDictionary<Guid, byte>();

        public static void Set(Guid characterStateId, bool inTower)
        {
            if (inTower) inside[characterStateId] = 1;
            else inside.TryRemove(characterStateId, out _);
        }

        public static bool IsIn(Guid characterStateId) => inside.ContainsKey(characterStateId);
    }
}
