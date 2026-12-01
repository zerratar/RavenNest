using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RavenNest.BusinessLogic.Data;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     The chat commands, as facts: one per command, from the bot's own commands.json.
    /// </summary>
    /// <remarks>
    ///     The same file the commands page reads (generated-data/commands.json, written by the
    ///     bot), so what an assistant says a command does is what the bot says it does.
    ///
    ///     <para>
    ///     The file lists an alias as a command of its own. Like the page, an alias with the same
    ///     description as the command it points at is folded into it and named as another way to
    ///     type it; one whose description differs stays a command of its own, because then it does
    ///     something else (!raidwar points at !raid). The folding is the page's
    ///     (Pages/Front/Commands.razor.cs), repeated here because that project cannot be referenced
    ///     from this one.
    ///     </para>
    /// </remarks>
    public static class CommandFacts
    {
        public static string DefaultPath => Path.Combine(FolderPaths.GeneratedDataPath, "commands.json");

        /// <summary>The facts for the file at <paramref name="path"/>, or none when it is missing or unreadable.</summary>
        public static IReadOnlyList<Fact> Generate(string path)
        {
            try
            {
                if (!File.Exists(path)) return Array.Empty<Fact>();
                return GenerateFromJson(File.ReadAllText(path));
            }
            catch
            {
                return Array.Empty<Fact>();
            }
        }

        public static IReadOnlyList<Fact> GenerateFromJson(string json)
        {
            List<Command> loaded;
            try
            {
                loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Command>>(json ?? "");
            }
            catch
            {
                loaded = null;
            }

            var facts = new List<Fact>();
            if (loaded == null) return facts;

            loaded = loaded.Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name)).ToList();

            var byName = new Dictionary<string, Command>(StringComparer.OrdinalIgnoreCase);
            foreach (var command in loaded) byName[command.Name] = command;

            var aliases = new Dictionary<Command, List<string>>();
            var folded = new HashSet<Command>();

            foreach (var command in loaded)
            {
                var root = Root(command, byName);
                if (root == null || ReferenceEquals(root, command)) continue;

                if (!aliases.TryGetValue(root, out var names)) aliases[root] = names = new List<string>();
                names.Add(command.Name);
                folded.Add(command);
            }

            foreach (var command in loaded.Where(x => !folded.Contains(x)).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                var name = command.Name.Trim().TrimStart('!').ToLowerInvariant();
                var also = aliases.TryGetValue(command, out var names)
                    ? names.Select(x => x.Trim().TrimStart('!').ToLowerInvariant()).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList()
                    : new List<string>();

                var text = "`!" + name + "`: " + (string.IsNullOrWhiteSpace(command.Description) ? "A chat command." : command.Description.Trim());

                if (!string.IsNullOrWhiteSpace(command.UsageExample)) text += "\n\nExample: `" + command.UsageExample.Trim() + "`";

                var options = (command.Options ?? new List<Option>()).Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name)).ToList();
                if (options.Count > 0)
                {
                    text += "\n\nWhat you can add:";
                    foreach (var option in options)
                    {
                        text += "\n- " + option.Name + (option.IsRequired ? " (needed)" : " (optional)") +
                                (string.IsNullOrWhiteSpace(option.Description) ? "" : ": " + option.Description.Trim());

                        var choices = (option.Choices ?? new List<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
                        if (choices.Count > 0) text += " Choices: " + string.Join(", ", choices) + ".";
                    }
                }

                if (also.Count > 0) text += "\n\nAlso answers to " + string.Join(", ", also.Select(x => "`!" + x + "`")) + ".";

                // What is left pointing at another command does something related, not the same.
                if (!string.IsNullOrWhiteSpace(command.Alias) && byName.ContainsKey(command.Alias))
                {
                    text += "\n\nSee also `!" + command.Alias.Trim().TrimStart('!').ToLowerInvariant() + "`.";
                }

                if (command.RequiresBroadcaster) text += "\n\nOnly the streamer can use it.";

                text += "\n\nA streamer can rename or disable some commands, so if one does nothing, ask in chat.";

                var tags = new List<string> { "commands", "command", name };
                if (!string.IsNullOrWhiteSpace(command.Category)) tags.Add(command.Category.Trim().ToLowerInvariant());
                tags.AddRange(also);

                facts.Add(new Fact
                {
                    Title = "The !" + name + " command" + (also.Count > 0 ? " (" + string.Join(", ", also.Select(x => "!" + x)) + ")" : ""),
                    Body = FactLinks.Shorten(text),
                    Tags = tags.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                    Source = FactSource.Command,
                    Status = FactStatus.Published,
                    SourceUrl = FactLinks.Page("/commands"),
                    CreatedBy = "the bot's command list"
                });
            }

            return facts;
        }

        /// <summary>
        ///     Follows the alias chain to the command this one is a second name for (itself when it
        ///     is not one). The visited set is there because nothing stops the file naming a cycle.
        /// </summary>
        private static Command Root(Command command, Dictionary<string, Command> byName)
        {
            var visited = new HashSet<Command>();
            var current = command;

            while (current != null && visited.Add(current))
            {
                if (string.IsNullOrEmpty(current.Alias) ||
                    !byName.TryGetValue(current.Alias, out var target) ||
                    ReferenceEquals(target, current) ||
                    !string.Equals((current.Description ?? "").Trim(), (target.Description ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return current;
                }

                current = target;
            }

            return current;
        }

        private sealed class Command
        {
            public string Name { get; set; }
            public string Description { get; set; }
            public string Alias { get; set; }
            public string Category { get; set; }
            public bool RequiresBroadcaster { get; set; }
            public string UsageExample { get; set; }
            public List<Option> Options { get; set; }
        }

        private sealed class Option
        {
            public string Name { get; set; }
            public string Type { get; set; }
            public string Description { get; set; }
            public bool IsRequired { get; set; }
            public List<string> Choices { get; set; }
        }
    }
}
