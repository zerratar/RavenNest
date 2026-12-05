using System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Game;
using RavenNest.BusinessLogic.Net;
using RavenNest.Models;
using RavenNest.Sessions;

namespace RavenNest.Controllers
{
    /// <summary>
    ///     The tower for the game (the game's docs/tower-design.md): the stream's part and its objectives, what happens
    ///     on the part, boss attempts and clears. Always the calling game session's stream. "floor" in the routes is
    ///     the part's step (from when parts were called floors).
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class TowerController : GameApiController
    {
        private readonly TowerManager tower;

        public TowerController(
            ILogger<TowerController> logger,
            GameData gameData,
            IAuthManager authManager,
            SessionInfoProvider sessionInfoProvider,
            SessionManager sessionManager,
            TowerManager tower,
            ISecureHasher secureHasher)
            : base(logger, gameData, authManager, sessionInfoProvider, sessionManager, secureHasher)
        {
            this.tower = tower;
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet]
        public TowerState Get()
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.GetState(token);
        }

        /// <summary>
        ///     Development only: puts the calling stream's climb on a step (the game's tests of a floor nobody has
        ///     climbed to). Any server that is not running as Development answers nothing and changes nothing.
        /// </summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("{floor}/dev-step")]
        public TowerState DevStep(int floor)
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase)) return null;
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.DevSetStep(token, floor);
        }

        /// <summary>The stream's best climbers, for the stone and the statue at the tower's foot in the main world.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("climbers")]
        public TowerClimberInfo[] Climbers()
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.Climbers(token);
        }

        /// <summary>What happened on the part since the last report: "defeat-hall-goblin:3;kills:5;find-boots:1".</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("{floor}/progress/{counts}")]
        public TowerState Progress(int floor, string counts)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.AddProgress(token, floor, Uri.UnescapeDataString(counts ?? ""));
        }

        /// <summary>Kills per character and kind in the tower, for the characters' own quests.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("kills")]
        public bool Kills([FromBody] TowerKillReport report)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            tower.AddCharacterKills(token, report);
            return true;
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("{floor}/boss")]
        public TowerState BossStarted(int floor)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.BossStarted(token, floor);
        }

        /// <summary>The fastest kills of the bosses the stream has beaten: the stream's own and the world's.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("records")]
        public TowerRecord[] Records()
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.Records(token);
        }

        /// <summary>One boss's fastest kills.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("records/{floor}")]
        public TowerRecord[] Records(int floor)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.Records(token, floor);
        }

        /// <summary>A Tower Boss Scroll read by a character: with floor 0 every beaten boss that is away is back at once, else that part's.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("{floor}/scroll/{characterId}")]
        public TowerScrollResult Scroll(int floor, Guid characterId)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.UseScroll(token, floor, characterId);
        }

        /// <summary>
        ///     A gate was cleared (dungeons from v0.9.8): its rank (E = 0 to S = 5), the part whose guardian guarded it,
        ///     red, the extra chest rolls its goal earned, and everyone who went in. What they found.
        /// </summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("gate/{rank}/{step}/{red}/{extra}")]
        public EventItemReward[] GateCleared(int rank, int step, bool red, int extra, Many<Guid> characterIds)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.GateCleared(token, rank, step, red, extra, characterIds?.Values);
        }

        /// <summary>
        ///     A break was won (raids from v0.9.8): paid as a cleared gate of its rank, counted as a won raid for quests
        ///     and achievements. Games from v0.9.8.2a; older ones send breaks to the gate route above.
        /// </summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("break/{rank}/{step}/{red}")]
        public EventItemReward[] BreakWon(int rank, int step, bool red, Many<Guid> characterIds)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.GateCleared(token, rank, step, red, 0, characterIds?.Values, isBreak: true);
        }

        /// <summary>The session's characters with !auto tower on.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("auto")]
        public Guid[] AutoJoiners()
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.AutoJoiners(token);
        }

        /// <summary>!auto tower on or off for a character of the session.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("auto/{characterId}/{on}")]
        public bool AutoJoin(Guid characterId, bool on)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.SetAutoJoin(token, characterId, on);
        }

        /// <summary>The session's characters with a !tower skill: the skill of each (RavenNest.Models.Skill as a number).</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("skill")]
        public System.Collections.Generic.Dictionary<Guid, int> CombatStyles()
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.CombatStyles(token);
        }

        /// <summary>!tower skill for a character of the session; -1 clears it.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("skill/{characterId}/{skill}")]
        public bool CombatStyle(Guid characterId, int skill)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.SetCombatStyle(token, characterId, skill < 0 ? null : skill);
        }

        /// <summary>The guardian fell: everyone who took part, and whose blows landed last.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("{floor}/cleared")]
        public TowerClearResult Cleared(int floor, [FromBody] TowerClearReport report)
        {
            var token = GetSessionToken();
            AssertSessionTokenValidity(token);
            return tower.BossWon(token, floor, report);
        }
    }
}
