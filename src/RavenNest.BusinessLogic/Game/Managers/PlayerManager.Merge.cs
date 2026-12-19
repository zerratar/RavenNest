using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using RavenNest.DataModels;

namespace RavenNest.BusinessLogic.Game
{
    public sealed class AccountMergeCharacter
    {
        public string Name { get; set; }
        public int Index { get; set; }
        public int CombatLevel { get; set; }
        public bool Deleted { get; set; }
        public bool WillBeStored { get; set; }
    }

    /// <summary>What merging another account into yours would do, shown before the player confirms.</summary>
    public sealed class AccountMergePreview
    {
        public Guid OtherUserId { get; set; }
        public string OtherName { get; set; }
        public List<AccountMergeCharacter> Characters { get; set; } = new();
        public long Coins { get; set; }
        public int StashStacks { get; set; }
        public string ClanName { get; set; }
        public int OtherTier { get; set; }
        public int SlotsAfter { get; set; }
        public int ActiveAfter { get; set; }
        public int StoredAfter { get; set; }
        public bool OtherHasVillage { get; set; }
        public int OtherVillageLevel { get; set; }
        public bool MyHasVillage { get; set; }
        public int MyVillageLevel { get; set; }
        /// <summary>Both have a village with progress: the player picks the one to keep.</summary>
        public bool VillageChoice => OtherHasVillage && MyHasVillage;
        public List<string> LoginsMoving { get; set; } = new();
        public List<string> LoginsStaying { get; set; } = new();
        /// <summary>Why the merge cannot happen now, or null.</summary>
        public string Blocked { get; set; }
    }

    public sealed class AccountMergeOutcome
    {
        public bool Done { get; set; }
        public string Message { get; set; }
    }

    /// <summary>
    ///     Merging two accounts: the one signed in keeps everything and takes the other's. Run once, after an OAuth sign in
    ///     proved both are the same person (AccountLinks holds that proof as a pending merge).
    ///     <para>
    ///         What is not taken stays on the old account, which keeps no logins it could be reached by: the village not
    ///         chosen, a login of a platform this account already has, settings and tokens. Nothing is deleted, so a
    ///         mistake can be put right from the log line every merge writes.
    ///     </para>
    /// </summary>
    public partial class PlayerManager
    {
        private static readonly object mergeLock = new object();

        public const string MergedIntoProperty = "merged_into";
        public const string MergedFromProperty = "merged_from";

        private static bool HasVillageProgress(Village v) => v != null && (v.Level > 1 || v.Experience > 0);

        private int CombatLevelOf(Character c)
        {
            var s = gameData.GetCharacterSkills(c.SkillsId);
            if (s == null) return 3;
            return (int)(((s.AttackLevel + s.DefenseLevel + s.HealthLevel + s.StrengthLevel) / 4f) +
                         ((s.RangedLevel + s.MagicLevel + s.HealingLevel) / 8f));
        }

