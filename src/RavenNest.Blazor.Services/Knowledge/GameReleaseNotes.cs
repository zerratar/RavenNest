using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     The game's releases as GitHub lists them, for the facts made of their notes
    ///     (<see cref="ReleaseNoteFacts"/>).
    /// </summary>
    /// <remarks>
    ///     The list is public and asked for without a key, which GitHub allows 60 times an hour
    ///     for the server's address, shared with the check for a new version (Github.cs, every 5
    ///     minutes). So the list is asked for once an hour, and at once when the server has seen
    ///     the game's version change or an administrator pressed the button. A list that has not
    ///     changed comes back as "not modified" and is not sent again.
    ///
    ///     <para>
    ///     What was read last is kept for as long as the server runs. When GitHub cannot be
    ///     reached, or answers with anything but the list, that is what is returned, with
    ///     <see cref="LastProblem"/> saying what happened: release notes that are an hour old are
    ///     still the release notes.
    ///     </para>
    /// </remarks>
    public class GameReleaseNotes
    {
        /// <summary>How long a list is used before GitHub is asked again without a reason to.</summary>
        public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

        /// <summary>GitHub gives at most this many a page.</summary>
        private const int PageSize = 100;

        /// <summary>Five hundred releases. A list that claims more is not followed further.</summary>
        private const int MostPages = 5;

        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> send;
        private readonly SemaphoreSlim asking = new SemaphoreSlim(1, 1);

        private IReadOnlyList<ReleaseNote> releases;
        private string etag;
        private DateTime askedUtc = DateTime.MinValue;
        private string askedFor;

        public GameReleaseNotes() : this(null)
        {
        }

        /// <param name="send">How a request is sent. The tests answer instead of GitHub.</param>
        public GameReleaseNotes(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        {
            this.send = send ?? (request => Http.SendAsync(request));
        }

        /// <summary>Why the last question to GitHub brought no list, or null when it did.</summary>
        public string LastProblem { get; private set; }

        /// <summary>When GitHub last answered with the list (or that it had not changed).</summary>
        public DateTime? LastReadUtc { get; private set; }

        /// <summary>
        ///     The releases, newest first as GitHub lists them. Null when GitHub has never answered
        ///     since the server started.
        /// </summary>
        /// <param name="gameVersion">
        ///     The game version the server knows now. When it is not the one of the last question,
        ///     a release has just gone up and GitHub is asked at once.
        /// </param>
        /// <param name="now">Ask whatever the hour says: somebody pressed the button.</param>
        public async Task<IReadOnlyList<ReleaseNote>> GetAsync(string gameVersion = null, bool now = false)
        {
            await asking.WaitAsync();
            try
            {
                var due = releases == null || DateTime.UtcNow - askedUtc >= Interval;
                var changed = !string.Equals(gameVersion ?? "", askedFor ?? "", StringComparison.OrdinalIgnoreCase);
                if (!now && !due && !changed) return releases;

                askedUtc = DateTime.UtcNow;
                askedFor = gameVersion;

                try
                {
                    var read = await ReadAsync();
                    if (read != null) releases = read;

                    LastProblem = null;
                    LastReadUtc = DateTime.UtcNow;
                }
                catch (Exception exc)
                {
                    LastProblem = exc is ReleaseNotesException ? exc.Message : "GitHub could not be reached: " + exc.Message;
                }

                return releases;
            }
            finally
            {
                asking.Release();
            }
        }

        /// <summary>The whole list, or null when GitHub says it is as it was.</summary>
        private async Task<IReadOnlyList<ReleaseNote>> ReadAsync()
        {
            var all = new List<ReleaseNote>();
            string firstEtag = null;

            for (var page = 1; page <= MostPages; page++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get,
                    "https://api.github.com/repos/" + ReleaseNoteFacts.Owner + "/" + ReleaseNoteFacts.Repository +
                    "/releases?per_page=" + PageSize + "&page=" + page);

                request.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
                request.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
                request.Headers.TryAddWithoutValidation("User-Agent", "RavenNest");
                if (page == 1 && etag != null && releases != null) request.Headers.TryAddWithoutValidation("If-None-Match", etag);

                using var response = await send(request);

                if (page == 1 && response.StatusCode == HttpStatusCode.NotModified) return null;
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    throw new ReleaseNotesException("GitHub answered " + (int)response.StatusCode +
                                                    " when asked for the game's releases.");
                }

                if (page == 1 && response.Headers.TryGetValues("ETag", out var values)) firstEtag = values.FirstOrDefault();

                var read = Parse(await response.Content.ReadAsStringAsync());

                // The game has releases. A list without any is a wrong answer, not a reason to
                // take every release note out of the store.
                if (page == 1 && read.Count == 0) throw new ReleaseNotesException("GitHub listed no releases of the game.");

                all.AddRange(read);
                if (read.Count < PageSize) break;
            }

            etag = firstEtag;
            return all;
        }

        /// <summary>GitHub's list of releases (its JSON) as release notes. Throws when it is not that list.</summary>
        public static List<ReleaseNote> Parse(string json)
        {
            var list = new List<ReleaseNote>();

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json ?? "");
            }
            catch (JsonException)
            {
                throw new ReleaseNotesException("GitHub's answer was not a list of releases.");
            }

            using (document)
            {
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    throw new ReleaseNotesException("GitHub's answer was not a list of releases.");
                }

                foreach (var item in document.RootElement.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;

                    var tag = Text(item, "tag_name");
                    if (string.IsNullOrWhiteSpace(tag)) continue;

                    list.Add(new ReleaseNote
                    {
                        Tag = tag.Trim(),
                        Name = Text(item, "name"),
                        Body = Text(item, "body") ?? "",
                        PublishedUtc = Time(item, "published_at") ?? Time(item, "created_at") ?? default(DateTime),
                        Prerelease = Flag(item, "prerelease"),
                        Draft = Flag(item, "draft"),
                    });
                }
            }

            return list;
        }

        private static string Text(JsonElement item, string name)
        {
            return item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }

        private static bool Flag(JsonElement item, string name)
        {
            return item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
        }

        private static DateTime? Time(JsonElement item, string name)
        {
            var text = Text(item, name);
            if (text == null) return null;

            return DateTime.TryParse(text, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var time)
                ? time
                : null;
        }

        private sealed class ReleaseNotesException : Exception
        {
            public ReleaseNotesException(string message) : base(message)
            {
            }
        }
    }
}
