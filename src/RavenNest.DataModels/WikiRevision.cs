using RavenNest.DataAnnotations;
using System;

namespace RavenNest.DataModels
{
    /// <summary>
    ///     One version of a wiki page's text (Markdown). Nothing is ever overwritten: an edit, a revert or an
    ///     imported Fandom revision each adds one.
    /// </summary>
    public partial class WikiRevision : Entity<WikiRevision>
    {
        [PersistentData] private Guid pageId;

        /// <summary>The website account that wrote it; empty for revisions imported from Fandom.</summary>
        [PersistentData] private Guid? authorUserId;

        /// <summary>The name shown: the account's, or the Fandom author's for an imported revision.</summary>
        [PersistentData] private string authorName;

        [PersistentData] private string markdown;
        [PersistentData] private string summary;
        [PersistentData] private DateTime created;

        /// <summary>0 published, 1 waiting for review, 2 rejected (WikiRevisionStatus).</summary>
        [PersistentData] private int status;

        [PersistentData] private Guid? reviewedBy;

        /// <summary>The Fandom revision id an imported revision came from; 0 for our own.</summary>
        [PersistentData] private long sourceId;

        /// <summary>The page's categories this edit sets (';' between them) when it is published; null leaves them.</summary>
        [PersistentData] private string categories;

        /// <summary>The revision the editor started from (the page's current one then): what a reviewer compares with.</summary>
        [PersistentData] private Guid? baseRevisionId;
    }
}
