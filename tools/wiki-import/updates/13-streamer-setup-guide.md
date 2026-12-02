---
title: Streamer Setup Guide
date: 2026-12-02T12:13:00Z
summary: Brought up to v0.9.7: Sign in with Twitch, the hosted bot and the /bot page, system requirements from the download page, Keep players after a restart, updates; local bot steps without the old token screenshots and without the .NET install
categories: Ravenfall
aliases: Setup Guide; Streaming Setup
---
*See also: [Streamer Controls](/wiki/Streamer_Controls), [Settings](/wiki/Settings)*

## How to Set up Ravenfall for Streaming

The game is free, and your viewers play from chat, so there is nothing for them to install.

### System Requirements:

The [download page](/download) gives these as estimates for about 25 players. More players than that wants more machine.

- 64 bit Windows 10 or later.
- An i5-6700 or equivalent, with at least four cores.
- A GTX 970 or equivalent: a dedicated graphics card rather than integrated.

A Linux build is also on the download page. It is experimental: it is not officially supported, it has no working auto update, and it needs a graphics card with Vulkan support. After unpacking it, run `chmod +x Ravenfall.x86_64`.

### Procedure:

#### STEP 1 - Download the Client

Go to the [download page](https://www.ravenfall.stream/download) and click **Download for Windows** (or download straight from https://www.ravenfall.stream/download/latest). Use [7-zip](https://www.7-zip.org/) or a similar software to unpack the Ravenfall game files into a folder of their own.

#### STEP 2 - Sign In

Open the Ravenfall client (in the unzipped folder there is a file called Ravenfall.exe) and click **Sign in with Twitch**. The game shows a code and opens the Ravenfall website in your browser. Check that the website shows the same code, and approve it there. The game signs in by itself, and from then on every time it starts on this computer. If you have never played Ravenfall, signing in with Twitch makes your account; there is nothing else to fill in.

You can also sign in with your Twitch username and a game password instead. That password is only for the game client: set it at https://www.ravenfall.stream/password if you want one. It is not your Twitch password.

You should now see the village on Home island.

#### STEP 3 - Twitch Chat

Open your Twitch channel chat (you can use your Streamlabs, twitch.tv/[username], or twitch.tv/popout/[username]/chat), and type `!join`.

You should get a response from RavenfallOfficial, the Ravenfall bot, and your character should be visible in the client. The bot joins your channel when the game starts. If RavenfallOfficial does not respond, look at the [Bot page](https://www.ravenfall.stream/bot) on the website (signed in): it says whether the bot is in your channel, and whether it is joining an old channel name after a Twitch rename. You can also try making RavenfallOfficial a Moderator in your channel, and try again.

#### STEP 4 - Window Mode

The game starts borderless, filling the screen. To run it in a window, change Settings > Graphics > Window mode, or press ALT + ENTER.

#### STEP 5 (Recommended) - Keep Players After a Restart

Click the cog in the upper right corner to open the settings, and look at Game > Players > **Keep players after a restart**. It decides how long players stay in your saved game state when the game restarts. It is "Forever" unless you changed it; keep it that way so your viewers do not have to `!join` again after every restart.

#### STEP 6 (Optional) - Updates

New versions download in the background while you stream, and a card in the bottom left corner offers **Update now**. To have the game install updates by itself, turn on Settings > Game > Updates > **Install updates automatically**: it restarts into the new version when no raid, dungeon or event is running, after a minute's warning in chat. The first stream on each new version, and every stream on it within ten minutes, earn titles (see the download page).

## Additional Notes and Tips

- The download page says the Ravenfall music is public domain and can be used on stream.
- The client must be running in order for characters to gain exp, even if the stream is offline.
- Players can go to twitch.tv/popout/[username]/chat to input commands while you're offline.
- Ravenfall doesn't have to be visible on the stream. Some Ravenfall streamers will keep the client going offscreen and viewers will input commands regardless, for example, if a raid or dungeon starts.
- Consider using bot commands (NightBot, StreamLabs, StreamElements) to provide game information to players, based on information in this wiki, or point them to the [command list](/commands) with `!help`.
- Shift + Tab puts the game into free camera mode. See [Streamer Controls](/wiki/Streamer_Controls) for a full list of keys and camera controls.
- Your village's houses (huts) give an exp boost to a skill for everyone playing on your stream. Build and move them in build mode (the **BUILD MODE** button on the town bar), choose who lives where on your town page on the website, or set every hut to one skill with `!village <skill>`. See [[Village]].
    - Try not to spread yourself too thin when choosing your village bonuses. On a new server, putting everything into one skill is usually better than a little of each.
- If your stream has many players and your computer struggles, try potato mode or turn off single effects under Settings > Graphics. See [[Settings]].

## Running your own bot

Most streamers use RavenfallOfficial, the bot hosted by the Ravenfall team, and need nothing more. If you would rather have your own Twitch account, or your own bot account, answer the commands, you can run the local bot, RavenBot, on the same computer as the game.

### STEP 1 - Two-Factor Authentication

Set up Two-Factor Authentication for the Twitch account the bot will use: https://help.twitch.tv/s/article/two-factor-authentication?language=en_US

### STEP 2 - Download the Local Bot

Head to https://github.com/zerratar/Ravenfall-Legacy/releases/ and download the latest `RavenBot.7z` under the Assets (`RavenBot-linux.7z` for Linux). Use the bot from the same release as your game: a new release with new commands says so in its notes.

### STEP 3 - Unpack it

Use [7-zip](https://www.7-zip.org/) or a similar software to unpack the files into a folder of their own. The bot comes self-contained: no .NET install is needed. On Linux, run `chmod +x RavenBot` after unpacking.

### STEP 4 - Run RavenBot.exe

Run RavenBot.exe from the unpacked folder. The first time, it opens a Settings window with two fields:

1. **Which Twitch channel should the bot connect to?** Type your own channel name, the stream the game runs on.
2. **Twitch Bot Auth Token.** Click **Generate**. Your browser opens Twitch's sign-in page: sign in with the Twitch account that should be the bot (your bot account, or your own account) and allow access. The token fills in by itself. If the Generate button does not work, use the **Online Token Generator** link in the same window, sign in there on the bot's Twitch account, and paste the access token it gives you into the field.

Click **Save**. The bot remembers this, so it does not ask again.

### STEP 5 - Start the game

The game accepts a bot on the same computer by default (Settings > Bot > Connection > **Accept a bot on this computer**, port 4040). Start Ravenfall with RavenBot running; the game connects to it by itself. Type `!join` in your chat to check that the bot answers.

See also: [[Commands]], [[Streamer Controls]], [[Settings]]
