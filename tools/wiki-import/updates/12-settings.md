---
title: Settings
date: 2026-12-15T22:00:00Z
summary: v0.9.8.5a: More names in crowds. Before that, v0.9.8.4a: Turn off auto use and Tower goes on by itself. v0.9.8.3a: Snow cover, and snow in the changing weather during the winter festival. v0.9.8: Tower camera takes turns, Gate breaks, Milestone auras and the bot's Achievements messages; the stream quest bar is in the bottom left corner
categories: Ravenfall
---
The game's **settings** are in the settings window: click the cog in the top right corner, or open the menu (Esc) and pick Settings. The window has tabs for Game, Graphics, Sound, Interface, Bot and Keys. Changes apply right away and are saved when you close the window, in the `game-settings.json` file in the game folder.

Every setting has a hint (hover it) and a button that puts it back to its default, and **Reset page** puts the whole tab back.

## Game

### Observer camera

| Setting | What it does |
|---|---|
| Observer camera rotation | How fast the camera circles the player you are watching, and which way. |
| Time on each player | How long the camera stays on a player before it moves on. |
| Time on subscribers / VIPs / moderators | When the camera picks one of them, it stays on them at least this long. |
| Time after a sub or a cheer | The camera turns to whoever subscribed or cheered, for this long. |
| Time on each island | How long the island camera shows each island before moving to the next. |
| Visit empty islands | Islands with nobody on them still get a turn in the island camera. |
| Regatta camera | The banana island regatta gets its own camera: the start, the leaders, close battles, the buoys and the finish. Any camera key takes the camera back. |
| Tower camera takes turns | While some players are in [the tower](/wiki/The_Tower) and others are outside, the camera takes turns between the tower and the world, longer where more players are. A boss fight keeps the camera in the tower, and your own choice with the tower camera key holds for ten minutes. Off: the camera stays on the side you chose. On by default. |
| Screen shake | Hero mode's hits and the Kraken's roar shake the camera. Always off in potato mode. |
| Cutscenes | A short scene the first time something big happens: Ravebridge rising from the sea, the tower opening, a new tower town. Esc skips it. |
| Looks at the tower | Now and then, on a quiet stream, the camera takes a slow look at the tower on the horizon and comes back (about every quarter of an hour, for a few seconds). Any key or mouse movement ends it. |
| Trees fade in the tower | A tree top between the camera and the players in the tower fades away while it is in the way. Always off in potato mode. |
| Boss attack effects | A tower boss's slam throws up dust and its spit flies and splashes. Off shows only the warning circles on the ground. Always off in potato mode. |
| Boss slams shake the camera | The camera shakes a little when a tower boss slams the ground near it. Always off in potato mode. |

### Free camera and zoom

| Setting | What it does |
|---|---|
| Flying speed | The free camera's speed. Hold Shift to fly five times faster and Alt to go slower; keypad + and - still adjust it while flying. |
| Mouse look | Turning speed while holding the right mouse button or Ctrl in the free camera. |
| Invert mouse look | Moving the mouse up looks down. |
| Scroll zoom | How far one turn of the wheel zooms the player and island cameras. |
| Invert scroll zoom | Scrolling up zooms out. |

### Players

| Setting | What it does |
|---|---|
| Subscriber exp bonus | Who gets the extra exp from your channel's subscription tier: subscribers, or everyone. |
| Kick players who are away | Players who have not typed a command for this long are removed (never, or after 1 to 24 hours). Never by default. |
| Keep players after a restart | How long players stay in the saved game state when the game restarts, from "Don't keep" to "Forever". Forever by default. |
| Tell chat when saved players expire | Posts in chat when players are dropped because their saved state has run out. |
| Always restore players from the server | When the server remembers players in your stream that your saved state did not have (after a reinstall, or a lost state file), bring them back without asking. |

### World

