using RavenNest.Combat;
using System.Collections.Concurrent;
using System.IO;

namespace RavenNest.Blazor.Components
{
    /// <summary>
    ///     The wiki's in-game pictures of the tower's towns and places (wwwroot/imgs/wiki: "town-mossgate.jpg",
    ///     "tower-keeps-hall.jpg"), found by name; null for a place without one.
    /// </summary>
    public sealed class TowerPictures
    {
        private static readonly ConcurrentDictionary<string, bool> known = new();
        private readonly string root;

        public TowerPictures(string webRoot) => root = webRoot;

        public string Town(TowerTownDefinition town) => Find("town-" + town.Key);

        public string Area(TowerArea area) => Find("tower-" + Slug(area.Name));

        private string Find(string name)
        {
            var path = "/imgs/wiki/" + name + ".jpg";
            return known.GetOrAdd(path, p => File.Exists(Path.Combine(root ?? "", p.TrimStart('/')))) ? path : null;
        }

        /// <summary>"The Keep's Hall" is "keeps-hall".</summary>
        public static string Slug(string name)
        {
            name = (name ?? "").ToLowerInvariant().Replace("'", "");
            if (name.StartsWith("the ")) name = name.Substring(4);
            return name.Replace(' ', '-');
        }
    }
}
