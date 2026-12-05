using Microsoft.Extensions.Logging;
using RavenNest.DataModels;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RavenNest.BusinessLogic.Data
{
    /// <summary>
    ///     Fills the website's wiki once, from the Fandom wiki: the pages and their whole history, converted to
    ///     Markdown by tools/wiki-import/convert.py (Wiki/fandom-import.json next to the server). Runs at startup; a
    ///     wiki that has pages already gets only the team's newer updates (ApplyUpdates), never over an edit made here.
    /// </summary>
    public static class WikiImport
    {
        public const string FileName = "Wiki/fandom-import.json";

        public static void EnsureImported(GameData gameData, ILogger logger)
        {
            try
            {
                var filled = gameData.GetWikiPages().Count > 0;
                var path = Path.Combine(AppContext.BaseDirectory, FileName);
                if (!File.Exists(path))
                {
                    if (!filled) logger.LogInformation("Wiki import: no {File}, the wiki starts empty", FileName);
                    return;
                }

                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (filled)
                {
                    ApplyUpdates(gameData, logger, doc);
                    return;
                }
                var pageCount = 0;
                var revisionCount = 0;
                foreach (var p in doc.RootElement.GetProperty("pages").EnumerateArray())
                {
                    var revisions = p.GetProperty("revisions").EnumerateArray().ToList();
                    if (revisions.Count == 0)
                        continue;

                    var page = new WikiPage
                    {
                        Id = Guid.NewGuid(),
                        Title = p.GetProperty("title").GetString(),
                        Slug = p.GetProperty("slug").GetString(),
                        Categories = string.Join(";", p.GetProperty("categories").EnumerateArray().Select(x => x.GetString())),
                        Aliases = string.Join(";", p.GetProperty("aliases").EnumerateArray().Select(x => x.GetString())),
                        // the menu (MediaWiki:Wiki-navigation) is for wiki moderators to change
                        Protection = p.TryGetProperty("protection", out var protection) ? protection.GetInt32() : 0,
                    };

                    WikiRevision last = null;
                    foreach (var r in revisions)
                    {
                        last = new WikiRevision
                        {
                            Id = Guid.NewGuid(),
                            PageId = page.Id,
                            AuthorName = r.GetProperty("author").GetString(),
                            Markdown = r.GetProperty("markdown").GetString(),
                            Summary = r.GetProperty("summary").GetString(),
                            Created = DateTime.Parse(r.GetProperty("timestamp").GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal),
                            Status = 0,
                            SourceId = r.GetProperty("fandomId").GetInt64(),
                        };
                        if (page.Created == default) page.Created = last.Created;
                        gameData.Add(last);
                        revisionCount++;
                    }

                    page.CurrentRevisionId = last.Id;
                    page.Updated = last.Created;
                    gameData.Add(page);
                    pageCount++;
                }

                logger.LogInformation("Wiki import: {Pages} pages with {Revisions} revisions from the Fandom wiki", pageCount, revisionCount);
            }
            catch (Exception exc)
            {
                logger.LogError(exc, "Wiki import failed");
            }
        }

        /// <summary>
        ///     The team's updates (tools/wiki-import/updates: revisions with fandomId 0) written after the wiki was filled:
        ///     the first import runs only on an empty wiki, so without this a page changed or added in the import file
        ///     never reached a wiki that had been filled (production from 2026-12-02 on). Each page whose newest
        ///     revision in the file is a team update gets it as a new revision when its current text differs, and a page
        ///     the wiki does not have yet comes whole. A page whose current revision was written on the site by
        ///     someone (it has an author account) is left alone and logged, so an edit here is never overwritten.
        ///     Runs at every start and changes nothing once everything is in.
        /// </summary>
        private static void ApplyUpdates(GameData gameData, ILogger logger, JsonDocument doc)
        {
            var bySlug = new System.Collections.Generic.Dictionary<string, WikiPage>(StringComparer.OrdinalIgnoreCase);
            foreach (var existing in gameData.GetWikiPages())
                if (!string.IsNullOrEmpty(existing.Slug) && !bySlug.ContainsKey(existing.Slug)) bySlug[existing.Slug] = existing;

            int added = 0, updated = 0, kept = 0;
            foreach (var p in doc.RootElement.GetProperty("pages").EnumerateArray())
            {
                var revisions = p.GetProperty("revisions").EnumerateArray().ToList();
                if (revisions.Count == 0) continue;
                var slug = p.GetProperty("slug").GetString();
                var categories = string.Join(";", p.GetProperty("categories").EnumerateArray().Select(x => x.GetString()));
                var aliases = string.Join(";", p.GetProperty("aliases").EnumerateArray().Select(x => x.GetString()));

                if (!bySlug.TryGetValue(slug, out var page))
                {
                    // a new page: whole, as the first import makes one
                    page = new WikiPage
                    {
                        Id = Guid.NewGuid(),
                        Title = p.GetProperty("title").GetString(),
                        Slug = slug,
                        Categories = categories,
                        Aliases = aliases,
                        Protection = p.TryGetProperty("protection", out var protection) ? protection.GetInt32() : 0,
                    };
                    WikiRevision last = null;
                    foreach (var r in revisions)
                    {
                        last = RevisionOf(r, page.Id);
                        if (page.Created == default) page.Created = last.Created;
                        gameData.Add(last);
                    }
                    page.CurrentRevisionId = last.Id;
                    page.Updated = last.Created;
                    gameData.Add(page);
                    bySlug[slug] = page;
                    added++;
                    continue;
                }

                if (page.Deleted) continue;
                var newest = revisions[revisions.Count - 1];
                if (newest.GetProperty("fandomId").GetInt64() != 0) continue; // no team update on this page
                var markdown = newest.GetProperty("markdown").GetString();
                var current = gameData.GetWikiRevision(page.CurrentRevisionId);
                if (current != null && current.Markdown == markdown) continue; // in already
                if (current != null && current.AuthorUserId != null)
                {
                    kept++;
                    logger.LogWarning("Wiki import: '{Title}' was edited on the site, so the team's update in {File} was not put on it", page.Title, FileName);
                    continue;
                }

                var revision = RevisionOf(newest, page.Id);
                if (current != null && revision.Created <= current.Created) revision.Created = DateTime.UtcNow;
                revision.BaseRevisionId = current?.Id;
                gameData.Add(revision);
                page.CurrentRevisionId = revision.Id;
                page.Updated = revision.Created;
                page.Categories = categories;
                page.Aliases = aliases;
                updated++;
            }

            if (added > 0 || updated > 0 || kept > 0)
                logger.LogInformation("Wiki import: the team's updates, {Added} new page(s), {Updated} page(s) updated, {Kept} left as edited on the site", added, updated, kept);
        }

        private static WikiRevision RevisionOf(JsonElement r, Guid pageId) => new WikiRevision
        {
            Id = Guid.NewGuid(),
            PageId = pageId,
            AuthorName = r.GetProperty("author").GetString(),
            Markdown = r.GetProperty("markdown").GetString(),
            Summary = r.GetProperty("summary").GetString(),
            Created = DateTime.Parse(r.GetProperty("timestamp").GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal),
            Status = 0,
            SourceId = r.GetProperty("fandomId").GetInt64(),
        };
    }
}