| Setting | What it does |
|---|---|
| Navigation quality | How much time players get to find their way each frame (low, normal, high, ultra). Higher is smoother with many players, and costs more CPU. |
| Give empty houses to players | Moves players into village houses that have nobody living in them. |
| Turn off raids | No [raids](/wiki/Raids) start at all, neither on their own nor by chat command. |
| Turn off dungeons | No [dungeons](/wiki/Dungeons) (gates) start at all, neither on their own nor by chat command. |
| Turn off auto use | Players cannot put scrolls, potions or food on auto use (`!auto use raid scroll 50`). Queued ones wait until it is on again. See [[Commands#Auto use|Auto use]]. |
| Gate breaks | On (the default): raids are breaks, a gate's guardian and its horde out on an island; a gate nobody goes into breaks, and an open break grows, spreads and takes the village's bonus. Off: the classic raids, and a gate nobody goes into just closes. |
| Ravebridge uprisings | Off (the default): [Ravebridge](/wiki/Ravebridge) only opens when you start it. On: now and then the goblins of Ravebridge rise by themselves and pull players into the event. |
| Silly surprises | Little jokes hidden around the world, rare silly moments and a few on special days. Always off in potato mode. |
| Tower open to chat | Viewers can go into [the tower](/wiki/The_Tower) with `!tower` and climb it together, by vote when you are away. Turn it off to close the tower on your stream; players inside can still leave. |
| Tower goes on by itself | On (the default): when a part's objectives are done and enough players are there, its boss is called by itself after 2 minutes, and after a clear everyone climbs on after a short rest in the town. Chat can ask for more time with `!tower wait`. Off: every boss and climb is called by hand or by vote. See [[The Tower#The tower goes on by itself|The tower goes on by itself]]. |
| Join with a code | Raids and dungeons show a word on stream, and viewers join by typing it, such as `!raid apple`. Keeps out those who are not watching. |
| Physics | Simulated physics in the world. Off (the default) saves CPU with many players. Shortcut: F4. |

### Updates

| Setting | What it does |
|---|---|
| Download updates in the background | When a new version is out, the game downloads it while you stream, so updating only needs a quick restart. On by default. |
| Install updates automatically | Once a new version is downloaded, the game restarts into it by itself, when no raid, dungeon or event is running and after a minute's warning in chat. Off by default. Streams on a new version within ten minutes of it coming out are Early Birds. |

### Quest tracker

| Setting | What it does |
|---|---|
| Show the quest tracker | The stream's quests under way and what to do next, always on screen. Drag it by its header. Shortcut: F7. |
| Background | None, soft or solid. None reads best on a calm scene, solid on a busy one. |
| Text size | Normal or large. |
| Show the stream quest | The quest everyone in the stream works on together. |
| Show the village story | The story under way and its step, with chat's votes when it asks a choice. |
| Show stream goals and bounties | The quests you set for your viewers. |

### Stream overlays

| Setting | What it does |
|---|---|
| Write stream label files | Text and json files your streaming software can show. |
| Text files | One plain text file per value, the easiest to add as a text source in OBS. |
| Json files | The same values as json, for overlays that read data. |
| Query engine | A local web API with the game's data, for overlays and tools: see [Query engine](/wiki/Query_engine) for its tables. |
| Query engine address | Where the API listens, as host:port/path (localhost:8888/ravenfall/ by default). |

Some of these apply when the game reloads; the tab has a **Reload now** button.

## Graphics

### Display

| Setting | What it does |
|---|---|
| Window mode | Borderless (the default), fullscreen or windowed. Borderless fills the screen and is the quickest to switch away from while streaming. |
| Resolution | The size the game draws at. |
| Vertical sync | Matches the monitor's refresh rate and stops tearing. The frame rate limit is not used while it is on. |
| Frame rate limit | No limit, or 30 to 240. A lower limit saves power and keeps the computer cool while streaming. |

### Quality

| Setting | What it does |
|---|---|
| Graphics quality | Low, medium or high. Lower levels draw fewer shadows and effects, for slower computers. |
| Draw the world | Off shows a black screen while the game keeps running, to save power when only chat matters. Shortcut: F9. |
| Potato mode | The lowest graphics there are, for computers that are struggling. It also turns off post processing, bloom, grass, tilt shift, cloud shadows, the detailed sea, the volumetric clouds, the weather, ambient occlusion, the ambient effects, wind, dungeon torchlight and haze. |
| Potato mode while in the background | Saves power when another window has focus. |
| Post processing | Color grading and a soft vignette. |
| Bloom | What is brighter than white glows softly: fires and lit windows after dark, lightning, the sun on the sea. |
| Grass, grass distance, grass density | Dense grass and flowers on the islands, how far from the camera it grows and how thick it is. |
| Tilt shift (strength, sharp band, softness) | Blurs the top and bottom of the picture, so the islands look like a miniature world. Off by default. |
| Cloud shadows | Shadows of clouds drift slowly over the islands. |
| Detailed water | Refraction, caustics, whitecaps and sunlight through the waves. Off draws a simpler sea. |
| Volumetric clouds | Soft, sunlit clouds with real depth. Off shows simple low-poly clouds. |
| Changing weather | The sky clears and clouds over as the days go by, with rain, heavy rain and thunderstorms, and snow and blizzards during the [[Winter festival]] (December 1 to January 6). |
| Snow cover | During the winter festival the snow settles on the islands while it snows (the ground, roofs, rocks, the tops of trees, the grass, the village plaza and roads) and melts away after it stops. Off: the snow still falls, the ground stays green. On by default. Potato mode has no changing weather, so no snow. |
| Lightning flashes | The flashes and bolts of a thunderstorm. Turn it off if flashing light bothers you or your viewers. |
| Ambient occlusion, ambient occlusion strength | Soft shading where things meet the ground and in corners. |
| Weather and ambient effects | Snow on Iceheim, cherry petals over Kyojin, butterflies and gulls, fireflies at night, chimney smoke, burning braziers and turning windmills. |
| Wind in the trees | Trees, bushes and plants sway gently in the wind. |
| Battle pets | Battle pets beside their owners, with their leaps, bolts and rings. Off (and in potato mode) they still fight, unseen. |
| Weapon effects | Weapons with an element give it off: embers, frost, sparks or dripping venom. Off in potato mode. |
| Milestone auras | A ring of light at the feet of characters with a combat skill at 250 (bronze), 500 (silver), 750 (gold) or 999. Off in potato mode. |
| Dungeon torchlight | Dungeons go dark and are lit by flickering torches. |
| Atmospheric haze | Far islands fade softly into the air. |

### Day and night

| Setting | What it does |
|---|---|
| Day and night cycle | The sun moves and night falls. Off holds the time of day set below. |
| Follow the clock | Day and night follow the time on your computer. |
| Time of day | Used while the day and night cycle is off. |
| Night brightness | How much moonlight the nights have, from pitch dark to a full moon. |

### Performance

| Setting | What it does |
|---|---|
| View distance | How far away the world is still drawn. Lower is faster. |
| Render resolution | Draws the world at a lower resolution to save GPU time. |
| Clan logos | Clear cache throws away the downloaded logos so they are fetched again. |

## Sound

| Setting | What it does |
|---|---|
| Everything | All of the game's sound at once. |
| Music | The background music and the raid music. |
| Raid horns and dungeon gongs | Also the alert when another stream raids yours. |
| Weather sounds | The rain, and the thunder rolling in as a storm comes. |
| Sound effects | Axes, picks and splashes near the camera, birds, crickets, waves, wind, fires and animals. |

## Interface

| Setting | What it does |
|---|---|
| Language | For the interface and the bot's messages in your chat. A few windows switch over when the game reloads. |
| Interface size | Shortcuts: Ctrl + = and Ctrl + -. |
| Player names over heads | The name tags above characters in the world. |
| More names in crowds | When characters crowd together, a tag without room shows just the name, tags may touch at the edges, and anyone who just wrote in chat is shown first. Off: a tag that would cover another one is hidden. |
| Player list | The list of everyone playing. F1 also hides it, with the rest of the interface. |
| Player list shows | What each row shows on its right: exp per hour, exp left, time to level, or nothing. Shortcut: I. |
| Player details | The panel for the player the camera is watching. Shortcut: F2. |
| Hide logos | Player and clan logos show a plain image instead, everywhere. Shortcut: Ctrl + L. |
| Shortcut bar | The row of keyboard shortcuts along the bottom. When it is off, only the menu button stays. |
| Stream quest bar | The stream quest in the bottom left corner, above the bot and server pills, while one runs or while there is one to start. |
| Effect words | A word over a fighter when an element's effect starts on it (Burning, Chilled, Frozen, Stunned, Poisoned) or a hit does nothing (Immune). |
| Window positions | Reset puts every window back where it started. |
| What's new | Shows the pages about this version's new combat again. |
| Introductions | Ravebridge's introduction and the cutscenes show again the next time. |

## Bot

Which messages the bot posts in your chat, and how the game connects to the bot.

### Messages

| Setting | What it does |
|---|---|
| Exp multiplier running out | A chat warning before an exp multiplier runs out. Pick when: 10 min, 5 min, 3 min, 1 min, 30 s or when it ends. |
| Players joining and leaving | A welcome when someone joins the game, and a goodbye when they leave. |
| Ferry arrivals | A message when a player gets off the ferry. |
| Training warnings | When a player trains something their island can't teach them. |
| Warn players who gain no exp | The bot points anyone training where they gain nothing to a better island. Off by default. The first warning comes after 2 to 30 minutes (5 by default); later ones wait five times as long. |
| Dungeon results / Raid results | The summary in chat when a dungeon (gate) or a raid ends. |
| Achievements | A chat message when a player earns an achievement. Off: they still earn it and its title, and see it with `!achievements`. |

### Loot

| Setting | What it does |
|---|---|
| Loot announcements | The chat messages about raid and dungeon loot. Players get their loot either way. |
| Announcement style | How loot is announced: one item per message, one player per message, all in one message, items and counts, item names only, or no messages. The window shows an example of each. |
| Say where loot came from | `!loot` replies tell whether each item dropped in a raid or a dungeon. |

### Connection

| Setting | What it does |
|---|---|
| RavenBot server | The hosted bot's address, as host:port. Leave it empty for the default. |
| Accept a bot on this computer | For streamers who run RavenBot themselves (see [[Streamer Setup Guide#Running your own bot|Streamer Setup Guide]]). On by default. |
| Local bot port | The port a bot on this computer connects to (4040 by default). |

## Keys

Every keyboard shortcut can be changed here: click a key, then press the new one. Esc cancels, Backspace leaves it unbound, and a key already in use swaps over. Esc always opens the menu and backs out of windows, and the free camera always flies with W A S D, Q and E. See [[Streamer Controls]] for the default keys.

See also: [[Streamer Controls]], [[Streamer Setup Guide]]
