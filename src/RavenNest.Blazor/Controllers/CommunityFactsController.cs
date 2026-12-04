using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RavenNest.Blazor.Services.Knowledge;

namespace RavenNest.Controllers
{
    /// <summary>
    ///     The fact store for the Discord community bot: search, record a gap, propose a fact,
    ///     ask for a refresh.
    /// </summary>
    /// <remarks>
    ///     The bot answers players from what is written down here, so this is the one way anything
    ///     outside the server process reaches the facts. It can read what an administrator has
    ///     published, and it can add to the two lists an administrator reads (the gaps and the
    ///     review queue). It cannot edit or remove anything, and it publishes only one thing: an
    ///     answer the owner read and posted to a member (posted, a few a day at most). It can ask for the generated
    ///     facts to be generated again now (a release was announced), which changes nothing the
    ///     next refresh would not have changed by itself.
    ///
    ///     <para>
    ///     Everything that carries text is a POST with a JSON body, so what a member wrote never
    ///     lands in a URL, and so never in an access log or a proxy's history.
    ///     </para>
    ///
    ///     <para>
    ///     Let in by <see cref="CommunityGuard"/>: this machine or a configured address, and the
    ///     shared key, both. With no key configured the API answers 404, so a server nobody set up
    ///     for the bot does not have it at all.
    ///     </para>
    ///
    ///     <para>
    ///     Bodies are read and written here rather than by model binding, so the shape the bot was
    ///     promised does not move when the site's JSON settings do, and so the guard runs before a
    ///     single byte of the body is looked at.
    ///     </para>
    /// </remarks>
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("api/community/facts")]
    [ApiController]
    public class CommunityFactsController : ControllerBase
    {
        private const int MaxBodyBytes = 32 * 1024;

        private const int MaxQueryLength = 500;
        private const int MaxTitleLength = 200;
        private const int MaxBodyLength = 4000;
        private const int MaxNoteLength = 500;
        private const int MaxOriginLength = 64;
        private const int MaxReasonLength = 200;
        private const int MaxLinkLength = 500;
        private const int MaxTags = 10;
        private const int MaxTagLength = 40;

        /// <summary>
        ///     How many proposals from Discord may wait at once. A bot gone wrong should fill a
        ///     queue of two hundred, not the disk.
        /// </summary>
        private const int MaxWaitingProposals = 200;

        private const string DefaultOrigin = "discord";

        private static readonly JsonSerializerOptions JsonIn = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        private static readonly JsonSerializerOptions JsonOut = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static DateTime lastRefusalLogged = DateTime.MinValue;

        private readonly ILogger<CommunityFactsController> logger;
        private readonly FactService facts;
        private readonly KnowledgeRefreshGate refreshGate;
        private readonly CommunitySettings settings;

        public CommunityFactsController(
            ILogger<CommunityFactsController> logger,
            FactService facts,
            KnowledgeRefreshGate refreshGate,
            IOptions<CommunitySettings> settings)
        {
            this.logger = logger;
            this.facts = facts;
            this.refreshGate = refreshGate;
            this.settings = settings?.Value;
        }

        [HttpPost("search")]
        public async Task<IActionResult> Search()
        {
            var refused = Refuse();
            if (refused != null) return refused;

            var request = await ReadAsync<SearchRequest>();
            if (request == null) return Bad("The body must be a JSON object.");

            var query = (request.Query ?? "").Trim();
            if (query.Length == 0) return Bad("query is required.");
            if (query.Length > MaxQueryLength) return Bad("query is longer than " + MaxQueryLength + " characters.");

            var found = facts.Search(query, new FactSearchOptions
            {
                Limit = Math.Clamp(request.Limit ?? 5, 1, FactService.MaxSearchLimit),
                IncludeSpoilers = request.IncludeSpoilers ?? false,
                Origin = DefaultOrigin
            });

            var now = DateTime.UtcNow;

            return Json(new SearchResponse
            {
                Results = found.Hits.Select(x => new SearchResultItem
                {
                    Id = x.Fact.Id,
                    Title = x.Fact.Title,
                    Body = x.Fact.Body,
                    Tags = x.Fact.Tags ?? new List<string>(),
                    Source = x.Fact.Source.ToString(),
                    Version = string.IsNullOrWhiteSpace(x.Fact.Version) ? null : x.Fact.Version,
                    Link = string.IsNullOrWhiteSpace(x.Fact.SourceUrl) ? null : x.Fact.SourceUrl,
                    PossiblyOutdated = x.Fact.IsPossiblyOutdated,
                    KnownIssue = x.Fact.IsKnownIssueAt(now),
                    Score = x.Score
                }).ToList(),
                GapRecorded = found.GapRecorded
            });
        }

        [HttpPost("gap")]
        public async Task<IActionResult> Gap()
        {
            var refused = Refuse();
            if (refused != null) return refused;

            var request = await ReadAsync<GapRequest>();
            if (request == null) return Bad("The body must be a JSON object.");

            var question = (request.Question ?? "").Trim();
            if (question.Length == 0) return Bad("question is required.");
            if (question.Length > MaxQueryLength) return Bad("question is longer than " + MaxQueryLength + " characters.");

            if (!Optional(request.Origin, MaxOriginLength, "origin", out var origin, out var error)) return Bad(error);
            if (!Optional(request.Note, MaxNoteLength, "note", out var note, out error)) return Bad(error);

            facts.RecordGap(question, origin ?? DefaultOrigin, note);

            return Json(new GapResponse { Recorded = true });
        }

        [HttpPost("propose")]
        public async Task<IActionResult> Propose()
        {
            var refused = Refuse();
            if (refused != null) return refused;

            var request = await ReadAsync<ProposeRequest>();
            if (request == null) return Bad("The body must be a JSON object.");

            var title = (request.Title ?? "").Trim();
            var body = (request.Body ?? "").Trim();

            if (title.Length == 0) return Bad("title is required.");
            if (title.Length > MaxTitleLength) return Bad("title is longer than " + MaxTitleLength + " characters.");
            if (body.Length == 0) return Bad("body is required.");
            if (body.Length > MaxBodyLength) return Bad("body is longer than " + MaxBodyLength + " characters.");

            var tags = (request.Tags ?? new List<string>())
                .Select(x => (x ?? "").Trim())
                .Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (tags.Count > MaxTags) return Bad("More than " + MaxTags + " tags.");
            if (tags.Any(x => x.Length > MaxTagLength)) return Bad("A tag is longer than " + MaxTagLength + " characters.");

            if (!Optional(request.Origin, MaxOriginLength, "origin", out var origin, out var error)) return Bad(error);
            if (!Optional(request.SourceNote, MaxNoteLength, "sourceNote", out var sourceNote, out error)) return Bad(error);
            if (!Optional(request.Link, MaxLinkLength, "link", out var link, out error)) return Bad(error);

            if (link != null &&
                !(Uri.TryCreate(link, UriKind.Absolute, out var uri) &&
                  (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            {
                return Bad("link must be an absolute http or https address.");
            }

            if (facts.CountProposed(FactOrigin.Discord) >= MaxWaitingProposals)
            {
                return StatusCode(429, Error("Too many proposals are waiting for review. Try again once some have been handled."));
            }

            // Proposed, whatever was sent: the request has no field that could say otherwise, and
            // FactService.Propose has no parameter for it.
            var fact = facts.Propose(
                title, body, tags,
                FactOrigin.Discord, origin ?? DefaultOrigin, sourceNote, link,
                createdBy: "the community bot");

            return Json(new ProposeResponse { Id = fact.Id, Status = fact.Status.ToString() });
        }

        /// <summary>
        ///     An answer the owner read and posted to a member on Discord, checked against the code
        ///     first: published at once, since the owner's Post was the review (the owner, 2026-12-04).
        ///     Everything else the bot sends is a proposal.
        /// </summary>
        [HttpPost("posted")]
        public async Task<IActionResult> Posted()
        {
            var refused = Refuse();
            if (refused != null) return refused;

            var request = await ReadAsync<ProposeRequest>();
            if (request == null) return Bad("The body must be a JSON object.");

            var title = (request.Title ?? "").Trim();
            var body = (request.Body ?? "").Trim();

            if (title.Length == 0) return Bad("title is required.");
            if (title.Length > MaxTitleLength) return Bad("title is longer than " + MaxTitleLength + " characters.");
            if (body.Length == 0) return Bad("body is required.");
            if (body.Length > MaxBodyLength) return Bad("body is longer than " + MaxBodyLength + " characters.");

            if (!Optional(request.Origin, MaxOriginLength, "origin", out var origin, out var error)) return Bad(error);
            if (!Optional(request.SourceNote, MaxNoteLength, "sourceNote", out var sourceNote, out error)) return Bad(error);

            if (facts.CountPostedSince(DateTime.UtcNow.AddDays(-1), PostedBy) >= MaxPostedPerDay)
            {
                return StatusCode(429, Error("Too many posted answers were published today. Propose it instead; it waits for review."));
            }

            var fact = facts.AddPosted(title, body, null, origin ?? DefaultOrigin, sourceNote, null, PostedBy);

            return Json(new ProposeResponse { Id = fact.Id, Status = fact.Status.ToString() });
        }

        /// <summary>Who accepted a fact published from a post, as the admin panel shows it.</summary>
        private const string PostedBy = "the owner, by posting it on Discord";

        /// <summary>
        ///     How many posted answers may be published in a day. The owner clicks each one, so a
        ///     handful is a busy day; past this something is wrong, and the rest wait as proposals.
        /// </summary>
        private const int MaxPostedPerDay = 30;

        /// <summary>
        ///     Starts a refresh of the generated facts and answers at once: 202 when it was
        ///     started, 429 when one was asked for less than two minutes ago or is still running.
        ///     The health endpoint's lastRefreshUtc says when it has finished.
        /// </summary>
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refused = Refuse();
            if (refused != null) return refused;

            var request = await ReadAsync<RefreshRequest>();
            if (request == null) return Bad("The body must be a JSON object.");

            if (!Optional(request.Reason, MaxReasonLength, "reason", out var reason, out var error)) return Bad(error);

            if (!refreshGate.TryStart(reason, out var wait))
            {
                var seconds = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds));
                Response.Headers["Retry-After"] = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);

                var busy = Json(Error("A refresh was asked for a moment ago. Try again in " + seconds + " seconds."));
                busy.StatusCode = 429;
                return busy;
            }

            var queued = Json(new RefreshResponse { Queued = true });
            queued.StatusCode = 202;
            return queued;
        }

        [HttpGet("health")]
        public IActionResult Health()
        {
            var refused = Refuse();
            if (refused != null) return refused;

            var counts = facts.GetCounts();

            return Json(new HealthResponse
            {
                Status = "ok",
                Facts = new HealthFacts
                {
                    Total = counts.Total,
                    Published = counts.Published,
                    Proposed = counts.Proposed,
                    Stale = counts.Stale,
                    Retired = counts.Retired
                },
                BySource = counts.PublishedBySource,
                Gaps = counts.Gaps,
                LastRefreshUtc = counts.LastRefreshUtc
            });
        }

        // ---- the guard -------------------------------------------------------------------------

        /// <summary>The answer to give instead of handling the request, or null when it is let in.</summary>
        private IActionResult Refuse()
        {
            var headers = HttpContext.Request.Headers;
            var presented = headers.TryGetValue(CommunityGuard.HeaderName, out var values) ? values.ToString() : null;
            var forwarded = headers.ContainsKey("X-Forwarded-For") || headers.ContainsKey("Forwarded");
            var remote = HttpContext.Connection.RemoteIpAddress;

            var result = CommunityGuard.Check(settings, remote, presented, forwarded);

            switch (result)
            {
                case CommunityGuardResult.Allowed:
                    return null;

                case CommunityGuardResult.NotConfigured:
                    return NotFound();

                case CommunityGuardResult.AddressRefused:
                    LogRefusal("from an address that is not allowed (" + remote + (forwarded ? ", forwarded" : "") + ")");
                    return StatusCode(403);

                default:
                    LogRefusal("with a missing or wrong key, from " + remote);
                    return StatusCode(401);
            }
        }

        /// <summary>
        ///     Says a request was refused, at most once a minute, and never with the key.
        /// </summary>
        /// <remarks>
        ///     Once a minute because the log goes to the database and this path is reachable by
        ///     anybody who guesses it: a scanner must not be able to write a row per request.
        /// </remarks>
        private void LogRefusal(string what)
        {
            var now = DateTime.UtcNow;
            if (now - lastRefusalLogged < TimeSpan.FromMinutes(1)) return;
            lastRefusalLogged = now;

            logger.LogWarning("The community fact API refused a request " + what + ".");
        }

        // ---- bodies ----------------------------------------------------------------------------

        /// <summary>The request body as <typeparamref name="T"/>, or null when it is missing, too long or not JSON.</summary>
        private async Task<T> ReadAsync<T>() where T : class
        {
            try
            {
                if (HttpContext.Request.ContentLength > MaxBodyBytes) return null;

                var buffer = new byte[MaxBodyBytes + 1];
                var read = 0;

                while (read < buffer.Length)
                {
                    var count = await HttpContext.Request.Body.ReadAsync(buffer, read, buffer.Length - read);
                    if (count == 0) break;
                    read += count;
                }

                if (read == 0 || read > MaxBodyBytes) return null;

                return JsonSerializer.Deserialize<T>(Encoding.UTF8.GetString(buffer, 0, read), JsonIn);
            }
            catch (JsonException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        /// <summary>Trims an optional text and checks its length. Empty becomes null.</summary>
        private static bool Optional(string value, int max, string name, out string result, out string error)
        {
            result = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            error = null;

            if (result != null && result.Length > max)
            {
                error = name + " is longer than " + max + " characters.";
                return false;
            }

            return true;
        }

        private ContentResult Json(object value)
        {
            return Content(JsonSerializer.Serialize(value, value.GetType(), JsonOut), "application/json", Encoding.UTF8);
        }

        private static ErrorResponse Error(string message) => new ErrorResponse { Error = message };

        private IActionResult Bad(string message)
        {
            var result = Json(Error(message));
            result.StatusCode = 400;
            return result;
        }

        // ---- shapes ----------------------------------------------------------------------------
        // The contract the bot is written against. Changing a name here changes it for the bot.

        public class SearchRequest
        {
            public string Query { get; set; }
            public int? Limit { get; set; }
            public bool? IncludeSpoilers { get; set; }
        }

        public class SearchResponse
        {
            public List<SearchResultItem> Results { get; set; }
            public bool GapRecorded { get; set; }
        }

        public class SearchResultItem
        {
            public Guid Id { get; set; }
            public string Title { get; set; }
            public string Body { get; set; }
            public List<string> Tags { get; set; }
            public string Source { get; set; }
            public string Version { get; set; }
            public string Link { get; set; }
            public bool PossiblyOutdated { get; set; }
            public bool KnownIssue { get; set; }
            public double Score { get; set; }
        }

        public class GapRequest
        {
            public string Question { get; set; }
            public string Origin { get; set; }
            public string Note { get; set; }
        }

        public class GapResponse
        {
            public bool Recorded { get; set; }
        }

        public class ProposeRequest
        {
            public string Title { get; set; }
            public string Body { get; set; }
            public List<string> Tags { get; set; }
            public string Origin { get; set; }
            public string SourceNote { get; set; }
            public string Link { get; set; }
        }

        public class ProposeResponse
        {
            public Guid Id { get; set; }
            public string Status { get; set; }
        }

        public class RefreshRequest
        {
            public string Reason { get; set; }
        }

        public class RefreshResponse
        {
            public bool Queued { get; set; }
        }

        public class HealthResponse
        {
            public string Status { get; set; }
            public HealthFacts Facts { get; set; }
            public Dictionary<string, int> BySource { get; set; }
            public int Gaps { get; set; }
            public DateTime? LastRefreshUtc { get; set; }
        }

        public class HealthFacts
        {
            public int Total { get; set; }
            public int Published { get; set; }
            public int Proposed { get; set; }
            public int Stale { get; set; }
            public int Retired { get; set; }
        }

        public class ErrorResponse
        {
            public string Error { get; set; }
        }
    }
}
