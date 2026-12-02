using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using RavenNest.BusinessLogic.Data;
using RavenNest.DataModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RavenNest.Blazor.Services
{
    /// <summary>
    ///     The website's wiki (/wiki, the game's docs/wiki-design.md): finding a page by its address, title or an
    ///     old Fandom redirect, its history, the categories, search, and turning a revision's Markdown into HTML.
    ///     Step 1 is reading only; the pages and their history came from the Fandom wiki (WikiImport).
    /// </summary>
    public class WikiService
    {
        /// <summary>Fandom's own maintenance accounts: in the history, not among a page's writers.</summary>
        private static readonly HashSet<string> SystemAuthors = new(StringComparer.OrdinalIgnoreCase) { "FANDOM", "FANDOMbot", "An anonymous editor" };

        // One pipeline for every page. Raw HTML is dropped: anyone who may edit writes these pages.
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
            .DisableHtml()
            .UsePipeTables()
            .UseDefinitionLists()
            .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
            .UseAutoLinks()
            .Build();

        private static readonly Regex Image = new(@"<img src=""/wiki/files/([^""]+)"" alt=""([^""]*)"" />", RegexOptions.Compiled);

        private readonly GameData gameData;

        public WikiService(GameData gameData)
        {
            this.gameData = gameData;
        }

        public static string SlugOf(string title) => Normalize(title).Replace(' ', '_');

        private static string Normalize(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return "";
            var t = Regex.Replace(Uri.UnescapeDataString(title).Replace('_', ' ').Trim(), @"\s+", " ");
            return char.ToUpperInvariant(t[0]) + t.Substring(1);
        }

        private IEnumerable<WikiPage> Pages => gameData.GetWikiPages().Where(x => !x.Deleted);

        /// <summary>The page an address leads to: its own address, its title (any case) or one of its old names.</summary>
        public WikiPage Find(string address, out string redirectedFrom, out string section)
        {
            redirectedFrom = null;
            section = null;
            var title = Normalize(address);
            if (title.Length == 0) return null;
            var pages = Pages.ToList();
            var page = pages.FirstOrDefault(x => string.Equals(Normalize(x.Title), title, StringComparison.Ordinal))
                ?? pages.FirstOrDefault(x => string.Equals(Normalize(x.Title), title, StringComparison.OrdinalIgnoreCase));
            if (page != null) return page;
            // an old name ("Healing#healing": the old name and the section it leads to)
            foreach (var p in pages)
            {
                foreach (var alias in Split(p.Aliases))
                {
                    var hash = alias.IndexOf('#');
                    var name = hash < 0 ? alias : alias.Substring(0, hash);
                    if (!string.Equals(Normalize(name), title, StringComparison.OrdinalIgnoreCase)) continue;
                    redirectedFrom = title;
                    section = hash < 0 ? null : alias.Substring(hash + 1);
                    return p;
                }
            }
            return null;
        }

        public WikiRevision Current(WikiPage page) => page == null ? null : gameData.GetWikiRevision(page.CurrentRevisionId);

        public WikiRevision Revision(WikiPage page, Guid id)
        {
            var r = gameData.GetWikiRevision(id);
            return r != null && page != null && r.PageId == page.Id ? r : null;
        }

        /// <summary>Every revision of the page, newest first.</summary>
        public IReadOnlyList<WikiRevision> History(WikiPage page) =>
            page == null ? Array.Empty<WikiRevision>() : gameData.GetWikiRevisions(page.Id).OrderByDescending(x => x.Created).ToList();

        /// <summary>The people who wrote the page, most revisions first (Fandom's maintenance accounts left out).</summary>
        public IReadOnlyList<string> Writers(WikiPage page) =>
            History(page).Where(x => x.Status == 0 && !SystemAuthors.Contains(x.AuthorName ?? ""))
                .GroupBy(x => x.AuthorName).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();

        public bool Imported(WikiPage page) => History(page).Any(x => x.SourceId != 0);

        public static IReadOnlyList<string> Split(string list) =>
            string.IsNullOrEmpty(list) ? Array.Empty<string>() : list.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        public static bool IsCategory(WikiPage page) => page.Title.StartsWith("Category:", StringComparison.OrdinalIgnoreCase);

        public static string CategoryName(WikiPage page) => page.Title.Substring("Category:".Length);

        /// <summary>The articles in a category, by title.</summary>
        public IReadOnlyList<WikiPage> InCategory(string category) =>
            Pages.Where(x => !IsCategory(x) && Split(x.Categories).Any(c => string.Equals(c, category, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(x => x.Title).ToList();

        /// <summary>The categories under another (Items has Equipment and Resources).</summary>
        public IReadOnlyList<string> SubCategories(string category) =>
            Pages.Where(x => IsCategory(x) && Split(x.Categories).Any(c => string.Equals(c, category, StringComparison.OrdinalIgnoreCase)))
                .Select(CategoryName).OrderBy(x => x).ToList();

        /// <summary>Every category an article is in, with its articles, largest first.</summary>
        public IReadOnlyList<(string Name, IReadOnlyList<WikiPage> Pages)> Categories()
        {
            return Pages.Where(x => !IsCategory(x))
                .SelectMany(x => Split(x.Categories).Select(c => (c, x)))
                .GroupBy(x => x.c, StringComparer.OrdinalIgnoreCase)
                .Select(g => (g.Key, (IReadOnlyList<WikiPage>)g.Select(x => x.x).OrderBy(x => x.Title).ToList()))
                .OrderByDescending(x => x.Item2.Count).ThenBy(x => x.Key).ToList();
        }

        public IReadOnlyList<WikiPage> Articles() => Pages.Where(x => !IsCategory(x)).OrderBy(x => x.Title).ToList();

        public IReadOnlyList<WikiPage> RecentlyChanged(int count) => Pages.OrderByDescending(x => x.Updated).Take(count).ToList();

        public sealed class SearchHit
        {
            public WikiPage Page;
            public string Snippet;
            public int Score;
        }

        /// <summary>Pages whose title, old names or text have every word of the query; title matches first.</summary>
        public IReadOnlyList<SearchHit> Search(string query)
        {
            var words = (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(w => w.Length > 0).Select(w => w.ToLowerInvariant()).ToArray();
            if (words.Length == 0) return Array.Empty<SearchHit>();
            var hits = new List<SearchHit>();
            foreach (var page in Pages)
            {
                var text = Plain(Current(page)?.Markdown ?? "");
                var names = (page.Title + " " + (page.Aliases ?? "").Replace(';', ' ')).ToLowerInvariant();
                var lower = text.ToLowerInvariant();
                if (!words.All(w => names.Contains(w) || lower.Contains(w))) continue;
                var score = words.Sum(w => (names.Contains(w) ? 100 : 0) + Count(lower, w));
                if (string.Equals(Normalize(query), page.Title, StringComparison.OrdinalIgnoreCase)) score += 1000;
                var at = words.Select(w => lower.IndexOf(w, StringComparison.Ordinal)).Where(i => i >= 0).DefaultIfEmpty(0).Min();
                var start = Math.Max(0, at - 80);
                var snippet = text.Substring(start, Math.Min(220, text.Length - start)).Trim();
                hits.Add(new SearchHit { Page = page, Score = score, Snippet = (start > 0 ? "..." : "") + snippet + (start + 220 < text.Length ? "..." : "") });
            }
            return hits.OrderByDescending(x => x.Score).ThenBy(x => x.Page.Title).ToList();
        }

        private static int Count(string text, string word)
        {
            var n = 0;
            for (var i = text.IndexOf(word, StringComparison.Ordinal); i >= 0 && n < 50; i = text.IndexOf(word, i + word.Length, StringComparison.Ordinal)) n++;
            return n;
        }

        /// <summary>The Markdown as plain text, for search and snippets.</summary>
        public static string Plain(string markdown)
        {
            var t = Regex.Replace(markdown, @"!\[[^\]]*\]\([^)]*\)", " ");
            t = Regex.Replace(t, @"\[([^\]]*)\]\([^)]*\)", "$1");
            t = Regex.Replace(t, @"[*_`#>|]+|^:\s+|^-{3,}$", " ", RegexOptions.Multiline);
            t = Regex.Replace(t, @"\|?-{3}\|", " ");
            return Regex.Replace(t, @"\s+", " ").Trim();
        }

        public sealed class Rendered
        {
            public string Html;
            /// <summary>The page's sections (level 2 and 3 headings) for its contents box.</summary>
            public List<(int Level, string Id, string Text)> Sections = new();
        }

        /// <summary>The revision's Markdown as HTML, with its sections. Pictures the website does not have yet show their name.</summary>
        public Rendered Render(string markdown, string pagePath = null)
        {
            var result = new Rendered();
            if (string.IsNullOrWhiteSpace(markdown)) { result.Html = ""; return result; }
            var doc = Markdown.Parse(markdown, Pipeline);
            foreach (var h in doc.Descendants<HeadingBlock>())
            {
                if (h.Level < 2 || h.Level > 3) continue;
                var id = h.GetAttributes().Id;
                var text = h.Inline == null ? "" : string.Concat(h.Inline.Descendants<Markdig.Syntax.Inlines.Inline>().Select(i =>
                    i is Markdig.Syntax.Inlines.LiteralInline l ? l.Content.ToString() : i is Markdig.Syntax.Inlines.CodeInline c ? c.Content : ""));
                if (!string.IsNullOrEmpty(id)) result.Sections.Add((h.Level, id, text));
            }
            var html = doc.ToHtml(Pipeline);
            html = Image.Replace(html, m => FileExists(m.Groups[1].Value)
                ? m.Value.Replace("<img ", "<img loading=\"lazy\" ")
                : "<span class=\"rf-wiki__nofile\" title=\"This picture has not been brought over from the old wiki yet\">" + m.Groups[2].Value + "</span>");
            // a link to a section of the same page: the page's own address with it (the site's base is "/")
            if (!string.IsNullOrEmpty(pagePath)) html = html.Replace("href=\"#", "href=\"" + pagePath + "#");
            // tables scroll sideways on a phone instead of widening the page
            html = html.Replace("<table>", "<div class=\"rf-wiki__table\"><table>").Replace("</table>", "</table></div>");
            result.Html = html;
            return result;
        }

        private static bool FileExists(string name)
        {
            name = Uri.UnescapeDataString(name);
            if (name.Contains("..") || name.Contains('/') || name.Contains('\\')) return false;
            foreach (var root in new[] { Path.Combine(AppContext.BaseDirectory, "wwwroot"), "wwwroot" })
            {
                if (File.Exists(Path.Combine(root, "wiki", "files", name))) return true;
            }
            return false;
        }
    }
}
