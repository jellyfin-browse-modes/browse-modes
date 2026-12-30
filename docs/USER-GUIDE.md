# Browse Modes — User Guide

What this change does, and how to install it.

> **Related documents**
> - [TECHNICAL.md](./TECHNICAL.md) — the full engineering reference:
>   every file changed, why, the known gotchas, and how to re-apply all of it to a newer Jellyfin
>   release.
> - [HANDOFF.md](../README.md) — one-page overview and repo map.

---

## What it does

Normally, clicking a Movies or TV library in Jellyfin drops you straight into one long
alphabetical list of everything you own. Fine if you know what you want. Not much help if you
don't.

This change puts a menu in front of that list. Click a library and you get a grid of tiles, each
one a different way in:

<p align="center"><em>Movies → <strong>Browse by…</strong> → Trending → the trending films you actually own</em></p>

Nothing is hidden. The first tile, **All**, is the ordinary list exactly as it was.

## The tiles

### Discovery

| Tile | Shows you |
|---|---|
| **All** | Everything, as normal |
| **Trending** | What's popular worldwide right now, that you own |
| **Top Rated** | The all-time greats (from TMDb) that you own |
| **Genres** | Grouped by genre |
| **😊 Mood** | Browse by emotional and aesthetic qualities — *suspenseful, heartwarming, whimsical…* |
| **🎬 Story Themes** | Browse by narrative topic — *time travel, heist, revenge, coming of age…* |
| **📋 Plot Elements** | Browse by story mechanics — *based on a true story, unreliable narrator, road trip…* |
| **🌍 Worlds** | Browse by setting and time period — *new york city, 1950s, medieval, space…* |
| **🎨 Styles** | Browse by filmmaking style — *stop motion, film noir, anime, musical, satire…* |
| **💎 Hidden Gems** | Highest-rated things you haven't watched yet |
| **Random** | Shuffled, for when you can't decide |

### Library tools

| Tile | Shows you |
|---|---|
| **Just Added** | Newest arrivals in your library first |
| **New Releases** | Newest by release date, not by when you added it |
| **Critics' Picks** | Best critic scores |
| **Watch Again** | What you watched most recently |
| **Decades** | Pick a decade, then browse it |
| **Studios** / **Networks** | Grouped by studio, or by network for TV |
| **Age Rating** | Pick a rating, then browse it |

The five discovery categories (Mood, Story Themes, Plot Elements, Worlds, Styles) show stacked
horizontal shelves of posters. A sort dropdown lets you choose between random, alphabetical, and
by-item-count ordering, and a shuffle button re-randomises on demand. A toggle switches between
the shelf view and a compact tile picker.

**Trending** and **Top Rated** put a small numbered badge on each poster. That number is the
title's position in TMDb's worldwide ranking — it is not a ranking of your library.

Each tile remembers its own sort order. If you change the sort inside **Just Added**, your normal
library view is left alone.

## Which devices get it

