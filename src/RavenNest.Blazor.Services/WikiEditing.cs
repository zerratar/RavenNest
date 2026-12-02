using RavenNest.BusinessLogic.Settings;
using RavenNest.DataModels;
using RavenNest.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RavenNest.Blazor.Services
{
    /// <summary>
    ///     What a person may do on the wiki. Set per person on the admin panel's Wiki page (the user property
    ///     <see cref="WikiService.RoleProperty"/>); website administrators are always <see cref="Admin"/> and website
    ///     moderators are wiki moderators unless given something else. Everyone else reads, or, with the Wiki setting
    ///     "Anyone signed in may suggest edits" on, is a contributor once they have a character.
    /// </summary>
    public enum WikiRole
    {
        /// <summary>Kept from editing, whatever the settings say.</summary>
        Blocked = -1,
        Reader = 0,
        /// <summary>Edits wait for a wiki moderator.</summary>
        Contributor = 1,
        /// <summary>Edits are published at once; may edit pages protected for editors.</summary>
        Editor = 2,
        /// <summary>Also reviews waiting edits, restores old versions and protects pages.</summary>
        Moderator = 3,
        /// <summary>Also deletes pages and gives people access.</summary>
        Admin = 4,
    }

    public enum WikiRevisionStatus
    {
        Published = 0,
        Waiting = 1,
        Rejected = 2,
    }

    public partial class WikiService
    {
        public const string RoleProperty = "wiki.role";
        public const int MaxPageLength = 200_000;
        public const int MaxWaitingPerPerson = 10;

        private readonly ConcurrentDictionary<Guid, List<DateTime>> recentEdits = new();

        // an administrator seeing the wiki as someone with less access (the Wiki admin page), until they stop or
        // the server restarts
        private readonly ConcurrentDictionary<Guid, WikiRole> seeingAs = new();

        /// <summary>What an administrator sees the wiki as right now, or null when it is as themselves.</summary>
        public WikiRole? SeeingAs(SessionInfo session) =>
            session != null && session.Administrator && seeingAs.TryGetValue(session.UserId, out var r) ? r : null;

        /// <summary>Lets an administrator see (and use) the wiki as a reader, contributor, editor or moderator; null ends it.</summary>
        public void SeeAs(SessionInfo session, WikiRole? role)
        {
            if (session == null || !session.Administrator) return;
            if (role == null || role == WikiRole.Admin) seeingAs.TryRemove(session.UserId, out _);
            else seeingAs[session.UserId] = role.Value;
        }

        public bool OpenEditing => settings.GetToggle(ServerSettingsRegistry.WikiOpenEditing, false);

        public void SetOpenEditing(bool on, string changedBy) =>
            settings.Set(ServerSettingsRegistry.WikiOpenEditing, on ? "true" : "false", changedBy);

        // ---- access ----------------------------------------------------------------------------------------------

        public WikiRole RoleOf(SessionInfo session)
        {
            if (session == null || !session.Authenticated || session.UserId == Guid.Empty) return WikiRole.Reader;
            if (session.Administrator) return seeingAs.TryGetValue(session.UserId, out var seen) ? seen : WikiRole.Admin;
            var given = ParseRole(gameData.GetUserProperty(session.UserId, RoleProperty));
            if (given != null) return given.Value;
            if (session.Moderator) return WikiRole.Moderator;
            if (OpenEditing && gameData.GetCharactersByUserId(session.UserId).Count > 0) return WikiRole.Contributor;
            return WikiRole.Reader;
        }

        public static WikiRole? ParseRole(string value) => (value ?? "").Trim().ToLowerInvariant() switch
        {
            "blocked" => WikiRole.Blocked,
            "contributor" => WikiRole.Contributor,
            "editor" => WikiRole.Editor,
            "moderator" => WikiRole.Moderator,
            _ => null,
        };

        public static string Describe(WikiRole role) => role switch
        {
            WikiRole.Blocked => "Blocked",
            WikiRole.Contributor => "Contributor",
            WikiRole.Editor => "Editor",
            WikiRole.Moderator => "Wiki moderator",
            WikiRole.Admin => "Administrator",
            _ => "Reader",
        };

        public static string Explain(WikiRole role) => role switch
        {
            WikiRole.Blocked => "cannot edit, whatever the settings say",
            WikiRole.Contributor => "edits wait for a wiki moderator",
            WikiRole.Editor => "edits are published at once",
            WikiRole.Moderator => "also reviews edits, restores old versions and protects pages",
            WikiRole.Admin => "everything, and gives people access",
            _ => "reads",
        };

        public sealed class WikiPerson
        {
            public Guid UserId;
            public string UserName;
            public WikiRole Role;
            public DateTime Since;
            public int Edits;
        }

        /// <summary>Everyone given wiki access (or blocked) on the admin page, by name.</summary>
        public IReadOnlyList<WikiPerson> People()
        {
            var edits = gameData.GetWikiPages().SelectMany(p => gameData.GetWikiRevisions(p.Id))
                .Where(r => r.AuthorUserId != null).GroupBy(r => r.AuthorUserId.Value).ToDictionary(g => g.Key, g => g.Count());
            return gameData.GetUserPropertiesWithKey(RoleProperty)
                .Select(p => (p, role: ParseRole(p.Value), user: gameData.GetUser(p.UserId)))
                .Where(x => x.role != null && x.user != null)
                .Select(x => new WikiPerson
                {
                    UserId = x.user.Id,
                    UserName = x.user.UserName,
                    Role = x.role.Value,
                    Since = x.p.Updated ?? x.p.Created,
                    Edits = edits.TryGetValue(x.user.Id, out var n) ? n : 0,
                })
                .OrderByDescending(x => x.Role).ThenBy(x => x.UserName, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Gives a person a role, by their user name; null takes it away (they are back to the defaults).</summary>
        public string SetRole(SessionInfo by, string userName, WikiRole? role)
        {
            if (by == null || !by.Administrator) return "Only administrators give wiki access.";
            var user = gameData.GetUserByUsername((userName ?? "").Trim());
            if (user == null) return "There is nobody called \"" + userName + "\".";
            if (role == WikiRole.Admin || role == WikiRole.Reader) role = null;
            gameData.SetUserProperty(user.Id, RoleProperty, role == null ? "" : role.Value.ToString().ToLowerInvariant());
            return null;
        }

        public bool CanEdit(WikiRole role, WikiPage page)
        {
            if (role < WikiRole.Contributor) return false;
            if (page == null) return true;
            return page.Protection switch
            {
                0 => true,
                1 => role >= WikiRole.Editor,
                _ => role >= WikiRole.Moderator,
            };
        }

        public static bool CanReview(WikiRole role) => role >= WikiRole.Moderator;

        public static string ProtectionText(int level) => level switch
        {
            1 => "Only editors and wiki moderators can edit this page.",
            2 => "Only wiki moderators can edit this page.",
            _ => null,
        };

        // ---- saving ----------------------------------------------------------------------------------------------

        public sealed class EditResult
        {
            public string Error;
            public bool Waiting;
            public WikiPage Page;
            public bool Ok => Error == null;
            public static EditResult Fail(string error) => new() { Error = error };
        }

        private static readonly Regex TitleRule = new(@"^[^#<>\[\]\|\{\}/\\_]{1,100}$", RegexOptions.Compiled);

        /// <summary>
        ///     Saves an edit (or a new page when <paramref name="page"/> is null): published at once for an editor, or
        ///     waiting for review for a contributor. An editor who started from an older version than the page's current
        ///     one is stopped, so nobody's change is lost unseen.
        /// </summary>
        public EditResult Save(SessionInfo session, WikiPage page, string title, string markdown, string summary, string categories, Guid? baseRevisionId)
        {
            var role = RoleOf(session);
            if (!CanEdit(role, page)) return EditResult.Fail("You cannot edit this page.");
            markdown = (markdown ?? "").Replace("\r\n", "\n").TrimEnd() + "\n";
            if (markdown.Trim().Length == 0) return EditResult.Fail("The page is empty.");
            if (markdown.Length > MaxPageLength) return EditResult.Fail("The page is too long (" + MaxPageLength.ToString("N0") + " characters at most).");
            summary = (summary ?? "").Trim();
            if (summary.Length > 300) summary = summary.Substring(0, 300);

            var direct = role >= WikiRole.Editor;
            if (!direct && WaitingOf(session.UserId).Count >= MaxWaitingPerPerson)
                return EditResult.Fail("You have " + MaxWaitingPerPerson + " edits waiting for review already. Please wait until they have been looked at.");
            if (role < WikiRole.Moderator && !TakeEdit(session.UserId))
                return EditResult.Fail("That is a lot of edits in an hour. Please wait a little before saving again.");

            var cats = CleanCategories(categories, out var catError);
            if (catError != null) return EditResult.Fail(catError);

            var now = DateTime.UtcNow;
            if (page == null)
            {
                title = Normalize(title ?? "");
                if (title.StartsWith("Category:", StringComparison.OrdinalIgnoreCase))
                {
                    if (role < WikiRole.Editor) return EditResult.Fail("Only editors can make category pages.");
                    if (!TitleRule.IsMatch(title.Substring(9))) return EditResult.Fail("That title cannot be used. Leave out # < > [ ] | { } / \\ and underscores, and keep it under 100 characters.");
                }
                else if (!TitleRule.IsMatch(title) || title.Contains(':'))
                {
                    return EditResult.Fail("That title cannot be used. Leave out # < > [ ] | { } / \\ : and underscores, and keep it under 100 characters.");
                }
                if (Find(title, out _, out _) != null) return EditResult.Fail("There is a page called \"" + title + "\" already.");
                page = new WikiPage
                {
                    Id = Guid.NewGuid(),
                    Title = title,
                    Slug = SlugOf(title),
                    Categories = "",
                    Aliases = "",
                    Created = now,
                    Updated = now,
                    Protection = 0,
                };
                // a new page a contributor writes exists, empty, until it is accepted: nobody reads it before
                page.Deleted = !direct;
                gameData.Add(page);
            }
            else if (direct && baseRevisionId != null && baseRevisionId != page.CurrentRevisionId)
            {
                var latest = Current(page);
                return EditResult.Fail("Someone saved this page while you were editing it (" + latest?.AuthorName + ", " + latest?.Created.ToString("HH:mm") + " UTC). Your text is still below: copy it, open the page again and add your change to the new version.");
            }

            var revision = new WikiRevision
            {
                Id = Guid.NewGuid(),
                PageId = page.Id,
                AuthorUserId = session.UserId,
                AuthorName = session.UserName,
                Markdown = markdown,
                Summary = summary,
                Created = now,
                Status = (int)(direct ? WikiRevisionStatus.Published : WikiRevisionStatus.Waiting),
                Categories = cats,
                BaseRevisionId = page.CurrentRevisionId == Guid.Empty ? null : page.CurrentRevisionId,
            };
            gameData.Add(revision);
            if (direct) Publish(page, revision, session.UserId);
            return new EditResult { Page = page, Waiting = !direct };
        }

        private void Publish(WikiPage page, WikiRevision revision, Guid reviewer)
        {
            revision.Status = (int)WikiRevisionStatus.Published;
            revision.ReviewedBy = reviewer;
            page.CurrentRevisionId = revision.Id;
            page.Updated = DateTime.UtcNow;
            page.Deleted = false;
            if (revision.Categories != null) page.Categories = revision.Categories;
        }

        private static string CleanCategories(string value, out string error)
        {
            error = null;
            if (value == null) return null;
            var list = value.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(Normalize).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (list.Count > 10) { error = "Ten categories at most."; return null; }
            if (list.Any(x => !TitleRule.IsMatch(x) || x.Contains(':'))) { error = "A category name cannot have # < > [ ] | { } / \\ : or underscores."; return null; }
            return string.Join(";", list);
        }

        private bool TakeEdit(Guid userId)
        {
            var limit = Math.Max(1, settings.GetNumber(ServerSettingsRegistry.WikiEditsPerHour, 30));
            var list = recentEdits.GetOrAdd(userId, _ => new List<DateTime>());
            lock (list)
            {
                var hourAgo = DateTime.UtcNow.AddHours(-1);
                list.RemoveAll(x => x < hourAgo);
                if (list.Count >= limit) return false;
                list.Add(DateTime.UtcNow);
                return true;
            }
        }

        // ---- checks before saving ------------------------------------------------------------------------------

        private static readonly Regex PageLink = new(@"(`[^`\n]*`)|\[\[(?!\s*Item\s*:)([^\[\]|#]*)(?:#[^\[\]|]*)?(?:\|[^\[\]]*)?\]\]|\]\(/wiki/([^)#\s""]+)", RegexOptions.Compiled);
        private static readonly Regex British = new(@"\b(armour|defence|colour|favourite|cancelled|levelling|centre|grey|behaviour|honour)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        ///     What a writer should look at before saving (shown with the preview, never blocking): item names no item has,
        ///     links to pages that do not exist, long dashes, British spellings.
        /// </summary>
        public IReadOnlyList<string> Check(string markdown)
        {
            var notes = new List<string>();
            if (string.IsNullOrWhiteSpace(markdown)) return notes;
            foreach (var name in blocks.UnknownItems(markdown))
                notes.Add("No item is called \"" + name + "\".");
            var missing = new List<string>();
            foreach (Match m in PageLink.Matches(markdown))
            {
                if (m.Groups[1].Success) continue;
                var target = (m.Groups[2].Success ? m.Groups[2].Value : Uri.UnescapeDataString(m.Groups[3].Value)).Trim().TrimStart(':');
                if (target.Length == 0 || target.StartsWith("Special:", StringComparison.OrdinalIgnoreCase)) continue;
                if (Find(target, out _, out _) == null && !missing.Contains(target)) missing.Add(target);
            }
            foreach (var t in missing) notes.Add("There is no page called \"" + t.Replace('_', ' ') + "\" yet.");
            if (markdown.IndexOf('\u2014') >= 0 || markdown.IndexOf('\u2013') >= 0)
                notes.Add("The text has long dashes; the wiki uses plain hyphens, commas or a new sentence.");
            var words = British.Matches(markdown).Select(m => m.Value.ToLowerInvariant()).Distinct().ToList();
            if (words.Count > 0) notes.Add("British spelling: " + string.Join(", ", words) + " (the wiki writes armor, defense, color, gray...).");
            return notes;
        }

        /// <summary>Items for the editor's "insert an item".</summary>
        public IReadOnlyList<RavenNest.Models.Item> SearchItems(string query) => blocks.SearchItems(query, 8);

        // ---- review ----------------------------------------------------------------------------------------------

        /// <summary>Every edit waiting for review, oldest first.</summary>
        public IReadOnlyList<WikiRevision> Waiting() =>
            gameData.GetWikiPages().SelectMany(p => gameData.GetWikiRevisions(p.Id))
                .Where(r => r.Status == (int)WikiRevisionStatus.Waiting).OrderBy(r => r.Created).ToList();

        public IReadOnlyList<WikiRevision> WaitingOf(Guid userId) => Waiting().Where(r => r.AuthorUserId == userId).ToList();

        public WikiPage PageOf(WikiRevision revision) => revision == null ? null : gameData.GetWikiPage(revision.PageId);

        public EditResult Accept(SessionInfo session, Guid revisionId)
        {
            if (!CanReview(RoleOf(session))) return EditResult.Fail("Only wiki moderators review edits.");
            var revision = gameData.GetWikiRevision(revisionId);
            if (revision == null || revision.Status != (int)WikiRevisionStatus.Waiting) return EditResult.Fail("That edit is not waiting any more.");
            var page = PageOf(revision);
            Publish(page, revision, session.UserId);
            return new EditResult { Page = page };
        }

        public EditResult Reject(SessionInfo session, Guid revisionId)
        {
            if (!CanReview(RoleOf(session))) return EditResult.Fail("Only wiki moderators review edits.");
            var revision = gameData.GetWikiRevision(revisionId);
            if (revision == null || revision.Status != (int)WikiRevisionStatus.Waiting) return EditResult.Fail("That edit is not waiting any more.");
            revision.Status = (int)WikiRevisionStatus.Rejected;
            revision.ReviewedBy = session.UserId;
            return new EditResult { Page = PageOf(revision) };
        }

        /// <summary>Makes an old version the page's text again, as a new revision (nothing is lost).</summary>
        public EditResult Restore(SessionInfo session, WikiPage page, Guid revisionId)
        {
            if (!CanReview(RoleOf(session))) return EditResult.Fail("Only wiki moderators restore old versions.");
            var old = Revision(page, revisionId);
            if (old == null) return EditResult.Fail("That version is not of this page.");
            var revision = new WikiRevision
            {
                Id = Guid.NewGuid(),
                PageId = page.Id,
                AuthorUserId = session.UserId,
                AuthorName = session.UserName,
                Markdown = old.Markdown,
                Summary = "Restored the version of " + old.Created.ToString("yyyy-MM-dd HH:mm") + " by " + old.AuthorName,
                Created = DateTime.UtcNow,
                Status = (int)WikiRevisionStatus.Published,
                BaseRevisionId = page.CurrentRevisionId,
            };
            gameData.Add(revision);
            Publish(page, revision, session.UserId);
            return new EditResult { Page = page };
        }

        public bool SetProtection(SessionInfo session, WikiPage page, int level)
        {
            if (page == null || !CanReview(RoleOf(session))) return false;
            page.Protection = Math.Clamp(level, 0, 2);
            return true;
        }

        /// <summary>Hides a page (administrators). Its history stays, and a new page of the same name can be made.</summary>
        public bool Delete(SessionInfo session, WikiPage page)
        {
            if (page == null || RoleOf(session) < WikiRole.Admin) return false;
            page.Deleted = true;
            page.Updated = DateTime.UtcNow;
            return true;
        }

        /// <summary>The published version before this one (what it changed).</summary>
        public WikiRevision Before(WikiRevision revision)
        {
            if (revision == null) return null;
            if (revision.BaseRevisionId != null && revision.Status != (int)WikiRevisionStatus.Published)
                return gameData.GetWikiRevision(revision.BaseRevisionId.Value);
            return gameData.GetWikiRevisions(revision.PageId)
                .Where(r => r.Status == (int)WikiRevisionStatus.Published && r.Created < revision.Created)
                .OrderByDescending(r => r.Created).FirstOrDefault();
        }

        // ---- comparing two versions ------------------------------------------------------------------------------

        public enum DiffKind { Same, Added, Removed }

        public sealed class DiffLine
        {
            public DiffKind Kind;
            public string Text;
        }

        /// <summary>A line by line comparison (longest common lines), with unchanged stretches cut to a few lines of context.</summary>
        public static IReadOnlyList<DiffLine> Diff(string before, string after, int context = 3)
        {
            var a = (before ?? "").Replace("\r\n", "\n").Split('\n');
            var b = (after ?? "").Replace("\r\n", "\n").Split('\n');
            var n = a.Length; var m = b.Length;
            var lcs = new int[n + 1, m + 1];
            for (var i = n - 1; i >= 0; i--)
                for (var j = m - 1; j >= 0; j--)
                    lcs[i, j] = a[i] == b[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            var all = new List<DiffLine>();
            int x = 0, y = 0;
            while (x < n && y < m)
            {
                if (a[x] == b[y]) { all.Add(new DiffLine { Kind = DiffKind.Same, Text = a[x] }); x++; y++; }
                else if (lcs[x + 1, y] >= lcs[x, y + 1]) all.Add(new DiffLine { Kind = DiffKind.Removed, Text = a[x++] });
                else all.Add(new DiffLine { Kind = DiffKind.Added, Text = b[y++] });
            }
            while (x < n) all.Add(new DiffLine { Kind = DiffKind.Removed, Text = a[x++] });
            while (y < m) all.Add(new DiffLine { Kind = DiffKind.Added, Text = b[y++] });

            // keep the changes and a few lines round each; a gap is one empty "Same" line with "..."
            var keep = new bool[all.Count];
            for (var i = 0; i < all.Count; i++)
                if (all[i].Kind != DiffKind.Same)
                    for (var k = Math.Max(0, i - context); k <= Math.Min(all.Count - 1, i + context); k++) keep[k] = true;
            var result = new List<DiffLine>();
            var skipped = false;
            for (var i = 0; i < all.Count; i++)
            {
                if (keep[i]) { result.Add(all[i]); skipped = false; }
                else if (!skipped) { result.Add(new DiffLine { Kind = DiffKind.Same, Text = "..." }); skipped = true; }
            }
            return result;
        }
    }
}
