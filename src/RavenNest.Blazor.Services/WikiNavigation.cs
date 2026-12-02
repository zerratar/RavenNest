using RavenNest.DataModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RavenNest.Blazor.Services
{
    /// <summary>
    ///     The wiki's own navigation, the way readers and writers know it from Fandom: the menu written on the page
    ///     MediaWiki:Wiki-navigation (imported from Fandom, wiki moderators edit it), the special pages at Fandom's
    ///     addresses (Special:AllPages, Special:RecentChanges, Special:Random, Special:WhatLinksHere), the wiki's
    ///     numbers and the recent activity beside every page.
    /// </summary>
    public partial class WikiService
    {
        public const string NavigationTitle = "MediaWiki:Wiki-navigation";

        /// <summary>Pages that are not articles: categories, the wiki's own pages ("Ravenfall Wiki:Staff") and its settings ("MediaWiki:").</summary>
        public static bool IsArticle(WikiPage page) => !page.Title.Contains(':');

        public sealed class NavItem
        {
            public string Label;
            public string Url;
            public List<NavItem> Children = new();
        }

        /// <summary>
        ///     The menu: "*" a top menu, "**" an entry in it, "***" below that; "#|Label" an entry without a link,
        ///     "Page|Label" a link (Page#Section too, written Page%23Section on Fandom), the NUMBEROF words filled in.
        /// </summary>
        public IReadOnlyList<NavItem> Navigation()
        {
            var page = Pages.FirstOrDefault(x => x.Title == NavigationTitle);
            var text = Current(page)?.Markdown ?? "";
            var roots = new List<NavItem>();
            var stack = new List<NavItem>();
            var stats = Stats();
            foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                var m = Regex.Match(raw, @"^(\*+)\s*(.+?)\s*$");
                if (!m.Success) continue;
                var depth = m.Groups[1].Value.Length;
                var body = m.Groups[2].Value;
                var item = new NavItem();
                if (body.StartsWith("#|"))
                {
                    item.Label = body.Substring(2).Trim();
                }
                else
                {
                    var bar = body.IndexOf('|');
                    var target = (bar < 0 ? body : body.Substring(0, bar)).Replace("%23", "#").Trim();
                    item.Label = (bar < 0 ? target : body.Substring(bar + 1)).Trim();
                    item.Url = UrlOf(target);
                }
                item.Label = item.Label
                    .Replace("{{NUMBEROFARTICLES}}", stats.Articles.ToString("N0"))
                    .Replace("{{NUMBEROFPAGES}}", stats.Pages.ToString("N0"))
                    .Replace("{{NUMBEROFFILES}}", stats.Files.ToString("N0"))
                    .Replace("{{NUMBEROFEDITS}}", stats.Edits.ToString("N0"))
                    .Replace("{{NUMBEROFACTIVEUSERS}}", stats.ActiveWriters.ToString("N0"));
                while (stack.Count >= depth) stack.RemoveAt(stack.Count - 1);
                if (stack.Count == 0) roots.Add(item);
                else stack[^1].Children.Add(item);
                stack.Add(item);
            }
            return roots;
        }

        /// <summary>The address of a page (an old name leads to its page, and to the section it meant).</summary>
        public string UrlOf(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return null;
            target = target.Trim();
            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return target;
            var hash = target.IndexOf('#');
            var name = hash < 0 ? target : target.Substring(0, hash);
            var section = hash < 0 ? null : Anchor(target.Substring(hash + 1));
            var page = Find(name, out _, out var aliasSection);
            // a menu entry named after a category with no article of its own ("Items") opens the category
            if (page == null && !name.Contains(':')) page = Find("Category:" + name, out _, out _);
            var slug = page != null ? page.Slug : SlugOf(name);
            section ??= aliasSection;
            return "/wiki/" + slug + (string.IsNullOrEmpty(section) ? "" : "#" + section);
        }

        /// <summary>A heading's id as the pages make them (lower case, spaces to hyphens, punctuation out).</summary>
        public static string Anchor(string heading) =>
            Regex.Replace(Regex.Replace((heading ?? "").Trim().ToLowerInvariant(), @"[^\w\- ]", ""), " ", "-");

        public sealed class WikiStats
        {
            public int Articles;
            public int Pages;
            public int Files;
            public int Edits;
            public int ActiveWriters;
        }

        /// <summary>The numbers Fandom shows under Community, Wiki Stats.</summary>
        public WikiStats Stats()
        {
            var pages = Pages.ToList();
            var revisions = pages.SelectMany(p => gameData.GetWikiRevisions(p.Id)).Where(r => r.Status == (int)WikiRevisionStatus.Published).ToList();
            var monthAgo = DateTime.UtcNow.AddDays(-30);
            var pictures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in pages)
            {
                foreach (Match m in Regex.Matches(Current(p)?.Markdown ?? "", @"!\[[^\]]*\]\(([^)\s]+)"))
                    pictures.Add(m.Groups[1].Value);
            }
            return new WikiStats
            {
                Articles = pages.Count(IsArticle),
                Pages = pages.Count + pages.Sum(p => Split(p.Aliases).Count),
                Files = pictures.Count,
                Edits = revisions.Count,
                ActiveWriters = revisions.Where(r => r.Created >= monthAgo && !SystemAuthors.Contains(r.AuthorName ?? "")).Select(r => r.AuthorName).Distinct().Count(),
            };
        }

        /// <summary>Every article, category and old name (an old name leads to its page), by title: Special:AllPages.</summary>
        public IReadOnlyList<(string Title, string Url, bool OldName)> AllPages()
        {
            var list = new List<(string, string, bool)>();
            foreach (var p in Pages)
            {
                if (p.Title == NavigationTitle) continue;
                list.Add((p.Title, "/wiki/" + p.Slug, false));
                foreach (var alias in Split(p.Aliases))
                {
                    var hash = alias.IndexOf('#');
                    var name = hash < 0 ? alias : alias.Substring(0, hash);
                    list.Add((name, "/wiki/" + p.Slug + (hash < 0 ? "" : "#" + alias.Substring(hash + 1)), true));
                }
            }
            return list.OrderBy(x => x.Item1, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>The latest changes on the whole wiki, newest first: Special:RecentChanges and the activity beside a page.</summary>
        public IReadOnlyList<WikiRevision> RecentChanges(int count, bool withWaiting) =>
            gameData.GetWikiPages().Where(p => p.Title != NavigationTitle || withWaiting)
                .SelectMany(p => gameData.GetWikiRevisions(p.Id))
                .Where(r => r.Status == (int)WikiRevisionStatus.Published || (withWaiting && r.Status == (int)WikiRevisionStatus.Waiting))
                .OrderByDescending(r => r.Created).Take(count).ToList();

        /// <summary>The pages changed last, each once with its latest change: the activity beside every page.</summary>
        public IReadOnlyList<WikiRevision> RecentActivity(int count) =>
            RecentChanges(200, false).Where(r => PageOf(r) is WikiPage p && !p.Deleted && p.Title != NavigationTitle)
                .GroupBy(r => r.PageId).Select(g => g.First()).Take(count).ToList();

        /// <summary>The articles whose text links to this page (by its address, its title or one of its old names).</summary>
        public IReadOnlyList<WikiPage> LinksTo(WikiPage page)
        {
            if (page == null) return Array.Empty<WikiPage>();
            var names = new List<string> { page.Title };
            names.AddRange(Split(page.Aliases).Select(a => a.Split('#')[0]));
            var slugs = names.Select(n => "/wiki/" + SlugOf(n)).ToList();
            return Pages.Where(p => p.Id != page.Id && p.Title != NavigationTitle).Where(p =>
            {
                var text = Current(p)?.Markdown ?? "";
                foreach (var s in slugs)
                {
                    var i = text.IndexOf(s + ")", StringComparison.OrdinalIgnoreCase);
                    if (i >= 0 || text.IndexOf(s + "#", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
                foreach (var n in names)
                {
                    if (text.IndexOf("[[" + n + "]]", StringComparison.OrdinalIgnoreCase) >= 0
                        || text.IndexOf("[[" + n + "|", StringComparison.OrdinalIgnoreCase) >= 0
                        || text.IndexOf("[[" + n + "#", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
                return false;
            }).OrderBy(p => p.Title).ToList();
        }

        private static readonly Random random = new();

        public WikiPage RandomArticle()
        {
            var list = Pages.Where(IsArticle).Where(p => p.Title != "Ravenfall Wiki").ToList();
            return list.Count == 0 ? null : list[random.Next(list.Count)];
        }

        /// <summary>"3 minutes ago", "2 days ago", "on 2025-06-05".</summary>
        public static string Ago(DateTime utc)
        {
            var t = DateTime.UtcNow - utc;
            if (t.TotalMinutes < 1) return "just now";
            if (t.TotalHours < 1) return Plural((int)t.TotalMinutes, "minute") + " ago";
            if (t.TotalDays < 1) return Plural((int)t.TotalHours, "hour") + " ago";
            if (t.TotalDays < 31) return Plural((int)t.TotalDays, "day") + " ago";
            return "on " + utc.ToString("yyyy-MM-dd");
        }

        private static string Plural(int n, string word) => n + " " + word + (n == 1 ? "" : "s");
    }
}
