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
    ///     Markdown by tools/wiki-import/convert.py (Wiki/fandom-import.json next to the server). Runs at startup and
    ///     does nothing when the wiki has any page already, so it never runs twice and never touches edits made here.
    /// </summary>
    public static class WikiImport
    {
        public const string FileName = "Wiki/fandom-import.json";

        public static void EnsureImported(GameData gameData, ILogger logger)
        {
            try
            {
                if (gameData.GetWikiPages().Count > 0)
                    return;

                var path = Path.Combine(AppContext.BaseDirectory, FileName);
                if (!File.Exists(path))
                {
                    logger.LogInformation("Wiki import: no {File}, the wiki starts empty", FileName);
                    return;
                }

                using var doc = JsonDocument.Parse(File.ReadAllText(path));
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
    }
}
