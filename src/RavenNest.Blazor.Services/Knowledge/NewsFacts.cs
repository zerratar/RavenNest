using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RavenNest.Blazor.Services.Announcements;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     The news and release posts on the site, as facts: one per section of a post.
    /// </summary>
    /// <remarks>
    ///     Only posts the site is showing. That is the whole rule for what an assistant may say
    ///     about a release: a draft is not here, and a release post that ships with the server
    ///     (<see cref="ReleaseNews"/>) is not on the site until the game version it announces is
    ///     out, so notes for a version nobody can play yet cannot be found, by construction rather
    ///     than by a filter somebody has to remember.
    ///
    ///     <para>
    ///     A section rather than a post, because a release post covers a dozen things and a search
    ///     for one of them should bring back that one, with the version it came with and a link to
    ///     the post.
    ///     </para>
    /// </remarks>
    public static class NewsFacts
    {
        /// <summary>
        ///     Where a section starts: a markdown heading, or a paragraph that opens with a bold
        ///     lead-in ending in a period ("**Elements.** Many enemies now strike with..."), which
        ///     is how the release posts set out the things they explain before the first heading.
        ///     The lead-in stays in the section's text.
        /// </summary>
        private static readonly Regex Heading = new Regex(
            @"^#{1,4}\s+(?<h>.+?)\s*#*\s*$|^(?=\*\*(?<b>[^*\r\n]{2,40})\.\*\*\s+\S)",
            RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex VersionInText = new Regex(@"\b(\d+\.\d+\.\d+(?:\.\d+)?[a-z]?)\b", RegexOptions.Compiled);
        private static readonly Regex SiteLink = new Regex(@"\]\((/[^)\s]*)\)", RegexOptions.Compiled);

        /// <param name="published">What the site shows (AnnouncementService.GetPublished), nothing else.</param>
        public static IReadOnlyList<Fact> Generate(IEnumerable<Announcement> published)
        {
            var facts = new List<Fact>();
            if (published == null) return facts;

            foreach (var post in published)
            {
                if (post == null || !post.IsPublished) continue;
                if (string.IsNullOrWhiteSpace(post.Title)) continue;

                var version = VersionOf(post);
                var link = FactLinks.Page("/news/" + post.Slug);
                var name = ShortName(post, version);
                var body = AbsoluteLinks(post.Body ?? "");

                var tags = new List<string> { "news", post.Kind.ToString().ToLowerInvariant() };
                if (version != null)
                {
                    tags.Add(version);
                    tags.Add("release notes");
                }

                var when = post.PublishedUtc.Value.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
                var effect = post.EffectiveUtc == null
                    ? ""
                    : (post.IsUpcoming ? " Takes effect " : " Took effect ") +
                      post.EffectiveUtc.Value.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture) + ".";

                var sections = Split(body);
                var lead = sections.Count > 0 && sections[0].Heading == null ? sections[0].Body : "";

                // The post itself: its summary and whatever stands before the first heading.
                var summary = (post.Summary ?? "").Trim();
                var opening = (summary + (summary.Length > 0 && lead.Length > 0 ? "\n\n" : "") + lead).Trim();
                if (opening.Length > 0)
                {
                    facts.Add(Make(post.Title.Trim(),
                        opening + "\n\n(Posted " + when + "." + effect + ")", tags, version, link, post));
                }

                foreach (var section in sections.Where(x => x.Heading != null))
                {
                    if (section.Body.Length == 0) continue;

                    facts.Add(Make(section.Heading + " (" + name + ")",
                        section.Body + "\n\n(From \"" + post.Title.Trim() + "\", posted " + when + "." + effect + ")",
                        tags.Concat(new[] { section.Heading.ToLowerInvariant() }).ToList(), version, link, post));
                }
            }

            return facts;
        }

        private static Fact Make(string title, string body, List<string> tags, string version, string link, Announcement post)
        {
            return new Fact
            {
                Title = title,
                Body = FactLinks.Shorten(body),
                Tags = tags.ToList(),
                Source = FactSource.News,
                Status = FactStatus.Published,
                Version = version,
                SourceUrl = link,
                CreatedBy = string.IsNullOrWhiteSpace(post.Author) ? "the news" : post.Author
            };
        }

        /// <summary>
        ///     The game version a post is about: the one it shipped under when it is one of the
        ///     release posts, else the first version number in its title.
        /// </summary>
        private static string VersionOf(Announcement post)
        {
            var release = ReleaseNews.Posts.FirstOrDefault(x => x.Id == post.Id);
            if (release != null) return release.Version.ToString();

            var match = VersionInText.Match(post.Title ?? "");
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>What a section's title says it is from: "Ravenfall 0.9.7" for a release, else the post's title.</summary>
        private static string ShortName(Announcement post, string version)
        {
            if (version != null) return "Ravenfall " + version;

            var title = post.Title.Trim();
            return title.Length <= 60 ? title : title.Substring(0, 57).TrimEnd() + "...";
        }

        /// <summary>A post links to the site's own pages by path. Outside the site that is no link, so they get the site's address.</summary>
        private static string AbsoluteLinks(string markdown)
        {
            return SiteLink.Replace(markdown, m => "](" + FactLinks.Page(m.Groups[1].Value) + ")");
        }

        private sealed class Section
        {
            public string Heading;
            public string Body;
        }

        /// <summary>The post cut at its markdown headings. What stands before the first one has no heading.</summary>
        private static List<Section> Split(string markdown)
        {
            var sections = new List<Section>();

            // "$" in the pattern stops before a line feed only, so a post saved with Windows line
            // endings would keep a carriage return on every heading.
            markdown = (markdown ?? "").Replace("\r\n", "\n");
            var matches = Heading.Matches(markdown);

            if (matches.Count == 0)
            {
                sections.Add(new Section { Heading = null, Body = markdown.Trim() });
                return sections;
            }

            var lead = markdown.Substring(0, matches[0].Index).Trim();
            if (lead.Length > 0) sections.Add(new Section { Heading = null, Body = lead });

            for (var i = 0; i < matches.Count; i++)
            {
                var start = matches[i].Index + matches[i].Length;
                var end = i + 1 < matches.Count ? matches[i + 1].Index : markdown.Length;

                var bold = matches[i].Groups["b"].Success;

                sections.Add(new Section
                {
                    Heading = (bold ? matches[i].Groups["b"].Value : matches[i].Groups["h"].Value).Trim().Trim('*', '_').Trim(),
                    Body = markdown.Substring(start, end - start).Trim()
                });
            }

            return sections;
        }
    }
}
