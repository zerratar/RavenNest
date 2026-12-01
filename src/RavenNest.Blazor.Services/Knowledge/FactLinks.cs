using System;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     The link a generated fact carries, so an answer can point at the page it came from.
    /// </summary>
    /// <remarks>
    ///     Always the public site, also on a development server: a fact is repeated to players in
    ///     Discord, and a link to localhost would be no link at all.
    /// </remarks>
    public static class FactLinks
    {
        public const string Site = "https://www.ravenfall.stream";

        /// <summary>The full address of a page of the site, given its path ("/tower").</summary>
        public static string Page(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return Site;
            if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return path;
            return Site + (path.StartsWith("/") ? path : "/" + path);
        }

        /// <summary>
        ///     Caps a fact's text, so one long section cannot crowd out everything retrieved beside
        ///     it. Cut at the end of a sentence where there is one.
        /// </summary>
        public static string Shorten(string text, int max = 2000)
        {
            text = (text ?? "").Trim();
            if (text.Length <= max) return text;

            var cut = text.LastIndexOf('.', Math.Min(max, text.Length - 1));
            if (cut < max / 2) cut = max;

            return text.Substring(0, cut + 1).Trim() + "\n\n(Shortened. The full page is linked.)";
        }
    }
}
