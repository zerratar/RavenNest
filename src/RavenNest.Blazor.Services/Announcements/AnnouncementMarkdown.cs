using System.Text.RegularExpressions;
using Markdig;

namespace RavenNest.Blazor.Services.Announcements
{
    /// <summary>
    ///     Turns a post's markdown into HTML.
    /// </summary>
    /// <remarks>
    ///     One pipeline, shared by the page that renders a post and the preview in the admin panel.
    ///     A preview that renders through a different pipeline than the real page is worse than no
    ///     preview, because it is confidently wrong.
    ///
    ///     <para>
    ///     Raw HTML is dropped rather than passed through. Only administrators can write these, but
    ///     "only an administrator can inject script into every visitor's page" is not a security
    ///     model, and nothing a post needs to say requires raw HTML.
    ///     </para>
    /// </remarks>
    public static class AnnouncementMarkdown
    {
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
            .DisableHtml()
            .UseAutoLinks()
            .UsePipeTables()
            .Build();

        /// <summary>A line that is nothing but a YouTube link (watch, youtu.be or shorts), and the video id in it.</summary>
        private static readonly Regex VideoLine = new Regex(
            @"^[ \t]*<?https?://(?:www\.|m\.)?(?:youtube\.com/(?:watch\?(?:[^\s>]*&)?v=|shorts/)|youtu\.be/)([A-Za-z0-9_-]{11})[^\s>]*>?[ \t\r]*$",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        private static readonly Regex VideoMark = new Regex(@"<p>rfvideo:([A-Za-z0-9_-]{11})</p>");

        public static string ToHtml(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown)) return "";

            // A YouTube link on a line of its own becomes the video's player. Raw HTML stays off: the player is
            // built here from the 11 character id alone, so nothing a post says ends up in the page as markup.
            var marked = VideoLine.Replace(markdown, m => "rfvideo:" + m.Groups[1].Value);
            var html = Markdown.ToHtml(marked, Pipeline);
            return VideoMark.Replace(html, m =>
                "<div class=\"rf-video\"><iframe src=\"https://www.youtube-nocookie.com/embed/" + m.Groups[1].Value + "\" " +
                "title=\"YouTube video\" loading=\"lazy\" referrerpolicy=\"strict-origin-when-cross-origin\" " +
                "allow=\"accelerometer; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share\" " +
                "allowfullscreen></iframe></div>");
        }

        /// <summary>The first video a post shows (a YouTube link on a line of its own), or null.</summary>
        public static string FirstVideoId(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown)) return null;
            var m = VideoLine.Match(markdown);
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}
