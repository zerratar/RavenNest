using RavenNest.DataAnnotations;
using System;

namespace RavenNest.DataModels
{
    /// <summary>
    ///     A page of the website's wiki (/wiki/&lt;Slug&gt;). Its text is the revision <see cref="currentRevisionId"/>
    ///     points to, the last approved one; every change is a <see cref="WikiRevision"/>. The first pages and their
    ///     history came from the Fandom wiki (docs/wiki-design.md in the game repo).
    /// </summary>
    public partial class WikiPage : Entity<WikiPage>
    {
        [PersistentData] private string title;

        /// <summary>The address: the title with underscores for spaces, as on MediaWiki ("Streamer_Setup_Guide").</summary>
        [PersistentData] private string slug;

        /// <summary>Category names, separated by ';'. A page titled "Category:X" describes the category X.</summary>
        [PersistentData] private string categories;

        /// <summary>Other titles that lead here (Fandom's redirects), separated by ';'.</summary>
        [PersistentData] private string aliases;

        [PersistentData] private Guid currentRevisionId;

        /// <summary>0 anyone who may edit, 1 trusted editors, 2 wiki moderators (WikiProtection).</summary>
        [PersistentData] private int protection;

        [PersistentData] private DateTime created;
        [PersistentData] private DateTime updated;
        [PersistentData] private bool deleted;
    }
}
