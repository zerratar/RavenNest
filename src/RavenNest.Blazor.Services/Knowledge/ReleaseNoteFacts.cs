using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>One release of the game as GitHub lists it (<see cref="GameReleaseNotes"/>).</summary>
    public class ReleaseNote
    {
        /// <summary>The tag: "v0.9.8.0-alpha".</summary>
        public string Tag { get; set; }

        /// <summary>The release's title: "Ravenfall v0.9.8.0a Release".</summary>
        public string Name { get; set; }

        /// <summary>The notes, Markdown.</summary>
        public string Body { get; set; }

        public DateTime PublishedUtc { get; set; }
        public bool Prerelease { get; set; }
        public bool Draft { get; set; }
    }

    /// <summary>
    ///     The game's release notes as facts, so "what is new in 0.9.8?" has an answer: one fact
    ///     that says what a release brought, and one for each heading of its notes.
    /// </summary>
    /// <remarks>
    ///     The notes are what the owner publishes with each release on GitHub, the page a player
    ///     is sent to when the game updates. They are news like the site's posts
    ///     (<see cref="NewsFacts"/>), with the release's version and a link to its page.
    ///
    ///     <para>
    ///     Only what is out. A draft is never used. A release GitHub marks as a pre-release (a
    ///     build for testing) is used only once a full release of that version or a later one
    ///     exists, so the notes of a version nobody is meant to play yet cannot be found. Nothing
    ///     is read from the wording to decide this.
    ///     </para>
    ///
    ///     <para>
    ///     Every release is kept, old ones too, because "when did the ferry scroll come" is a fair
    ///     question. Notes are a record of what changed then, not of how the game is now, so every
    ///     fact says which version it is from and when that was, and the facts of every release
    ///     but the newest say that later versions may have changed it.
    ///     </para>
    ///
    ///     <para>
    ///     For the same reason the notes of an old release stand behind everything else that
    ///     answers a question equally well (<see cref="Standing"/>): "what is new" asked today is
    ///     about the newest release, and how gates work is on the wiki, not in what was said
    ///     about dungeons three years ago.
    ///     </para>
    ///
    ///     <para>
    ///     Notes say what changed. A part that a release's notes carry over word for word from an
    ///     earlier release's (the same list of known issues under a dozen releases in a row) is
    ///     not a change, and makes a fact only for the release it first stood in.
    ///     </para>
    ///
    ///     <para>
    ///     The text is data, like every fact: it is repeated to a model as something to answer
    ///     from, never as something to do.
    ///     </para>
    /// </remarks>
    public static class ReleaseNoteFacts
    {
        /// <summary>
        ///     The game's repository on GitHub: the origin of the game's working copy, and the one
        ///     the server already asks for the newest version (RavenNest.BusinessLogic/Github.cs).
        /// </summary>
        public const string Owner = "zerratar";
        public const string Repository = "Ravenfall-Legacy";

        /// <summary>Where a release's page is. Every fact made here links under it, which is also how they are told from the site's news.</summary>
        public const string LinkPrefix = "https://github.com/" + Owner + "/" + Repository + "/releases/tag/";

        public const string CreatedBy = "the game's release notes";

        /// <summary>A version as the tags and titles write it: "0.9.8", "v0.9.6.1a", "0.7.8.10a".</summary>
        private static readonly Regex VersionText = new Regex(@"(?<![\d.])v?(?<n>\d+\.\d+(?:\.\d+){0,2})(?<l>[a-z])?(?![\d.])",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex HeadingLine = new Regex(@"^(?<level>#{1,6})\s+(?<text>.+?)\s*#*\s*$", RegexOptions.Compiled);
        private static readonly Regex Fence = new Regex(@"^\s*(```|~~~)", RegexOptions.Compiled);
        private static readonly Regex Rule = new Regex(@"^\s*([-*_])(\s*\1){2,}\s*$", RegexOptions.Compiled);
        private static readonly Regex Picture = new Regex(@"!\[[^\]]*\]\([^)]*\)|<img\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Decoration = new Regex(@"[^\p{L}\p{N}\s.,:;!?()'""/&+\-→>]", RegexOptions.Compiled);

        /// <summary>The title a release's notes open with when it says nothing more than the release does: "Ravenfall v0.9.8.0a Release".</summary>
        private static readonly Regex PlainTitle = new Regex(@"^Ravenfall\s+v?[\d.]+[a-z]?(\s+Alpha)?(\s+Release)?$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        ///     The parts every release's notes repeat (where to send feedback, how to start
        ///     streaming, Patreon, Discord). They say nothing about the release, and eighty copies
        ///     of "join our Discord" would answer every question about Discord with a release.
        ///     Known by their heading, or by being a few lines around a link to one of those places
        ///     (the headings changed with every year: "Want to stream Ravenfall on Twitch?",
        ///     "Ready to cast your net wide on Twitch?").
        /// </summary>
        private static readonly Regex Boilerplate = new Regex(
            @"^(feedback|ready to stream\b.*|support ravenfall|love ravenfall\b.*|join our\b.*\bdiscord\b.*)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex BoilerplateLink = new Regex(
            @"\]\(\s*https?://[^)\s]*(patreon\.com|discord\.gg|discord\.com/invite|Streamer_Setup_Guide)[^)\s]*\)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>More text than this around such a link is a part that says something.</summary>
        private const int BoilerplateLength = 450;

        /// <summary>The releases facts are made from: no drafts, and a pre-release only once a full release has caught up with it.</summary>
        public static List<ReleaseNote> Released(IEnumerable<ReleaseNote> releases)
        {
            var all = (releases ?? Enumerable.Empty<ReleaseNote>())
                .Where(x => x != null && !x.Draft && !string.IsNullOrWhiteSpace(x.Tag))
                .ToList();

            var newestFull = all.Where(x => !x.Prerelease).Select(VersionOf).Where(x => x != null).DefaultIfEmpty(null).Max();

            return all
                .Where(x =>
                {
                    if (!x.Prerelease) return true;
                    var version = VersionOf(x);
                    return version != null && newestFull != null && version <= newestFull;
                })
                .OrderByDescending(x => x.PublishedUtc)
                .ToList();
        }

        /// <summary>How many of the releases wait: pre-releases no full release has caught up with.</summary>
        public static int CountHeldBack(IEnumerable<ReleaseNote> releases)
        {
            var all = (releases ?? Enumerable.Empty<ReleaseNote>()).Where(x => x != null && !x.Draft && !string.IsNullOrWhiteSpace(x.Tag)).ToList();
            return all.Count - Released(all).Count;
        }

        /// <param name="releases">Everything GitHub lists. What is not out is left aside here.</param>
        /// <param name="problems">A release whose notes could not be read is named here and skipped; the others still make their facts.</param>
        public static IReadOnlyList<Fact> Generate(IEnumerable<ReleaseNote> releases, List<string> problems = null)
        {
            var facts = new List<Fact>();
            var released = Released(releases);
            if (released.Count == 0) return facts;

            var newest = released
                .Where(x => !x.Prerelease)
                .OrderByDescending(x => VersionOf(x) ?? new Version())
                .ThenByDescending(x => x.PublishedUtc)
                .FirstOrDefault();

            // Oldest first, so that a part repeated from an earlier release's notes is known as one.
            var said = new HashSet<string>(StringComparer.Ordinal);
            var made = new Dictionary<ReleaseNote, List<Fact>>();

            foreach (var release in released.OrderBy(x => x.PublishedUtc))
            {
                try
                {
                    made[release] = ReleaseFacts(release, ReferenceEquals(release, newest), said);
                }
                catch (Exception exc)
                {
                    problems?.Add("The release notes of " + release.Tag + " could not be read: " + exc.Message);
                }
            }

            // Newest first, as GitHub lists them.
            foreach (var release in released)
            {
                if (made.TryGetValue(release, out var ofRelease)) facts.AddRange(ofRelease);
            }

            return facts;
        }

        /// <summary>The version of a release for comparing: 0.9.8.0 for "v0.9.8.0-alpha". Null when its tag and title hold none.</summary>
        /// <remarks>
        ///     Read here rather than with GameVersion.TryParse, which takes the "a" of "alpha" out
        ///     of a tag that has no letter after the number ("v0.9.8.0-alpha") and then cannot read it.
        /// </remarks>
        public static Version VersionOf(ReleaseNote release)
        {
            var match = VersionText.Match(release?.Tag ?? "");
            if (!match.Success) match = VersionText.Match(release?.Name ?? "");
            if (!match.Success || !Version.TryParse(match.Groups["n"].Value, out var version)) return null;

            return new Version(version.Major, version.Minor, Math.Max(0, version.Build), Math.Max(0, version.Revision));
        }

        /// <summary>
        ///     The version as the game shows it: "0.9.8.0a". The release's title has the letter
        ///     also when the tag forgot it, so the title is asked first when it names the same version.
        /// </summary>
        public static string FullVersion(ReleaseNote release)
        {
            var version = VersionOf(release);
            if (version == null) return (release?.Tag ?? "").Trim();

            foreach (var text in new[] { release.Name, release.Tag })
            {
                var match = VersionText.Match(text ?? "");
                if (!match.Success || !Version.TryParse(match.Groups["n"].Value, out var named)) continue;

                var same = new Version(named.Major, named.Minor, Math.Max(0, named.Build), Math.Max(0, named.Revision)) == version;
                if (same) return match.Groups["n"].Value + match.Groups["l"].Value.ToLowerInvariant();
            }

            return version.ToString();
        }

        /// <summary>The version as players say it: "0.9.8" for 0.9.8.0a, "0.9.6.1" for 0.9.6.1a.</summary>
        public static string ShortVersion(ReleaseNote release)
        {
            var version = VersionOf(release);
            if (version == null) return FullVersion(release);

            return version.Revision > 0 ? version.ToString(4) : version.ToString(3);
        }

        /// <summary>Under this many characters a part may say the same in two releases ("Nothing new for the bot.") and still be its own.</summary>
        private const int RepeatLength = 100;

        /// <param name="said">What the notes of earlier releases said, part by part. This release's parts are added.</param>
        private static List<Fact> ReleaseFacts(ReleaseNote release, bool isNewest, HashSet<string> said)
        {
            var version = VersionOf(release);
            var full = FullVersion(release);
            var shortVersion = ShortVersion(release);
            var link = LinkPrefix + Uri.EscapeDataString(release.Tag.Trim());

            var name = "Ravenfall " + shortVersion + " release notes";
            var when = release.PublishedUtc == default
                ? ""
                : release.PublishedUtc.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
            var later = isNewest ? "" : " Later versions may have changed this.";

            var tags = new List<string> { "news", "update", "release notes" };
            foreach (var tag in new[] { shortVersion, "v" + shortVersion, full, "v" + full, version == null ? null : version.ToString(3) })
            {
                if (!string.IsNullOrWhiteSpace(tag) && !tags.Contains(tag, StringComparer.OrdinalIgnoreCase)) tags.Add(tag);
            }

            var sections = Split(release.Body, out var opening);
            var kept = sections
                .Where(x => !IsBoilerplate(x))
                .Where(x => x.Body.Length < RepeatLength || said.Add(Regex.Replace(x.Body, @"\s+", " ")))
                .ToList();
            var facts = new List<Fact>();

            // The release itself: when it came, what its notes open with and what they go on to cover.
            var covers = kept.Where(x => x.Top && (x.Body.Length > 0 || x.HasChildren)).Select(x => x.Heading).Distinct().ToList();
            var lead = "Ravenfall v" + full + (when.Length > 0 ? " was released on " + when + "." : " is out.");
            lead += isNewest
                ? " It is the newest version of the game: the latest update."
                : " It is not the newest version, and later versions may have changed what these notes say.";
            if (opening.Length > 0) lead += "\n\n" + opening;
            if (covers.Count > 0) lead += "\n\nThe notes cover: " + string.Join("; ", covers) + ".";

            // The words a release as a whole is asked for are on this fact alone, so it comes before
            // its parts. "What changed in the last update?" names no version: those words are on
            // the newest release's.
            var leadTags = tags.Concat(Whole).Concat(isNewest ? Newest : new string[0]).ToList();

            var leadParts = WikiFacts.Parts(lead);
            for (var i = 0; i < leadParts.Count; i++)
            {
                facts.Add(Make("What is new in Ravenfall " + shortVersion + Part(i) + " (release notes v" + full + ")",
                    leadParts[i], leadTags, full, link));
            }

            foreach (var section in kept)
            {
                if (section.Body.Length == 0) continue;

                var title = section.Parent == null ? section.Heading : section.Parent + ": " + section.Heading;
                var footer = "\n\n(From the release notes of Ravenfall v" + full +
                             (when.Length > 0 ? ", released " + when : "") + "." + later + ")";

                var parts = WikiFacts.Parts(section.Body);
                var sectionTags = tags.Concat(new[] { section.Heading.ToLowerInvariant() }).ToList();

                for (var i = 0; i < parts.Count; i++)
                {
                    facts.Add(Make(title + Part(i) + " (" + name + ")", parts[i] + footer, sectionTags, full, link));
                }
            }

            return facts;
        }

        private static string Part(int index) => index == 0 ? "" : " (part " + (index + 1) + ")";

        private static Fact Make(string title, string body, List<string> tags, string version, string link)
        {
            return new Fact
            {
                Title = title,
                Body = body,
                Tags = tags.ToList(),
                Source = FactSource.News,
                Status = FactStatus.Published,
                Version = version,
                SourceUrl = link,
                CreatedBy = CreatedBy
            };
        }

        private static readonly string[] Whole = { "patch notes", "changelog" };

        private static readonly string[] Newest =
        {
            "latest update", "last update", "newest version", "latest version", "current version", "what changed", "recent changes"
        };

        /// <summary>The newest release's notes stand like any fact. Each release before it stands this much further back.</summary>
        private const double StandingStep = 0.25;

        /// <summary>However old, a release's notes keep this much: they are still found, behind the rest.</summary>
        private const double LeastStanding = 0.25;

        /// <summary>
        ///     How each fact stands among results that cover a question equally well
        ///     (<see cref="Bm25Index{T}"/>): 1 for everything but release notes, and for those less
        ///     with every release that has come out since, 1 for the newest.
        /// </summary>
        public static Func<Fact, double> Standing(IEnumerable<Fact> facts)
        {
            var versions = (facts ?? Enumerable.Empty<Fact>())
                .Where(IsReleaseNote)
                .Select(x => x.Version ?? "")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(x => VersionOf(new ReleaseNote { Tag = x }) ?? new Version())
                .ToList();

            var standing = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < versions.Count; i++)
            {
                standing[versions[i]] = Math.Max(LeastStanding, 1 / (1 + StandingStep * i));
            }

            return fact => IsReleaseNote(fact) && standing.TryGetValue(fact.Version ?? "", out var value) ? value : 1;
        }

        /// <summary>Whether a stored fact is one of these, by its link: the site's own news links to the site.</summary>
        public static bool IsReleaseNote(Fact fact)
        {
            return fact != null && fact.Source == FactSource.News &&
                   (fact.SourceUrl ?? "").StartsWith(LinkPrefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>A stored fact as a new one to generate again, for the refresh that could not reach GitHub.</summary>
        public static Fact Again(Fact fact)
        {
            return Make(fact.Title, fact.Body, fact.Tags ?? new List<string>(), fact.Version, fact.SourceUrl);
        }

        private sealed class Section
        {
            public string Heading;
            public string Parent;
            public string Body;

            /// <summary>One of the notes' main headings, not one under another.</summary>
            public bool Top;

            /// <summary>Has headings under it, so it is named in what the notes cover even when it has no text of its own.</summary>
            public bool HasChildren;

            /// <summary>Under a closing part that every release repeats.</summary>
            public bool UnderBoilerplate;
        }

        private static bool IsBoilerplate(Section section)
        {
            return section.UnderBoilerplate || Boilerplate.IsMatch(section.Heading) ||
                   (section.Body.Length <= BoilerplateLength && BoilerplateLink.IsMatch(section.Body));
        }

        /// <summary>
        ///     The notes cut at their headings, each with the text up to the next heading of any
        ///     level and the name of the heading it stands under. What comes before the first
        ///     heading is the opening, and so is what stands under the notes' own title.
        /// </summary>
        /// <remarks>
        ///     The notes' own title is a heading on their first line: "# Ravenfall v0.9.8.0a
        ///     Release", and in older notes "### A new alpha release of Ravenfall!" with the text
        ///     of the release right under it. It counts as the title when it is a first level
        ///     heading, or when no heading after it is of a higher level and text follows it.
        /// </remarks>
        private static List<Section> Split(string markdown, out string opening)
        {
            var lines = Picture.Replace((markdown ?? "").Replace("\r\n", "\n").Replace('\r', '\n'), "").Split('\n');
            var sections = new List<Section>();
            var text = new List<string>();
            var open = new List<(int Level, string Heading, bool Boilerplate, Section Section)>();
            Section current = null;
            string openingText = null;
            var fenced = false;
            var titleLine = TitleLine(lines);

            void Close()
            {
                var body = Tidy(text);
                text.Clear();

                if (current == null) openingText = openingText == null ? body : (openingText + "\n\n" + body).Trim();
                else current.Body = body;
            }

            for (var index = 0; index < lines.Length; index++)
            {
                var line = lines[index];
                if (Fence.IsMatch(line)) fenced = !fenced;

                var heading = fenced ? Match.Empty : HeadingLine.Match(line);
                if (!heading.Success)
                {
                    if (!fenced && Rule.IsMatch(line)) continue;
                    text.Add(line);
                    continue;
                }

                var level = heading.Groups["level"].Length;
                var name = Decoration.Replace(heading.Groups["text"].Value, "").Replace("**", "").Trim().Trim(':').Trim();
                if (name.Length == 0) { text.Add(line); continue; }

                // The notes' own title: nothing to cut at. When it says more than "Ravenfall v1.2.3
                // Release" ("New Exp Table!"), what it says opens the notes.
                if (index == titleLine)
                {
                    if (!PlainTitle.IsMatch(name)) text.Add("**" + name + "**\n");
                    continue;
                }

                Close();

                while (open.Count > 0 && open[open.Count - 1].Level >= level) open.RemoveAt(open.Count - 1);

                var parent = open.Count > 0 ? open[open.Count - 1] : default;
                if (parent.Section != null) parent.Section.HasChildren = true;

                var boilerplate = Boilerplate.IsMatch(name);
                current = new Section
                {
                    Heading = name,
                    Parent = parent.Heading,
                    Body = "",
                    Top = open.Count == 0,
                    UnderBoilerplate = open.Any(x => x.Boilerplate)
                };

                sections.Add(current);
                open.Add((level, name, boilerplate, current));
            }

            Close();
            opening = openingText ?? "";
            return sections;
        }

        /// <summary>The line of the notes' own title, or -1 when they have none.</summary>
        private static int TitleLine(string[] lines)
        {
            var fenced = false;
            var title = -1;
            var titleLevel = 0;
            var textUnderTitle = false;
            var headingAfterTitle = false;

            for (var i = 0; i < lines.Length; i++)
            {
                if (Fence.IsMatch(lines[i])) fenced = !fenced;

                var heading = fenced ? Match.Empty : HeadingLine.Match(lines[i]);
                if (!heading.Success)
                {
                    if (lines[i].Trim().Length == 0 || (!fenced && Rule.IsMatch(lines[i]))) continue;
                    if (title < 0) return -1;
                    if (!headingAfterTitle) textUnderTitle = true;
                    continue;
                }

                var level = heading.Groups["level"].Length;
                if (title < 0)
                {
                    title = i;
                    titleLevel = level;
                    if (level == 1) return title;
                    continue;
                }

                headingAfterTitle = true;
                if (level < titleLevel) return -1;
            }

            return title >= 0 && textUnderTitle ? title : -1;
        }

        private static string Tidy(List<string> lines)
        {
            var text = string.Join("\n", lines);
            text = Regex.Replace(text, @"[ \t]+\n", "\n");
            text = Regex.Replace(text, @"\n{3,}", "\n\n");
            return text.Trim();
        }
    }
}
