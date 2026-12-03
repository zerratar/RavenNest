using RavenNest.BusinessLogic.Models.Patreon.API;
using RavenNest.DataModels;
using RavenNest.Models;
using RavenNest.Sessions;
using System.Threading.Tasks;

namespace RavenNest.BusinessLogic.Game
{
    public interface IPatreonManager
    {
        Task<UserPatreon> LinkAsync(SessionInfo session, string code);
        Task<PatreonTier> GetTierByCentsAsync(decimal pledgeAmountCents);
        Task<PatreonTier> GetTierByLevelAsync(int tierLevel);
        string GetRedirectUrl();
        void Unlink(SessionInfo session);

        // the thank-you boards (PatreonManager.Supporters.cs)
        Task<string> SyncSupportersAsync(bool mayRefreshToken);
        System.Collections.Generic.IReadOnlyList<PatreonThanks> Thanks();
        bool IsHiddenFromThanks(System.Guid userId);
        void SetHiddenFromThanks(System.Guid userId, bool hidden);
        bool SetSupporterAccount(System.Guid supporterId, System.Guid? userId);
        bool SetSupporterHidden(System.Guid supporterId, bool hidden);
        string LastSyncResult { get; set; }
        System.DateTime? LastSyncTime { get; set; }
    }
}
