using RavenNest.DataAnnotations;
using System;

namespace RavenNest.DataModels
{
    public partial class Character : Entity<Character>
    {
        [PersistentData] private Guid skillsId;
        [PersistentData] private Guid syntyAppearanceId;
        [PersistentData] private Guid userId;
        [PersistentData] private Guid? prevUserIdLock;
        [PersistentData] private Guid stateId;
        [PersistentData] private Guid statisticsId;
        [PersistentData] private Guid originUserId;
        [PersistentData] private DateTime created;
        [PersistentData] private string name;
        [PersistentData] private string description;
        [PersistentData] private Guid? userIdLock;
        [PersistentData] private DateTime? lastUsed;
        [PersistentData] private int characterIndex;
        [PersistentData] private string identifier;
        [PersistentData] private Guid? titleId;
        /// <summary>
        ///     When its player deleted it from the website, or null. A deleted character is held for 7 days
        ///     (GameData.DeletedCharacterHold) and can be restored in that time; meanwhile GameData treats it as gone
        ///     everywhere except the restore list. After that the server removes it for good.
        /// </summary>
        [PersistentData] private DateTime? deleted;

        /// <summary>
        ///     When it was stored, or null while it is active. Only active characters can join a stream; an account has 3
        ///     active slots, more for patrons (PlayerManager.ActiveSlots). Stored ones keep everything and are swapped in
        ///     on the website.
        /// </summary>
        [PersistentData] private DateTime? stored;

        //public Guid UserId { get => userId; set => Set(ref userId, value); }
        //public Guid SyntyAppearanceId { get => syntyAppearanceId; set => Set(ref syntyAppearanceId, value); }
        //public Guid SkillsId { get => skillsId; set => Set(ref skillsId, value); }
        //[Obsolete] public Guid StatisticsId { get => statisticsId; set => Set(ref statisticsId, value); }
        //public Guid StateId { get => stateId; set => Set(ref stateId, value); }
        //public Guid OriginUserId { get => originUserId; set => Set(ref originUserId, value); }
        //public DateTime Created { get => created; set => Set(ref created, value); }
        //public string Name { get => name; set => Set(ref name, value); }
        //public string Description { get => description; set => Set(ref description, value); }
        //public Guid? TitleId { get => titleId; set => Set(ref titleId, value); }
        //public Guid? UserIdLock { get => userIdLock; set => Set(ref userIdLock, value); }
        //public Guid? PrevUserIdLock { get => prevUserIdLock; set => Set(ref prevUserIdLock, value); }
        //public DateTime? LastUsed { get => lastUsed; set => Set(ref lastUsed, value); }
        //public int CharacterIndex { get => characterIndex; set => Set(ref characterIndex, value); }
        //public string Identifier { get => identifier; set => Set(ref identifier, value); }
    }
}
