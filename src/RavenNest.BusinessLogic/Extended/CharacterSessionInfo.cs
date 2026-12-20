using RavenNest.Models;
using System;

namespace RavenNest.BusinessLogic.Extended
{
    public class CharacterSessionInfo
    {
        public DateTime Started { get; internal set; }
        public DateTime SkillsUpdated { get; set; }
        public string OwnerDisplayName { get; set; }
        public string OwnerUserName { get; set; }
        /// <summary>The stream owner's account, to link to the channel they stream on (Twitch or Kick).</summary>
        public Guid OwnerUserId { get; set; }
    }

}