| Device | How it arrives |
|---|---|
| Web browser | Automatically, once the server is updated |
| Jellyfin **phone** app (Android) | Automatically, once the server is updated |
| Android TV / Google TV | **Jellyfinx TV** — an independent Android TV client ([jellyfinx-tv/builds](https://github.com/jellyfinx-tv/builds)) — see below |

The phone app is really a web browser in disguise: it loads its screens from the server, so it
picks up the change for free. Android TV is a completely separate native client that only asks
the server for data and draws everything itself, which is why it needs its own install.

**Jellyfinx TV** is the current Android TV client. It is an independent GPL-3.0 app (not part of
the official Jellyfin project) that works with stock Jellyfin servers, and when the Browse Modes
plugin is installed it natively integrates with the plugin's `/Discover/*` endpoints for the
Browse Modes tile grid, ranked lists, pickers and people lists. The older patched
`jellyfin-androidtv` v0.19.9 fork (and `patches/jellyfin-androidtv-browse-modes.patch`) is
**historical and superseded** by Jellyfinx TV.

The new tag-based discovery tiles (Mood, Story Themes, etc.) depend on items having TMDb keywords
stored as Jellyfin tags, which comes automatically from the standard metadata scanners. No extra
setup needed.

---

# Installing

Two parts. **The server part is required.** The TV part is only needed if you want the tiles on
your television.

## Part 1 — The server side

This covers the browser and the phone app, and it also supplies the data that Trending and Top
Rated need on every client — including the TV.

**Your Jellyfin server stays completely standard.** There is no custom server build. You install
a plugin, exactly like any other Jellyfin plugin.

### Step 1: Install the plugin

In Jellyfin: **Dashboard → Plugins → Repositories → +**, and add this URL:

```
https://avonwilliams.github.io/jellyfin-browse-modes/manifest.json
```

Then go to **Catalog**, find **Browse Modes**, click Install, and restart Jellyfin.

### Step 2: Give it a TMDb key

Open the plugin's settings and paste in a TMDb API key. They're free — sign up at
themoviedb.org and copy the key from your account settings.

Only **Trending** and **Top Rated** use it. Every other tile works without one; those two will
just come up empty.

### Step 3: Install the web interface

Download `jellyfin-web-browse-modes.zip` from the [Releases page](../../releases) and unpack it
over your server's web folder.

#### Docker

```bash
unzip jellyfin-web-browse-modes.zip
docker cp dist/. <your-container>:/jellyfin/jellyfin-web/
```

The web root is baked into the image. Recreating the container or pulling a newer Jellyfin image
silently restores the stock client — to make it stick, bind-mount the unpacked dist over the web
root rather than copying it:

```
-v /path/to/dist:/jellyfin/jellyfin-web:ro
```

#### Native Linux (apt / deb)

The web root is `/usr/share/jellyfin/web`. Replace it with the downloaded bundle:

```bash
unzip jellyfin-web-browse-modes.zip
sudo cp -a /usr/share/jellyfin/web /usr/share/jellyfin/web.bak   # backup the stock client
sudo cp -a dist/. /usr/share/jellyfin/web/
```

A `jellyfin-web` package update will replace the web folder and remove the tiles. To prevent
that:

```bash
sudo apt-mark hold jellyfin-web
```

When you want to upgrade Jellyfin itself, unhold, upgrade, re-apply the bundle, and re-hold:

```bash
sudo apt-mark unhold jellyfin-web
sudo apt upgrade
# re-copy the latest dist bundle into /usr/share/jellyfin/web/
sudo apt-mark hold jellyfin-web
```

Alternatively, replace the web directory with a symlink to a persistent location so upgrades
leave it alone:

```bash
sudo mv /usr/share/jellyfin/web /opt/jellyfin-web
sudo ln -s /opt/jellyfin-web /usr/share/jellyfin/web
# unpack new dist bundles into /opt/jellyfin-web/
```

### Step 4: Hard-refresh your browser

**Ctrl+Shift+R.** Jellyfin caches its own interface aggressively, and without this the tiles
simply won't appear and you'll think the install failed. This trips people up constantly.

On the phone app, force-close it and reopen.

### Prefer to build it yourself?

The web bundle can be built from source instead of downloading it:

```bash
cd jellyfin-web
npm ci
npm run build:production      # -> dist/
```

Needs Node 24 or newer.

---

## Part 2 — Android TV with Jellyfinx TV

The Android TV client is **Jellyfinx TV** — an independent GPL-3.0 Jellyfin client for Android TV
and Google TV. It replaces the old patched `jellyfin-androidtv` v0.19.9 fork (see
[Historical Android TV fork](#historical-android-tv-fork) below).

Jellyfinx TV works with stock Jellyfin servers. With the Browse Modes plugin installed on your
server it natively integrates with the plugin's `/Discover/*` endpoints, so you get the Browse
Modes grid, ranked lists (Trending, Top Rated and the snapshot sources), pickers, people lists and
More Like This recommendations. It is the **TV app that needs the plugin half of this project** —
the web bundle is irrelevant to it.

### Step 1: Download Jellyfinx TV

Get the latest release from [jellyfinx-tv/builds](https://github.com/jellyfinx-tv/builds/releases/latest)
(or the short link `avonwilliams.github.io/jellyfin-browse-modes/tv`, which redirects there).

On the TV you can install it with Android's file manager or with ADB.

### Step 2: Install with ADB (optional)

On the television:

1. **Settings → Device Preferences → About**
2. Scroll to **Build** and click it **seven times**. You'll see "You are now a developer".
3. Go back to **Settings → Device Preferences → Developer options**
4. Turn on **Network debugging** (sometimes called USB debugging / ADB debugging)

Note the TV's IP address from **Settings → Network & Internet**.

```bash
adb connect <TV-IP>:5555
adb install -r jellyfinx-tv-<version>.apk
```

**The TV will show a prompt** the first time — "Allow debugging from this computer?" Accept it,
and tick *Always allow* so you don't have to repeat this. The install fails until you do.

If Play Protect rejects the install, see the [Jellyfinx TV install notes](https://github.com/jellyfinx-tv/builds#play-protect-blocks-the-install).

### Step 3: Open it

Open **Jellyfinx TV**, enter your server address (for example `http://<SERVER-IP>:8096`), and
sign in. Click a Movies or TV library and you should see the Browse Modes grid.

Browse modes can be turned on or off per library in Jellyfinx TV's **Libraries** settings.

### If the TV can't be found

- **Is your VPN on?** A VPN on the computer hides the TV completely. This is the single most
  common cause. Turn it off and retry.
- **Is the TV actually awake?** A sleeping TV won't answer.
- Ordinary `ping` won't find it — it only responds on its debugging port. To scan for it:
  ```bash
  nmap -p 5555 --open <YOUR-SUBNET>.0/24
  ```
- Still stuck? Re-check that Network debugging is still on. Some TVs reset it after an update.

### Historical Android TV fork

Earlier versions of this project shipped a patched fork of `jellyfin-androidtv` v0.19.9. That
approach is **historical and superseded** by Jellyfinx TV. Its engineering notes remain in
`docs/ANDROID-TV-*.md`, and the patch remains at
`patches/jellyfin-androidtv-browse-modes.patch` for reference only — do not install that old APK.

---

## Turning it off

If you'd rather go straight into the plain list again:

**On TV (Jellyfinx TV)** — open the app's **Libraries** settings and switch **Browse modes** off
for the library. Per library, so you can have tiles for Movies and not for TV.

**On web/phone** — set a specific landing view for the library in its settings, and the tile page
is skipped.

Neither uninstalls anything, and neither affects the other.

---

## Common questions

**Do I need a TMDb account or API key?**
Yes, for Trending and Top Rated only. Keys are free from themoviedb.org and go in the plugin's
settings. Jellyfin does bundle a key for its own metadata lookups, but that lives in a part of
the server a plugin isn't allowed to reach, so this needs its own.

**Will Trending show films I don't own?**
No, deliberately. It only ever shows things already in your library, so you never click a poster
and hit a dead end. If you want request-what-you-don't-have, that's what Jellyseerr is for.

**Trending is empty or very short.**
Normal for a small library — it's the overlap between your collection and TMDb's worldwide
ranking. On a 56-film library it found 5 matches. Check you've entered a TMDb key, and note the
lists build on server startup and then refresh every 4 hours, so give it a minute after a
restart.

**Why is there no Most Watched tile?**
It was dropped. Ranking by total plays across all users needed a change inside the Jellyfin
server itself, which would have meant shipping a modified server rather than a plugin. Keeping
your server standard was worth more than one tile.

**Will this survive a Jellyfin update?**
Partly. The **plugin** survives — it's a normal plugin and keeps working. The **web interface**
does not: a Jellyfin update replaces the web folder, so you'd re-copy it afterwards. The **Android
TV client** (Jellyfinx TV) is unaffected by server updates; it checks for its own updates at launch
and from **Settings → About → Check for updates**.