        public AccountMergePreview PreviewAccountMerge(Guid userId, Guid otherUserId)
        {
            var me = gameData.GetUser(userId);
            var other = gameData.GetUser(otherUserId);
            if (me == null || other == null || me.Id == other.Id) return null;

            var p = new AccountMergePreview { OtherUserId = other.Id, OtherName = other.UserName };

            var myTier = Math.Max(me.PatreonTier ?? 0, gameData.GetPatreonUser(me.Id)?.Tier ?? 0);
            p.OtherTier = Math.Max(other.PatreonTier ?? 0, gameData.GetPatreonUser(other.Id)?.Tier ?? 0);
            p.SlotsAfter = ActiveSlotsForTier(Math.Max(myTier, p.OtherTier));

            var myLive = gameData.GetCharactersByUserId(me.Id) ?? Array.Empty<Character>();
            var active = CountActive(myLive);
            var stored = myLive.Count - active;
            foreach (var c in MergeOrder(gameData.GetAllCharactersOfUser(other.Id)))
            {
                var e = new AccountMergeCharacter { Name = c.Name, Index = c.CharacterIndex, CombatLevel = CombatLevelOf(c), Deleted = c.Deleted != null };
                if (!e.Deleted)
                {
                    e.WillBeStored = active >= p.SlotsAfter;
                    if (e.WillBeStored) stored++; else active++;
                }
                p.Characters.Add(e);
            }
            p.ActiveAfter = active;
            p.StoredAfter = stored;

            p.Coins = (long)(gameData.GetResources(other)?.Coins ?? 0);
            p.StashStacks = gameData.GetUserBankItems(other.Id)?.Count ?? 0;
            p.ClanName = gameData.GetClanByOwner(other.Id)?.Name;

            var ov = gameData.GetVillageByUserId(other.Id);
            var mv = gameData.GetVillageByUserId(me.Id);
            p.OtherHasVillage = HasVillageProgress(ov);
            p.OtherVillageLevel = ov?.Level ?? 0;
            p.MyHasVillage = HasVillageProgress(mv);
            p.MyVillageLevel = mv?.Level ?? 0;

            foreach (var a in gameData.GetUserAccess(other.Id))
            {
                var label = Title(a.Platform) + " " + a.PlatformUsername;
                if (gameData.GetUserAccess(me.Id, a.Platform) == null) p.LoginsMoving.Add(label);
                else p.LoginsStaying.Add(label);
            }

            if (gameData.HasActiveSession(other.Id))
                p.Blocked = other.UserName + " is running Ravenfall right now. Stop that game first, then merge.";
            else if (gameData.HasActiveSession(me.Id))
                p.Blocked = "Your game is running right now. Stop it first, then merge.";
            else if (p.ClanName != null && gameData.GetClanByOwner(me.Id) != null)
                p.Blocked = "Both accounts own a clan. Give one away or disband it first.";

            return p;
        }

        /// <summary>Most recently played first, so those get the free active slots; deleted ones last.</summary>
        private static IEnumerable<Character> MergeOrder(IEnumerable<Character> chars) =>
            chars.OrderBy(x => x.Deleted != null).ThenByDescending(x => x.LastUsed ?? DateTime.MinValue).ThenBy(x => x.CharacterIndex);

        private static string Title(string platform) =>
            string.IsNullOrEmpty(platform) ? "" : char.ToUpperInvariant(platform[0]) + platform.Substring(1).ToLowerInvariant();

