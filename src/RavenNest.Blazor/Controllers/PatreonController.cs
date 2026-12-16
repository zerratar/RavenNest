using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Game;

namespace RavenNest.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PatreonController : GameApiController
    {
        private readonly GameData gameData;
        private readonly IAuthManager authManager;
        private readonly IPatreonManager patreonManager;
        private readonly SessionInfoProvider sessionInfoProvider;
        private readonly SessionManager sessionManager;
        private readonly GameManager gameManager;
        private readonly IClanManager clanManager;
        private readonly ISecureHasher secureHasher;
        private readonly ILogger<GameController> logger;

        public PatreonController(
            ILogger<GameController> logger,
            GameData gameData,
            IAuthManager authManager,
            IPatreonManager patreonManager,
            SessionInfoProvider sessionInfoProvider,
            SessionManager sessionManager,
            GameManager gameManager,
            IClanManager clanManager,
            ISecureHasher secureHasher)
            : base(logger, gameData, authManager, sessionInfoProvider, sessionManager, secureHasher)
        {
            this.logger = logger;
            this.gameData = gameData;
            this.authManager = authManager;
            this.patreonManager = patreonManager;
            this.sessionInfoProvider = sessionInfoProvider;
            this.sessionManager = sessionManager;
            this.gameManager = gameManager;
            this.clanManager = clanManager;
            this.secureHasher = secureHasher;
        }

        [HttpGet]
        public string Get()
        {
            return "this is api, yes.";
        }

        /// <summary>
        ///     The thank-you boards' names (the tavern's board and the Founders' Wall in the game, the credits page):
        ///     Twitch names, tiers, the year the support began and whether it goes on, the highest tier first. Public; no
        ///     Patreon names and no amounts.
        /// </summary>
        [HttpGet("thanks")]
        public System.Collections.Generic.IReadOnlyList<RavenNest.Models.PatreonThanks> GetThanks() => patreonManager.Thanks();

        /// <summary>
        ///     Patreon's webhook: a pledge was made, changed or ended. What it says is not used, as anyone can post here:
        ///     it only makes the server read Patreon's own member list sooner, and that sets the tiers.
        /// </summary>
        [HttpPost]
        public string OnWebHookReceived()
        {
            PatreonSupporterWatcher.AskForSync();
            return "OK";
        }
    }
}
