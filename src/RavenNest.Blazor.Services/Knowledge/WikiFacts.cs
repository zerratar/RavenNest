using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>A wiki page as the facts need it: what it is called, where it is, and its text.</summary>
    public sealed class WikiFactPage
    {
        public string Title { get; set; }

        /// <summary>The page's address under /wiki/ ("Streamer_Setup_Guide").</summary>
        public string Slug { get; set; }

        /// <summary>The Markdown of the page's current revision, the one the site shows.</summary>
        public string Markdown { get; set; }

        public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();

        /// <summary>Other names that lead to the page (old Fandom redirects).</summary>
        public IReadOnlyList<string> Aliases { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    ///     Facts from the website's own wiki (/wiki): what its pages say right now.
    /// </summary>
    /// <remarks>
    ///     The wiki used to be Fandom's: somebody else's server, one editor, a game as it was. Its
    ///     pages and their history now live on the site, the team keeps them at the released game,
    ///     and the numbers in them come from the game's data each time a page is shown (WikiBlocks).
    ///     So a wiki fact is as good as any other the server generates. It is read from the page's
    ///     current revision, the last approved one: an edit that waits for review, or was turned
    ///     down, is never a fact.
    ///
    ///     <para>
    ///     A short page is one fact. A long one is a fact per section, linked to the section, and a
    ///     section that is still too long (most often one with a table of items) continues in
    ///     parts, each with the table's heading row again so a part can be read by itself.
    ///     </para>
    ///
    ///     <para>
    ///     The live data blocks are filled in with their values, as text: a fact that said
    ///     "{{price:Rune Sword}}" would answer nobody. The highscore block is the one left out,
    ///     because it changes by the minute and names players.
    ///     </para>
    ///
    ///     <para>
    ///     A page about a game version that is not out yet stays out. The wiki has no field for
    ///     that, and nothing here guesses it from a page's wording: the writer says it, by putting
    ///     the page in a category named after the version ("Ravenfall 0.9.8"). Until the server
    ///     has seen that version released (the same check the release news uses) the page makes
    ///     no facts; after that it makes them by itself, stamped with the version.
    ///     </para>
    /// </remarks>
    public static class WikiFacts
    {
        /// <summary>The longest text one fact holds. More than this continues in the next part.</summary>
        public const int MaxBody = 2000;

        /// <summary>The most parts one section becomes. Past this the page itself is the place to look.</summary>
        public const int MaxParts = 12;

        /// <summary>A last part shorter than this joins the part before it, which may then run this much over.</summary>
        public const int ShortTail = 120;

        public const string CreatedBy = "the Ravenfall wiki";

        // The site's own pipeline (WikiService), so a heading gets the id it has on the page and
        // the link leads to the section.
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
            .DisableHtml()
            .UsePipeTables()
            .UseDefinitionLists()
            .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
            .UseAutoLinks()
            .Build();

        /// <summary>"Ravenfall 0.9.8": the page is about that version of the game.</summary>
        private static readonly Regex VersionCategory = new Regex(
            @"^Ravenfall\s+v?(\d+\.\d+(?:\.\d+){0,2})[a-z]?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // [[Page]], [[Page|text]] and [[Page#Section|text]], code left alone (as WikiService reads them).
        private static readonly Regex WikiLink = new Regex(
            @"(?<code>```[\s\S]*?```|`[^`\n]*`)|\[\[([^\[\]|]+?)(?:\|([^\[\]]+?))?\]\]", RegexOptions.Compiled);

        private static readonly Regex Picture = new Regex(@"!\[[^\]]*\]\([^)]*\)", RegexOptions.Compiled);
        private static readonly Regex SiteLink = new Regex(@"\]\((/[^)\s]*)\)", RegexOptions.Compiled);
        private static readonly Regex HasWords = new Regex(@"[\p{L}\p{N}]", RegexOptions.Compiled);

        /// <summary>The wiki's articles as they stand, for <see cref="Generate"/>.</summary>
        public static List<WikiFactPage> Pages(WikiService wiki)
        {
            var pages = new List<WikiFactPage>();
            if (wiki == null) return pages;

            // Articles only: not the categories' own pages, the menu or the pages about the wiki itself.
            foreach (var page in wiki.Articles())
            {
                var revision = wiki.Current(page);
                if (revision == null || string.IsNullOrWhiteSpace(revision.Markdown)) continue;

                pages.Add(new WikiFactPage
                {
                    Title = page.Title,
                    Slug = page.Slug,
                    Markdown = revision.Markdown,
                    Categories = WikiService.Split(page.Categories),
                    Aliases = WikiService.Split(page.Aliases)
                });
            }

            return pages;
        }

        /// <summary>
        ///     The facts of every page whose game version is out.
        /// </summary>
        /// <param name="blocksAsText">Fills a text's live data blocks in (<see cref="BlocksAsText"/>); null leaves them.</param>
        /// <param name="released">The newest game version the server has seen released.</param>
        /// <param name="problems">Gets a line for every page that could not be read. One bad page does not lose the others.</param>
        public static List<Fact> Generate(
            IEnumerable<WikiFactPage> pages,
            Func<string, string> blocksAsText,
            Version released,
            List<string> problems = null)
        {
            var facts = new List<Fact>();

            foreach (var page in pages ?? Enumerable.Empty<WikiFactPage>())
            {
                if (page == null || string.IsNullOrWhiteSpace(page.Title) || string.IsNullOrWhiteSpace(page.Markdown)) continue;
                if (IsHeldBack(page, released)) continue;

                try
                {
                    facts.AddRange(PageFacts(page, blocksAsText));
                }
                catch (Exception exc)
                {
                    problems?.Add("The wiki page '" + page.Title + "' could not be read: " + exc.Message);
                }
            }

            return facts;
        }

        /// <summary>The game version a page says it is about, or null: its newest "Ravenfall x.y.z" category.</summary>
        public static Version VersionOf(WikiFactPage page)
        {
            Version newest = null;

            foreach (var category in page?.Categories ?? Array.Empty<string>())
            {
                var match = VersionCategory.Match((category ?? "").Trim());
                if (!match.Success || !Version.TryParse(match.Groups[1].Value, out var version)) continue;
                if (newest == null || version > newest) newest = version;
            }

            return newest;
        }

        /// <summary>Whether the page is about a game version the server has not seen released.</summary>
        public static bool IsHeldBack(WikiFactPage page, Version released)
        {
            var version = VersionOf(page);
            return version != null && (released == null || version > released);
        }

        /// <summary>How many of the pages are waiting for their game version.</summary>
        public static int CountHeldBack(IEnumerable<WikiFactPage> pages, Version released) =>
            (pages ?? Enumerable.Empty<WikiFactPage>()).Count(x => x != null && IsHeldBack(x, released));

        // ---- a page -----------------------------------------------------------------------------

        private sealed class Piece
        {
            public int Level;
            public string Heading;
            public string Id;
            public string Raw;
        }

        private sealed class Section
        {
            public Piece Head;
            public readonly List<Piece> Subs = new List<Piece>();
        }

        private static IEnumerable<Fact> PageFacts(WikiFactPage page, Func<string, string> blocksAsText)
        {
            var title = page.Title.Trim();
            var url = FactLinks.Page("/wiki/" + Uri.EscapeDataString(page.Slug ?? WikiService.SlugOf(title)));
            var version = VersionOf(page)?.ToString();
            var markdown = page.Markdown.Replace("\r\n", "\n");

            string Text(string raw) => Clean(blocksAsText != null ? blocksAsText(raw) : raw);

            var pieces = Pieces(markdown);
            var lead = Text(pieces[0].Raw);

            // Second level headings open a section; third level ones belong to the section above.
            var sections = new List<Section>();
            foreach (var piece in pieces.Skip(1))
            {
                if (piece.Level <= 2 || sections.Count == 0) sections.Add(new Section { Head = piece });
                else sections[sections.Count - 1].Subs.Add(piece);
            }

            var texts = sections.Select(s => new
            {
                Section = s,
                Intro = Text(s.Head.Raw),
                Subs = s.Subs.Select(sub => (Piece: sub, Text: Text(sub.Raw))).Where(x => HasWords.IsMatch(x.Text)).ToList()
            }).ToList();

            string Whole(string intro, IEnumerable<(Piece Piece, string Text)> subs) =>
                string.Join("\n\n", new[] { intro }.Concat(subs.Select(x => "### " + x.Piece.Heading + "\n\n" + x.Text)).Where(x => x.Length > 0));

            var facts = new List<Fact>();

            void Add(string factTitle, string body, string link, params string[] headings)
            {
                var parts = Parts(body, MaxBody, MaxParts);
                for (var i = 0; i < parts.Count; i++)
                {
                    facts.Add(new Fact
                    {
                        Title = i == 0 ? factTitle : factTitle + " (part " + (i + 1) + ")",
                        Body = parts[i],
                        Tags = Tags(page, headings),
                        Source = FactSource.Wiki,
                        Status = FactStatus.Published,
                        CreatedBy = CreatedBy,
                        SourceUrl = link,
                        Version = version
                    });
                }
            }

            // A short page is one fact, headings and all.
            var all = string.Join("\n\n", new[] { lead }
                .Concat(texts.Select(x => "## " + x.Section.Head.Heading + "\n\n" + Whole(x.Intro, x.Subs)))
                .Where(x => x.Length > 0));

            if (all.Length <= MaxBody)
            {
                Add(title, all, url);
                return facts;
            }

            Add(title, lead, url);

            foreach (var x in texts)
            {
                var head = x.Section.Head;
                var sectionTitle = title + ": " + head.Heading;
                var sectionUrl = Anchor(url, head.Id);
                var whole = Whole(x.Intro, x.Subs);

                if (x.Subs.Count == 0 || whole.Length <= MaxBody)
                {
                    Add(sectionTitle, whole, sectionUrl, head.Heading);
                    continue;
                }

                Add(sectionTitle, x.Intro, sectionUrl, head.Heading);
                foreach (var sub in x.Subs)
                {
                    Add(sectionTitle + ": " + sub.Piece.Heading, sub.Text, Anchor(url, sub.Piece.Id), head.Heading, sub.Piece.Heading);
                }
            }

            return facts;
        }

        private static string Anchor(string url, string id) => string.IsNullOrEmpty(id) ? url : url + "#" + id;

        /// <summary>The text before the first heading, then one piece per heading down to the third level.</summary>
        private static List<Piece> Pieces(string markdown)
        {
            var document = Markdown.Parse(markdown, Pipeline);

            // The page's own headings only: one inside a list or a quote does not open a section.
            var headings = document.OfType<HeadingBlock>().Where(x => x.Level <= 3 && x.Span.Start >= 0 && x.Span.Start < markdown.Length).ToList();
            var pieces = new List<Piece>
            {
                new Piece { Raw = headings.Count > 0 ? markdown.Substring(0, headings[0].Span.Start) : markdown }
            };

            for (var i = 0; i < headings.Count; i++)
            {
                var start = Math.Min(markdown.Length, headings[i].Span.End + 1);
                var end = i + 1 < headings.Count ? headings[i + 1].Span.Start : markdown.Length;
                var heading = HeadingText(headings[i]);
                if (heading.Length == 0) heading = "More";

                pieces.Add(new Piece
                {
                    Level = headings[i].Level,
                    Heading = heading,
                    Id = headings[i].GetAttributes().Id,
                    Raw = end > start ? markdown.Substring(start, end - start) : ""
                });
            }

            return pieces;
        }

        private static string HeadingText(HeadingBlock heading)
        {
            if (heading.Inline == null) return "";

            var text = string.Concat(heading.Inline.Descendants<Inline>().Select(x =>
                x is LiteralInline literal ? literal.Content.ToString() : x is CodeInline code ? code.Content : ""));

            // A heading that is a wiki link keeps its words.
            return Regex.Replace(WikiLinks(text), @"\s+", " ").Trim().Trim('[', ']').Trim();
        }

        private static List<string> Tags(WikiFactPage page, string[] headings)
        {
            var tags = new List<string> { "wiki", page.Title.Trim().ToLowerInvariant() };

            foreach (var heading in headings) tags.Add(heading.ToLowerInvariant());

            // The page's old names are what people still call it ("Mossgate" for the tower's first town).
            foreach (var alias in page.Aliases ?? Array.Empty<string>())
            {
                var hash = alias.IndexOf('#');
                var name = (hash < 0 ? alias : alias.Substring(0, hash)).Replace('_', ' ').Trim().ToLowerInvariant();
                if (name.Length > 0) tags.Add(name);
            }

            return tags.Where(x => x.Length <= 60).Distinct().Take(10).ToList();
        }

        // ---- text -------------------------------------------------------------------------------

        private static string WikiLinks(string markdown) => WikiLink.Replace(markdown, m =>
        {
            if (m.Groups["code"].Success) return m.Value;
            return (m.Groups[2].Success ? m.Groups[2].Value : m.Groups[1].Value.TrimStart(':').Replace('#', ' ')).Trim();
        });

        /// <summary>A piece of a page as a fact says it: the wiki's links as their words, no pictures, links to the site whole.</summary>
        private static string Clean(string markdown)
        {
            var text = (markdown ?? "").Replace("\r\n", "\n");
            text = Picture.Replace(text, "");
            text = WikiLinks(text);
            text = SiteLink.Replace(text, m => "](" + FactLinks.Page(m.Groups[1].Value) + ")");
            text = Regex.Replace(text, @"[ \t]+\n", "\n");
            text = Regex.Replace(text, @"\n{3,}", "\n\n");
            text = text.Trim();
            return HasWords.IsMatch(text) ? text : "";
        }

        /// <summary>
        ///     A text in parts of at most <paramref name="max"/> characters, cut between lines. A part that starts inside a
        ///     table gets the table's heading row again, and a heading is never left as a part's last line.
        /// </summary>
        public static List<string> Parts(string text, int max = MaxBody, int most = MaxParts)
        {
            var parts = new List<string>();
            text = (text ?? "").Trim();
            if (!HasWords.IsMatch(text)) return parts;
            if (text.Length <= max) { parts.Add(text); return parts; }

            var lines = text.Split('\n');
            var current = new List<string>();
            var length = 0;
            var tableStart = -1;
            string tableHead = null;

            // How much text is left from each line on: a line or two at the end stays with the last part.
            var left = new int[lines.Length + 1];
            for (var i = lines.Length - 1; i >= 0; i--) left[i] = left[i + 1] + lines[i].Length + 1;

            void Flush(bool insideTable)
            {
                // What only introduces what follows goes with it: blank lines and a heading.
                var carried = new List<string>();
                while (current.Count > 1 && (current[current.Count - 1].Trim().Length == 0 || current[current.Count - 1].StartsWith("#")))
                {
                    carried.Insert(0, current[current.Count - 1]);
                    current.RemoveAt(current.Count - 1);
                }

                var part = string.Join("\n", current).Trim();
                if (HasWords.IsMatch(part)) parts.Add(part);

                current = carried.SkipWhile(x => x.Trim().Length == 0).ToList();
                if (insideTable && tableHead != null) current.Add(tableHead);
                length = current.Sum(x => x.Length + 1);
            }

            for (var i = 0; i < lines.Length; i++)
            {
                var isRow = lines[i].TrimStart().StartsWith("|");
                if (isRow && tableStart < 0)
                {
                    tableStart = i;
                    tableHead = i + 1 < lines.Length && IsTableRule(lines[i + 1]) ? lines[i] + "\n" + lines[i + 1] : null;
                }
                else if (!isRow)
                {
                    tableStart = -1;
                    tableHead = null;
                }

                foreach (var piece in Shorter(lines[i], max))
                {
                    if (length > 0 && length + piece.Length > max && (isRow || left[i] >= ShortTail))
                    {
                        Flush(insideTable: tableStart >= 0 && i > tableStart + 1);
                    }

                    current.Add(piece);
                    length += piece.Length + 1;
                }
            }

            var last = string.Join("\n", current).Trim();
            if (HasWords.IsMatch(last))
            {
                // A line or two left over ("See also: ...") is no part of its own: it stays with what it ends.
                if (parts.Count > 0 && last.Length < ShortTail && !last.StartsWith("|")) parts[parts.Count - 1] += "\n\n" + last;
                else parts.Add(last);
            }

            if (parts.Count > most)
            {
                parts = parts.Take(most).ToList();
                parts[most - 1] += "\n\n(There is more. The full text is on the page.)";
            }

            return parts;
        }

        private static bool IsTableRule(string line) => Regex.IsMatch(line, @"^\s*\|?\s*:?-{3,}");

        /// <summary>A line as it is, or cut at the ends of sentences when it alone is longer than a part.</summary>
        private static IEnumerable<string> Shorter(string line, int max)
        {
            while (line.Length > max)
            {
                var cut = line.LastIndexOf(". ", max - 1, StringComparison.Ordinal);
                if (cut < max / 2) cut = line.LastIndexOf(' ', max - 1);
                if (cut < max / 2) cut = max - 1;

                yield return line.Substring(0, cut + 1).TrimEnd();
                line = line.Substring(cut + 1).TrimStart();
            }

            yield return line;
        }

        // ---- the live data blocks ---------------------------------------------------------------

        /// <summary>
        ///     A text with its live data blocks filled in as text: the values the page shows, without the page's markup.
        /// </summary>
        public static string BlocksAsText(WikiBlocks blocks, string markdown)
        {
            if (blocks == null || string.IsNullOrEmpty(markdown)) return markdown;

            var made = new List<string>();
            var expanded = blocks.Expand(markdown, made);
            if (made.Count == 0) return expanded;

            return WikiBlocks.Fill(expanded, made.Select(HtmlToText).ToList());
        }

        private static readonly Regex Table = new Regex(@"<table\b[^>]*>(.*?)</table>", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex Row = new Regex(@"<tr\b[^>]*>(.*?)</tr>", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex Cell = new Regex(@"<(t[hd])\b[^>]*>(.*?)</\1>", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex Tag = new Regex(@"<[^>]+>", RegexOptions.Compiled);

        /// <summary>
        ///     What a block shows, as text a fact can hold: a table as a Markdown table, a card as its name and a list of
        ///     what it says, a value as the value. Made for the HTML WikiBlocks writes, and safe on any other: what it
        ///     does not know becomes its plain words.
        /// </summary>
        public static string HtmlToText(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";

            // "No item is called X": the page shows its writers that; it is not something to tell a player.
            if (html.StartsWith("<span class=\"rf-wikiblock__problem\"", StringComparison.Ordinal)) return "";

            // The top players right now: changes by the minute and names people. The page has it.
            if (html.Contains("rf-wikiblock__highscore")) return "(the current highscore is on " + FactLinks.Page("/highscore") + ")";

            // An item, talent or pet named in a sentence, with a card that shows on hover: the name.
            if (html.StartsWith("<span class=\"rf-wikiitemlink\"", StringComparison.Ordinal))
            {
                var link = Regex.Match(html, @"<a\b[^>]*>(.*?)</a>", RegexOptions.Singleline);
                return link.Success ? Words(link.Groups[1].Value) : "";
            }

            // "More on the item list" and its like lead nowhere from a fact.
            html = Regex.Replace(html, @"<a class=""rf-wikiitem__more""[^>]*>.*?</a>", "", RegexOptions.Singleline);

            html = Table.Replace(html, m => "\n\n" + TableText(m.Groups[1].Value) + "\n\n");

            // a card: its name and kind, then what it says, one line each
            html = Regex.Replace(html, @"<a class=""rf-wikiitem__name""[^>]*>(.*?)</a>\s*<span class=""rf-wikiitem__kind"">(.*?)</span>",
                m => "**" + Words(m.Groups[1].Value) + "** (" + Words(m.Groups[2].Value) + ")\n", RegexOptions.Singleline);
            html = Regex.Replace(html, @"(?:<div>\s*)?<dt\b[^>]*>(.*?)</dt>\s*<dd\b[^>]*>(.*?)</dd>(?:\s*</div>)?",
                m => "- " + Words(m.Groups[1].Value) + ": " + Words(m.Groups[2].Value) + "\n", RegexOptions.Singleline);
            html = Regex.Replace(html, @"<li\b[^>]*>(.*?)</li>", m => "- " + Words(m.Groups[1].Value) + "\n", RegexOptions.Singleline);
            html = Regex.Replace(html, @"</(p|div|dl|ol|ul)>|<br\s*/?>", "\n");

            var lines = WebUtility.HtmlDecode(Tag.Replace(html, ""))
                .Split('\n').Select(x => x.Trim()).ToList();

            var text = Regex.Replace(string.Join("\n", lines), @"\n{3,}", "\n\n").Trim();

            // More than one line stands by itself in the text, as the block does on the page.
            return text.Contains('\n') ? "\n\n" + text + "\n\n" : text;
        }

        private static string TableText(string inner)
        {
            var rows = Row.Matches(inner)
                .Select(r => Cell.Matches(r.Groups[1].Value).Select(c => (Head: c.Groups[1].Value == "th", Text: Words(c.Groups[2].Value).Replace("|", "/"))).ToList())
                .Where(r => r.Count > 0)
                .ToList();

            if (rows.Count == 0) return "";

            // A column without a heading and without words is the pictures: gone.
            var width = rows[0].Count;
            if (rows.All(r => r.Count == width))
            {
                for (var column = width - 1; column >= 0; column--)
                {
                    if (rows.Any(r => r[column].Text.Length > 0)) continue;
                    foreach (var row in rows) row.RemoveAt(column);
                }
            }

            var text = new StringBuilder();
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].Count == 0) continue;
                text.Append("| ").Append(string.Join(" | ", rows[i].Select(c => c.Text.Length == 0 ? "-" : c.Text))).Append(" |\n");
                if (i == 0 && rows[i].All(c => c.Head)) text.Append('|').Append(string.Concat(rows[i].Select(c => "---|"))).Append('\n');
            }

            return text.ToString().TrimEnd();
        }

        /// <summary>The words of a piece of HTML on one line. A small label ("ending", "active") goes in brackets.</summary>
        private static string Words(string html)
        {
            html = Regex.Replace(html ?? "", @"<span class=""rf-wikiblock__tag"">(.*?)</span>", " ($1)", RegexOptions.Singleline);
            return Regex.Replace(WebUtility.HtmlDecode(Tag.Replace(html, " ")), @"\s+", " ").Trim()
                .Replace(" ,", ",").Replace("( ", "(").Replace(" )", ")");
        }
    }
}