        public AccountMergeOutcome MergeAccounts(Guid userId, Guid otherUserId, bool keepTheirVillage)
        {
            lock (mergeLock)
            {
                var p = PreviewAccountMerge(userId, otherUserId);
                if (p == null) return new AccountMergeOutcome { Message = "That account is gone or is this one." };
                if (p.Blocked != null) return new AccountMergeOutcome { Message = p.Blocked };

                var me = gameData.GetUser(userId);
                var other = gameData.GetUser(otherUserId);
                var now = DateTime.UtcNow;
                var log = new List<string>();

                // Patreon first, since the higher tier decides the active slots. The lower membership row is not deleted:
                // it stays with the old account.
                var pm = gameData.GetPatreonUser(me.Id);
                var po = gameData.GetPatreonUser(other.Id);
                if (po != null && (pm == null || (po.Tier ?? 0) > (pm.Tier ?? 0)))
                {
                    if (pm != null) pm.UserId = other.Id;
                    po.UserId = me.Id;
                    log.Add("patreon tier " + (po.Tier ?? 0) + " taken");
                }
                if ((other.PatreonTier ?? 0) > (me.PatreonTier ?? 0)) me.PatreonTier = other.PatreonTier;

                // Characters, deleted ones in their hold too (they can be restored here). Free active slots go to the
                // most recently played; the rest come over stored.
                var slots = ActiveSlots(me.Id);
                var mine = gameData.GetAllCharactersOfUser(me.Id).ToList();
                var active = CountActive(mine.Where(x => x.Deleted == null).ToList());
                var name = mine.FirstOrDefault(x => x.Deleted == null)?.Name ?? me.UserName;
                foreach (var c in MergeOrder(gameData.GetAllCharactersOfUser(other.Id).ToList()).ToList())
                {
                    if (c.UserIdLock != null) TakeOutOfGame(c, c.Name + " moved to another account.");
                    var oldIndex = c.CharacterIndex;
                    c.CharacterIndex = FreeCharacterIndex(mine);
                    if (c.Deleted == null)
                    {
                        c.Stored = active < slots ? null : now;
                        if (c.Stored == null) active++;
                    }
                    c.UserId = me.Id;
                    c.Name = name;
                    // a number as an alias would clash with "!join 2" meaning slot 2 here
                    if (!string.IsNullOrEmpty(c.Identifier) && c.Identifier.All(char.IsDigit)) c.Identifier = null;
                    mine.Add(c);
                    log.Add("character " + c.Id + " slot " + oldIndex + "->" + c.CharacterIndex + (c.Deleted != null ? " (deleted)" : c.Stored != null ? " stored" : " active"));
                }

                // Each part on its own: one that fails is logged and the rest still happen, so a merge never stops halfway
                // with the logins left on the old account.
                void Step(string what, Action a)
                {
                    try { a(); }
                    catch (Exception exc)
                    {
                        log.Add(what + " FAILED");
                        logger.LogError("Account merge " + other.Id + " into " + me.Id + ": " + what + " failed: " + exc);
                    }
                }

                Step("stash", () =>
                {
                var stash = gameData.GetUserBankItems(other.Id)?.ToList() ?? new List<UserBankItem>();
                foreach (var s in stash) s.UserId = me.Id;
                if (stash.Count > 0) log.Add(stash.Count + " stash stacks");
                });

                Step("coins", () =>
                {
                var ro = gameData.GetResources(other);
                if (ro != null && ro.Coins > 0)
                {
                    var rm = gameData.GetResources(me);
                    if (rm != null)
                    {
                        rm.Coins += ro.Coins;
                        log.Add((long)ro.Coins + " coins");
                        ro.Coins = 0;
                    }
                }
                });

                Step("loyalty", () => MergeLoyalty(me, other, log));

                Step("loyalty rewards", () =>
                {
                foreach (var r in gameData.GetClaimedLoyaltyRewards(other.Id)?.ToList() ?? new List<UserClaimedLoyaltyReward>()) r.UserId = me.Id;
                });

                Step("clan", () =>
                {
                var clan = gameData.GetClanByOwner(other.Id);
                if (clan != null && gameData.GetClanByOwner(me.Id) == null)
                {
                    clan.UserId = me.Id;
                    log.Add("clan " + clan.Name);
                }
                });

                Step("village", () =>
                {
                // One village: the one with progress, or the one picked when both have it. The other stays behind.
                var ov = gameData.GetVillageByUserId(other.Id);
                var mv = gameData.GetVillageByUserId(me.Id);
                var takeTheirs = HasVillageProgress(ov) && (!HasVillageProgress(mv) || keepTheirVillage);
                if (takeTheirs)
                {
                    if (mv != null) mv.UserId = other.Id;
                    ov.UserId = me.Id;
                    var myStories = gameData.GetVillageStories(me.Id).ToList();
                    var theirStories = gameData.GetVillageStories(other.Id).ToList();
                    foreach (var s in myStories) s.StreamerUserId = other.Id;
                    foreach (var s in theirStories) s.StreamerUserId = me.Id;
                    log.Add("village of " + other.UserName + " kept (level " + ov.Level + ")");
                }
                else if (HasVillageProgress(ov))
                {
                    log.Add("village of " + other.UserName + " left behind (level " + ov.Level + ")");
                }
                });

                Step("unlocks", () =>
                {
                // unlocks are things earned, not progress: both sets are kept
                var myUnlocks = gameData.GetStreamerUnlocks(me.Id).Select(x => x.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var u in gameData.GetStreamerUnlocks(other.Id).ToList())
                    if (!myUnlocks.Contains(u.Key)) u.StreamerUserId = me.Id;
                var myLooks = gameData.GetBoatLookUnlocks(me.Id).Select(x => x.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var b in gameData.GetBoatLookUnlocks(other.Id).ToList())
                    if (!myLooks.Contains(b.Key)) b.UserId = me.Id;
                var myAchievements = gameData.GetUserAchievements(me.Id).Select(x => x.AchievementId).ToHashSet();
                foreach (var a in gameData.GetUserAchievements(other.Id))
                    if (!myAchievements.Contains(a.AchievementId)) a.UserId = me.Id;
                });

                Step("devices", () =>
                {
                foreach (var d in gameData.GetClientDevices(other.Id)?.ToList() ?? new List<ClientDevice>()) d.UserId = me.Id;
                });
                Step("notifications", () =>
                {
                foreach (var n in gameData.GetNotifications(other.Id)?.ToList() ?? new List<UserNotification>()) n.UserId = me.Id;
                });

                foreach (var a in gameData.GetUserAccess(other.Id).ToList())
                {
                    if (gameData.GetUserAccess(me.Id, a.Platform) != null) continue;
                    a.UserId = me.Id;
                    a.Updated = now;
                    log.Add("login " + a.Platform + " " + a.PlatformUsername);
                }

                if (string.IsNullOrEmpty(me.PasswordHash) && !string.IsNullOrEmpty(other.PasswordHash)) me.PasswordHash = other.PasswordHash;
                if (string.IsNullOrEmpty(me.Email) && !string.IsNullOrEmpty(other.Email)) me.Email = other.Email;

                gameData.SetUserProperty(other.Id, MergedIntoProperty, me.Id.ToString());
                var from = gameData.GetUserProperty(me.Id, MergedFromProperty);
                gameData.SetUserProperty(me.Id, MergedFromProperty, string.IsNullOrEmpty(from) ? other.Id.ToString() : from + "," + other.Id);

                // a merge is not a swap: the player can arrange the active ones right away
                gameData.SetUserProperty(me.Id, CharacterSwapProperty, "");

                logger.LogInformation("Account merge: " + other.UserName + " (" + other.Id + ") into " + me.UserName + " (" + me.Id + "): " + string.Join("; ", log));
                var came = p.Characters.Count(x => !x.Deleted);
                return new AccountMergeOutcome
                {
                    Done = true,
                    Message = came == 0 ? "Merged." :
                        "Merged. " + came + " character" + (came == 1 ? "" : "s") + " came over" +
                        (p.Characters.Any(x => x.WillBeStored) ? ", some of them stored. Pick which are active on your characters page." : ".")
                };
            }
        }

