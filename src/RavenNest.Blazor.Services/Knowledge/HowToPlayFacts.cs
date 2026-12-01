using System.Collections.Generic;
using System.Linq;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     The how to play page (/how-to-play), as facts.
    /// </summary>
    /// <remarks>
    ///     The one source here that is a copy. The page is written as markup, with nothing behind
    ///     it to read, so its text is repeated below section by section. Whoever changes
    ///     Pages/Front/HowToPlay.razor changes this too; the page says so at its top.
    /// </remarks>
    public static class HowToPlayFacts
    {
        public static IReadOnlyList<Fact> Generate()
        {
            return new List<Fact>
            {
                Make("How do I start playing Ravenfall?",
                    "You do not install anything and you do not need an account. If a streamer is running Ravenfall, you play it by typing in their chat.\n\n" +
                    "1. Find a stream running it. The [streams page](" + FactLinks.Page("/streams") + ") lists everyone playing right now.\n" +
                    "2. Type `!join` in their chat. That creates your character and puts it in the world. Nothing else is needed.\n" +
                    "3. Pick something to train with `!train`, for example `!train mining`. Your character keeps at it whether or not you are still watching.",
                    "how to play", "start", "join", "new player", "beginner", "getting started"),

                Make("Which commands should a new player know?",
                    "- `!join` puts your character into the stream you are watching.\n" +
                    "- `!train` starts training a skill, for example `!train mining`. `!train all` trains Attack, Defense and Strength together. Also answers to `!task`.\n" +
                    "- `!stats` shows your levels, and `!training` says what you are on now.\n" +
                    "- `!raid` and `!dungeon` join whatever the rest of the stream is fighting. These are the moments a stream plays together.\n" +
                    "- `!village` claims a plot in the streamer's town, which boosts one skill for everyone playing there. How much depends on your level in that skill. Also `!town`.\n" +
                    "- `!clan` joins a clan, which shares clan skills and a level everyone contributes to.\n" +
                    "- `!use` eats or drinks something from your inventory. Also `!eat`, `!drink` and `!consume`.\n\n" +
                    "The [commands page](" + FactLinks.Page("/commands") + ") lists them all. A streamer can rename or disable some, so if one does nothing, ask in chat.",
                    "how to play", "commands", "new player", "beginner", "basics"),

                Make("Does my character keep playing when I leave the stream?",
                    "Yes. Your character keeps playing when you close the tab. It stops when the streamer stops running the game, not when you stop watching.",
                    "how to play", "idle", "offline", "leave", "afk"),

                Make("Can I play my character on other streams?",
                    "Yes. Your progress follows you between streams: the same character can play on any channel running Ravenfall. Type `!join` in the chat of the stream you want to play on.",
                    "how to play", "streams", "channel", "progress", "character"),

                Make("Can I play while the streamer is offline?",
                    "Yes, as long as they have left the game running. Type your commands in the channel's chat, for example in twitch.tv/popout/[channel]/chat.",
                    "how to play", "offline", "streamer", "chat"),

                Make("What can I see on the website?",
                    "The website knows more than chat can tell you. Sign in and your [characters page](" + FactLinks.Page("/characters") +
                    ") has your skills, your inventory, and which skill you are closest to leveling.",
                    "how to play", "website", "characters", "inventory", "skills"),

                Make("How do I run Ravenfall on my own stream?",
                    "Playing needs nothing installed. Hosting it does: you run the game client, your viewers type in your chat, and the official bot connects the two. " +
                    "Download the game from the [download page](" + FactLinks.Page("/download") + ").",
                    "how to play", "streamer", "host", "download", "install", "setup"),
            };
        }

        private static Fact Make(string title, string body, params string[] tags)
        {
            return new Fact
            {
                Title = title,
                Body = body,
                Tags = tags.ToList(),
                Source = FactSource.Guide,
                Status = FactStatus.Published,
                SourceUrl = FactLinks.Page("/how-to-play"),
                CreatedBy = "the how to play page"
            };
        }
    }
}