        /// <summary>
        ///     Loyalty both ways: the other account's loyalty to streamers, and (if it streamed) its viewers' loyalty to it.
        ///     Two rows for the same pair become one: points, bits and subs added up, the higher level and playtime kept.
        /// </summary>
        private void MergeLoyalty(User me, User other, List<string> log)
        {
            var moved = 0;
            foreach (var l in gameData.GetUserLoyalties(other.Id).ToList())
            {
                var target = gameData.GetUserLoyalty(me.Id, l.StreamerUserId == other.Id ? me.Id : l.StreamerUserId);
                if (l.StreamerUserId == other.Id) l.StreamerUserId = me.Id;
                if (target == null || target.Id == l.Id) { l.UserId = me.Id; moved++; continue; }
                AddLoyalty(target, l);
                gameData.Remove(l);
                moved++;
            }
            foreach (var l in gameData.GetStreamerLoyalties(other.Id).ToList())
            {
                var target = gameData.GetUserLoyalty(l.UserId, me.Id);
                if (target == null) { l.StreamerUserId = me.Id; moved++; continue; }
                AddLoyalty(target, l);
                gameData.Remove(l);
                moved++;
            }
            if (moved > 0) log.Add(moved + " loyalty rows");
        }

        private static void AddLoyalty(UserLoyalty into, UserLoyalty from)
        {
            if (from.Points > 0) into.Points += from.Points;
            if (from.CheeredBits > 0) into.CheeredBits += from.CheeredBits;
            if (from.GiftedSubs > 0) into.GiftedSubs += from.GiftedSubs;
            if (from.Level > into.Level || (from.Level == into.Level && from.Experience > into.Experience))
            {
                into.Level = from.Level;
                into.Experience = from.Experience;
            }
            if (TimeSpan.TryParse(from.Playtime, out var a) && (!TimeSpan.TryParse(into.Playtime, out var b) || a > b))
                into.Playtime = from.Playtime;
        }
    }
}
