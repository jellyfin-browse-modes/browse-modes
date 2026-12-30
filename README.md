<p align="center">
  <img src=".github/assets/banner.svg" alt="Jellyfin Browse Modes — discovery-first browsing for your Jellyfin Movies and TV libraries" width="1280">
</p>

<h1 align="center">Jellyfin Browse Modes</h1>

<p align="center">
  <strong>Discovery-first browsing for Jellyfin Movies &amp; TV libraries — a real server plugin, a web client, and Android TV integration.</strong>
</p>

<p align="center">
  <a href="https://github.com/AvonWilliams/jellyfin-browse-modes/releases/latest"><img src="https://img.shields.io/github/v/release/AvonWilliams/jellyfin-browse-modes?style=flat-square&color=D7BB75" alt="Latest release"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-7FBB8E?style=flat-square" alt="License: MIT"></a>
  <a href="#compatibility"><img src="https://img.shields.io/badge/Jellyfin-12.2%20%E2%80%93%2012.4-69A1C6?style=flat-square" alt="Jellyfin 12.2–12.4"></a>
</p>

> **Independent project.** Jellyfin Browse Modes is a community plugin and client project. It is
> not affiliated with, sponsored by, or endorsed by the Jellyfin project. Jellyfin is a trademark
> of its respective owners.

Open a Movies or TV library in stock Jellyfin and you land in one long alphabetical list. Fine if
you already know what you want; not much help if you don't. Browse Modes puts a grid of tiles in
front of that list, each one a different way in — **Trending**, **Top Rated**, **New Releases**,
**Just Added**, **Random**, and four groups of deeper discovery (Categories, Mood & Themes,
People, Discover). Nothing is hidden: the first tile, **All**, is the ordinary library list
exactly as it was.

What makes it different from stock Jellyfin browsing:

- **Curated discovery into your own library.** Ranked lists (TMDb live, plus IMDb, Netflix,
  Letterboxd and Rotten Tomatoes snapshot lists) are narrowed to the titles you actually own, and
  keep each title's rank badge. Optional "missing" stubs show wanted titles that are not in your
  library yet — they are display-only and never written to your library.
- **Tag-based discovery with a curated taxonomy.** Mood, Story Themes, Plot Elements, Worlds and
  Styles are powered by thousands of TMDb keywords intersected with the tags already on your
  library items. No extra metadata scanner is needed.
- **Server stays stock.** Everything server-side is an ordinary Jellyfin plugin with `/Discover/*`
  endpoints and scheduled tasks. There is no forked Jellyfin server.
- **Clients that fit how Jellyfin works.** The web client is a `jellyfin-web` fork (browsers,
  desktop, and the Android phone app, which is a WebView over the server's web bundle). Android TV
  is handled by **Jellyfinx TV**, an independent native Android TV client.

**Contents:** [What you need](#what-you-need) · [Browsing modes](#browsing-modes-showcase) ·
[Install](#quickstart--installation) · [Architecture & API](#architecture--api) ·
[Compatibility](#compatibility) · [Troubleshooting & FAQ](#troubleshooting--faq) ·
[Documentation](#documentation) · [License](#license)

---

## What you need

Browse Modes has three pieces because Jellyfin clients do not share a UI layer. Your Jellyfin
server itself stays **completely stock** — there is no custom server build.

| Piece | What it is | Needed for |
|---|---|---|
| **Browse Modes plugin** | A Jellyfin plugin installed from the repository URL below | Server-side `/Discover/*` endpoints, ranked lists, counts, people index and recommendations on every client |
| **Web client bundle** | A patched `jellyfin-web` bundle matching your Jellyfin version | The Browse Modes tile grid in web browsers, desktop, and the Jellyfin **phone** app |
| **Jellyfinx TV** | An independent GPL-3.0 Android TV client — [jellyfinx-tv/builds](https://github.com/jellyfinx-tv/builds) | Android TV / Google TV. Works on stock Jellyfin servers and natively integrates with the plugin's `/Discover/*` endpoints when the plugin is installed |

Pick the clients you care about:

- **Browser / phone** → plugin + web bundle
- **Android TV** → plugin + Jellyfinx TV
- **Everything** → all three

> The Jellyfin phone app is a WebView over the server's web bundle, so it inherits the web bundle
> automatically. Android TV is a separate native client, which is why it uses Jellyfinx TV.
> Jellyfinx TV is a separate project from this repository and from the Jellyfin team.

---

## Browsing modes showcase

Every Movies and TV library opens on a grid of tiles: the **6 primary modes** for quick access,
then the **4 meta groups** for browsing deeper. TV libraries swap Studios for Networks and omit
Critics' Picks (series rarely carry critic ratings).

### Primary modes

| Mode | What it does |
|---|---|
| **All** | The ordinary library list, exactly as stock Jellyfin shows it |
| **Trending** | What is popular worldwide right now (TMDb live or a selected ranked source), narrowed to titles you own, with rank badges |
| **Top Rated** | The all-time highest-rated titles from TMDb or a selected ranked source, narrowed to titles you own, with rank badges |
| **New Releases** | Newest titles by release/premiere date, limited to the recent window |
| **Just Added** | Newest arrivals in your library by date added |
| **Random** | A shuffled view for when you can't decide |

### Meta groups

| Group | Opens |
|---|---|
| **Categories** | Genres, Studios / Networks, Decades, Year, Age Rating |
| **Mood & Themes** | Mood, Story Themes, Plot Elements, Worlds, Styles |
| **People** | Actors, Directors, Writers |
| **Discover** | Critics' Picks (Movies), Hidden Gems, Watch Again |

<details>
<summary><strong>All 16 leaf modes &amp; tag taxonomy</strong></summary>

| Leaf mode | Group | What it does |
|---|---|---|
| **Genres** | Categories | Pick one of 19 genre tiles (Action, Adventure, … Western, Other) and browse matching items |
| **Studios / Networks** | Categories | Pick a studio (or a TV network) and browse its titles |
| **Decades** | Categories | 1910s through 2020s timeline tiles — pick a decade, then browse |
| **Year** | Categories | Pick an individual year, then browse |
| **Age Rating** | Categories | Pick an age rating (Everyone, Teen, Mature, Adult, Unrated, …) and browse |
| **Mood** | Mood & Themes | Emotional and aesthetic qualities — *suspenseful, heartwarming, whimsical…* |
| **Story Themes** | Mood & Themes | Narrative concepts — *time travel, heist, revenge, coming of age…* |
| **Plot Elements** | Mood & Themes | Story mechanics — *based on a true story, unreliable narrator, road trip…* |
| **Worlds** | Mood & Themes | Settings and time periods — *new york city, 1950s, medieval, space…* |
| **Styles** | Mood & Themes | Filmmaking styles — *stop motion, film noir, anime, musical, satire…* |
| **Actors** | People | The library's actors, paged and sorted (A–Z, Z–A, most titles, fewest titles) with a letter jump bar |
| **Directors** | People | The library's directors, same paging/sorting |
| **Writers** | People | The library's writers, same paging/sorting |
| **Critics' Picks** | Discover | Best critic scores (Movies only) |
| **Hidden Gems** | Discover | Highest community-rated titles you haven't watched yet |
| **Watch Again** | Discover | Titles sorted by when you last played them |

**Tag taxonomy** — curated TMDb keyword lists, intersected at render time with tags present in
your library so only tags with matching items appear:

| Taxonomy | TMDb keywords |
|---|---:|
| `MOOD_TAGS` | 510 |
| `STORY_THEME_TAGS` | 1,517 |
| `PLOT_ELEMENT_TAGS` | 1,749 |
| `WORLD_TAGS` | 1,975 |
| `STYLE_TAGS` | 627 |

The five tag-based modes show stacked horizontal shelves of posters with sort (random,
alphabetical, item count), shuffle, and shelf/grid toggle controls. The web client ships 67
browse-mode SVG icons for modes, genres, decades and ratings.

</details>

---

## Quickstart & installation

[`install-browse-modes.sh`](install-browse-modes.sh) installs and updates the plugin and the web
bundle on native Debian/Ubuntu (systemd) installs and on Docker containers (official
`jellyfin/jellyfin` and `lscr.io/linuxserver/jellyfin`). It reads [`compat.json`](compat.json),
verifies checksums, backs up before changing files, health-checks the server, and rolls back on
failure.

**Native Debian/Ubuntu:**

```bash
curl -fsSL https://raw.githubusercontent.com/AvonWilliams/jellyfin-browse-modes/refs/heads/main/install-browse-modes.sh | sudo bash
```

**Docker** (run as root or a member of the `docker` group):

```bash
curl -fsSL https://raw.githubusercontent.com/AvonWilliams/jellyfin-browse-modes/refs/heads/main/install-browse-modes.sh | bash -s -- --docker jellyfin
```

> **Precaution:** the one-liners pipe a remote script into a shell. If you prefer to read it first:
>
> ```bash
> curl -fsSL -o install-browse-modes.sh https://raw.githubusercontent.com/AvonWilliams/jellyfin-browse-modes/refs/heads/main/install-browse-modes.sh
> less install-browse-modes.sh
> sudo bash install-browse-modes.sh
> ```
>
> With no target, the script finds Jellyfin servers on the machine (native and Docker), lets you
> choose them, and asks before changing anything.

Then **hard-refresh your browser (Ctrl+Shift+R)** — Jellyfin caches its web interface aggressively.

<details>
<summary><strong>Docker details</strong></summary>

- Supported images: the official `jellyfin/jellyfin` (web root `/jellyfin/jellyfin-web`) and
  `lscr.io/linuxserver/jellyfin` (web root `/usr/share/jellyfin/web`). The script inspects each
  container rather than assuming a path. Podman is not searched.
- The plugin goes into the container's config volume (`/config`), written from the host when it
  is a bind mount, otherwise copied in with `docker cp`.
- The web bundle is copied into the running container. **Recreating the container** (new image,
  `docker compose up`, Watchtower) starts from the stock image and drops the bundle; the plugin
  survives in the config volume. The next auto-update run puts the bundle back once
  `compat.json` has an entry for the new Jellyfin version.
- If you bind-mount the web directory read-only yourself, the script leaves it alone and only
  updates the plugin.
- Options: `--docker NAME`, `--target docker:NAME`, `--host`, `--port`, `--plugin-only`,
  `--web-only`, `--dry-run`, `--status`, `--all`, `-y`, and `--help` for the full list.
- Stopped containers are listed but skipped until started.

</details>

<details>
<summary><strong>Auto-update (3-hourly cron)</strong></summary>

Off by default. Enable it after inspecting a saved copy of the script — the stored copy is what
runs, not a fresh download on every tick:

```bash
curl -fsSL -o install-browse-modes.sh https://raw.githubusercontent.com/AvonWilliams/jellyfin-browse-modes/refs/heads/main/install-browse-modes.sh
less install-browse-modes.sh
sudo bash install-browse-modes.sh --enable-auto-update                              # native
bash install-browse-modes.sh --enable-auto-update --docker jellyfin                 # one container
```

- Adds **one cron line per server**, running every **3 hours** (`<minute> */3 * * *`, with a
  random minute that is kept across re-runs). Native example:
  `27 */3 * * * /usr/local/lib/browse-modes/updater.sh --auto # browse-modes-auto-update`.
- The script copy lives in `/usr/local/lib/browse-modes/` (root) or `~/.local/lib/browse-modes/`
  (non-root Docker user).
- It does **not** upgrade Jellyfin itself, never downgrades, and does nothing when `compat.json`
  has no entry for your Jellyfin version (exit 0, logged).
- Results go to `/var/lib/browse-modes-updater/updater.log` and syslog.
- Check or remove:

  ```bash
  sudo bash /usr/local/lib/browse-modes/updater.sh --status
  bash /usr/local/lib/browse-modes/updater.sh --status --docker jellyfin
  sudo bash /usr/local/lib/browse-modes/updater.sh --disable-auto-update
  bash /usr/local/lib/browse-modes/updater.sh --disable-auto-update --docker jellyfin
  bash /usr/local/lib/browse-modes/updater.sh --disable-auto-update --all
  ```

- Automatic updates do not update themselves; re-run `--enable-auto-update` from a fresh download
  to pick up newer installer logic.

</details>

<details>
<summary><strong>TMDb API key setup</strong></summary>

1. Create a free account at [themoviedb.org](https://www.themoviedb.org/) and request an API key
   at [themoviedb.org/settings/api](https://www.themoviedb.org/settings/api).
2. In Jellyfin open **Dashboard → Plugins → Browse Modes → Settings** and paste the key.
3. Save and restart if prompted. Lists build on server startup and refresh every 4 hours, so give
   them a moment after a restart.

Only **Trending** and **Top Rated** (and the TMDb signal in `/Discover/Similar/{itemId}`) use the
key. Every other mode works without one; Trending and Top Rated simply come up empty. Jellyfin's
own bundled TMDb key is not reachable from plugins, so the plugin needs its own.

</details>

<details>
<summary><strong>Manual plugin repository install</strong></summary>

1. In Jellyfin: **Dashboard → Plugins → Repositories → +** and add:

   ```
   https://avonwilliams.github.io/jellyfin-browse-modes/manifest.json
   ```

2. Go to **Catalog**, find **Browse Modes**, click **Install**, and restart Jellyfin.
3. For the web bundle, download the matching `jellyfin-web-browse-modes-<version>.zip` from
   [AvonWilliams/jellyfin-web releases](https://github.com/AvonWilliams/jellyfin-web/releases),
   unpack it (files are at the top level, no `dist/` wrapper), and copy it over your web root —
   `/usr/share/jellyfin/web` for native apt/linuxserver, `/jellyfin/jellyfin-web` for the
   official Docker image. Hard-refresh afterwards.
4. A Jellyfin package or image upgrade replaces the web directory. See the
   [user guide](docs/USER-GUIDE.md) for backup, bind-mount and `apt-mark hold` options.

</details>

<details>
<summary><strong>Jellyfinx TV on Android TV</strong></summary>

**Jellyfinx TV** is the current Android TV / Google TV client. It is an independent GPL-3.0
project — [github.com/jellyfinx-tv/builds](https://github.com/jellyfinx-tv/builds) — separate from
this repository and from the official Jellyfin apps. It replaced the old patched
`jellyfin-androidtv` v0.19.9 APK.

1. Download the latest `jellyfinx-tv-<version>.apk` from
   [jellyfinx-tv/builds releases](https://github.com/jellyfinx-tv/builds/releases/latest). The
   short link `avonwilliams.github.io/jellyfin-browse-modes/tv` redirects there.
2. Install it on the TV (file manager, or over ADB):

   ```bash
   adb connect <TV-IP>:5555
   adb install -r jellyfinx-tv-<version>.apk
   ```

3. Sign in to your server. With the Browse Modes plugin installed, Jellyfinx TV natively
   integrates with the `/Discover/*` endpoints for the tile grid, ranked lists, pickers, people
   and More Like This. Without the plugin it still works on stock Jellyfin servers — libraries
   open as plain grids and ranked sections are hidden.

Release APKs are ARM-only (`armeabi-v7a`, `arm64-v8a`) and signed with the project release key.
The app checks for its own updates at launch and from **Settings → About → Check for updates**.

</details>

---

## Architecture & API

Three layers, with **no forked Jellyfin server**:

- **Plugin (`plugin/Jellyfin.Plugin.BrowseModes/`)** — a stock-Jellyfin plugin. It exposes
  `/Discover/*` REST endpoints, five scheduled tasks that keep ranked lists, counts, the people
  index and the poster cache warm, SQLite-backed snapshot source lists (IMDb, Netflix, Letterboxd,
  Rotten Tomatoes), and a TMDb client.
- **Web client (`jellyfin-web` fork, released from AvonWilliams/jellyfin-web)** — renders the
  Browse Modes tile grid, pickers, shelves, rank badges and mode-scoped sort settings. Because the
  Jellyfin phone app is a WebView over the server's web bundle, it inherits this automatically.
- **Jellyfinx TV (independent project)** — native Kotlin client that consumes the plugin's
  `/Discover/*` endpoints when present and falls back to plain library grids without it.

<details>
<summary><strong>All <code>/Discover/*</code> endpoints</strong></summary>

| Endpoint | Purpose |
|---|---|
| `GET /Discover/Trending/Movies` | Trending movies owned locally, ranked, plus optional missing-title stubs |
| `GET /Discover/Trending/Shows` | Trending shows owned locally |
| `GET /Discover/TopRated/Movies` | All-time top-rated movies owned locally |
| `GET /Discover/TopRated/Shows` | All-time top-rated shows owned locally |
| `GET /Discover/SourceLists` | Stored snapshot source lists in full, with last-refresh time |
| `GET /Discover/Posters/{key}` | Cached source poster image (anonymous, cached 24 h) |
| `GET /Discover/Studios` | Studios extracted from item metadata |
| `GET /Discover/StudioCounts` | Studio name → item count (cached 24 h) |
| `GET /Discover/Counts` | Picker counts: `type=genre\|rating\|tag\|decade\|year\|studio\|person\|personitems` |
| `GET /Discover/People` | Paged, sorted People index (`kind=Actor\|Director\|Writer`, `sort=az\|za\|most\|fewest`, `nameStartsWith`, `includeLetters`) |
| `GET /Discover/Similar/{itemId}` | Movies + shows recommendations blending TMDb signals with full-library cross-type scoring (anchors episodes/seasons on their series) |
| `GET /Discover/TileLayout` | Deprecated; always returns an empty list (clients use a fixed order) |

Ranked-list query parameters: `userId`, `parentId`, `fields` (comma-delimited), `limit`
(default 24), `source` (default `tmdb`). Responses carry each item's source rank in
`IndexNumber` — the number rendered as the poster rank badge.

</details>

<details>
<summary><strong>Scheduled tasks</strong></summary>

| Task | Default triggers | What it does |
|---|---|---|
| BM: Refresh TMDb discover lists | Startup; every 4 hours | Keeps the TMDb trending and top-rated lists warm |
| BM: Refresh snapshot source lists | Startup; daily | Downloads and stores IMDb, Netflix, Letterboxd and Rotten Tomatoes ranked lists |
| BM: Refresh studio item counts | Startup; every 24 hours | Caches how many titles each studio has |
| BM: Refresh browse mode counts | Startup; every 24 hours | Pre-computes picker item counts and the people index per library |
| BM: Clean up cached source posters | Startup; daily | Deletes cached posters not served for two months |

</details>

---

## Compatibility

[`compat.json`](compat.json) is the source of truth the installer and auto-updater follow. Each
Jellyfin `major.minor` maps to the plugin and web-bundle releases tested on it:

| Jellyfin | Plugin | Web bundle |
|---|---|---|
| **12.4** | `12.4.1` | `12.4.1` |
| **12.3** | `12.3.1` | `12.3.4` |
| **12.2** | `2.4.2` | `2.4.2` |

- Releases are numbered `<Jellyfin major>.<Jellyfin minor>.<patch>`; the first two numbers are the
  Jellyfin line, the last is this project's patch.
- If your Jellyfin version has **no entry** in `compat.json`, the installer changes nothing and
  you stay on stock Jellyfin. Entries are only added after a release is tested.
- Older **12.0** and **12.1** have frozen plugin-only entries in the plugin catalog (no web build
  and no installer entry).
- **Android TV:** [Jellyfinx TV](https://github.com/jellyfinx-tv/builds) — an independent client,
  not version-locked to `compat.json`; it works with stock Jellyfin servers and integrates with
  Browse Modes when the plugin is installed.

---

## Troubleshooting & FAQ

<details>
<summary><strong>The installer says "No tested Browse Modes release for Jellyfin X.Y"</strong></summary>

There is no entry for your Jellyfin version in [`compat.json`](compat.json) yet, so nothing was
changed and you remain on stock Jellyfin. Wait for a tested release for that version, or stay on a
Jellyfin version listed under [Compatibility](#compatibility).
</details>

<details>
<summary><strong>The tiles disappeared after a Jellyfin upgrade</strong></summary>

An apt upgrade or reinstall replaces `/usr/share/jellyfin/web`, and a new Docker image has stock
web files. Re-run the installer (or let automatic updates run); it checks the web file
fingerprints and reinstalls the bundle even when the version marker is still present. Then
hard-refresh the browser (Ctrl+Shift+R). For Docker, recreating the container also drops the
copied bundle — the next auto-update run restores it once a tested release exists.
</details>

<details>
<summary><strong>Checking the server through its API returns 401</strong></summary>

On Jellyfin 12.3 the `X-Emby-Token` header is rejected. Send the token in the `Authorization`
header instead:

```bash
curl -s -H 'Authorization: MediaBrowser Token="YOUR_API_KEY"' http://localhost:8096/Plugins
```
</details>

<details>
<summary><strong>Trending or Top Rated is empty or very short</strong></summary>

Normal for a small library — it is the overlap between your collection and the ranked source. Make
sure a TMDb API key is saved (only those modes need one), and remember the lists build on server
startup and refresh every 4 hours, so give it a moment after a restart.
</details>

<details>
<summary><strong>Will Trending show films I don't own?</strong></summary>

Ranked lists only return library items by default. The optional missing-title stubs (controlled by
the plugin's **Show missing** setting and cap) show wanted titles as "coming soon" cards; they are
display-only and are never added to your Jellyfin library.
</details>

<details>
<summary><strong>Do I need a TMDb account or API key?</strong></summary>

Only for Trending and Top Rated (and the TMDb signal in Similar recommendations). The key is free
from [themoviedb.org/settings/api](https://www.themoviedb.org/settings/api) and goes in the plugin
settings. Every other mode works without one.
</details>

<details>
<summary><strong>Will this survive a Jellyfin update?</strong></summary>

Partly. The **plugin** survives — it is a normal plugin. The **web bundle** does not: a Jellyfin
package upgrade or new Docker image restores stock web files, so the installer or auto-update must
re-apply the bundle once a tested release exists for the new version. **Jellyfinx TV** is
unaffected by server updates and updates itself from its own release channel.
</details>

<details>
<summary><strong>Why is there no Most Watched tile?</strong></summary>

It was dropped. Ranking by total plays across all users needed a new sort key inside the Jellyfin
server's closed `ItemSortBy` enum, which a plugin cannot add; keeping it would have meant forking
the server. Keeping your server stock was the better trade.
</details>

<details>
<summary><strong>Browse Modes does not appear on my Android TV</strong></summary>

Check that you are using [Jellyfinx TV](https://github.com/jellyfinx-tv/builds) (the old patched
`jellyfin-androidtv` APK is superseded) and that the Browse Modes plugin is installed on your
Jellyfin server. Jellyfinx TV works on stock servers, but without the plugin it hides the ranked
sections and opens libraries as plain grids. Browse modes can be toggled per library in
Jellyfinx TV's Libraries settings.
</details>

<details>
<summary><strong>The update failed with "Directory not empty", or a <code>.bm-trash</code> folder was left behind</strong></summary>

On Docker with `/config` on NTFS/FUSE, older script versions could fail while deleting plugin DLLs
that were still open. The current script renames old files into `.bm-trash` next to the plugins
directory (Jellyfin ignores it) and restores them by renaming on rollback. Delete a leftover
`.bm-trash` folder by hand or let the next run remove it. If an update left a broken plugin folder,
stop the container, delete the `Browse Modes_*` folder in the config volume's `plugins` directory,
and run the installer again.
</details>

<details>
<summary><strong>Restoring from a backup</strong></summary>

The installer prints the backup folder in its summary. Each backup holds `web/` (previous web
directory, when replaced) and `plugin/` (previous Browse Modes plugin folder). Native example,
newest backup first:

```bash
B=$(ls -1d /var/lib/browse-modes-updater/backups/2* | tail -1)
sudo systemctl stop jellyfin
sudo rm -rf /usr/share/jellyfin/web && sudo cp -a "$B/web" /usr/share/jellyfin/web
sudo rm -rf /var/lib/jellyfin/plugins/Browse\ Modes_* && sudo cp -a "$B/plugin/." /var/lib/jellyfin/plugins/
sudo systemctl start jellyfin
```

For a container, the backup is under `backups/docker-NAME/<time>/`; copy it back with
`docker cp "$B/web/." NAME:/jellyfin/jellyfin-web/` and copy the plugin folder into the config
volume's `plugins` directory, then `docker restart NAME`. To return to plain Jellyfin, remove the
`Browse Modes_*` plugin folder and restore the stock web files.
</details>

<details>
<summary><strong>Automatic updates did nothing</strong></summary>

Run the stored updater with `--status` and read
`/var/lib/browse-modes-updater/updater.log`. Common reasons: no tested release for your Jellyfin
version, the container was stopped at the time, or the cron user cannot run `docker`.
</details>

---

## Documentation

| Document | For |
|---|---|
| [User guide](docs/USER-GUIDE.md) | What each tile does, install walkthrough, troubleshooting |
| [Technical reference](docs/TECHNICAL.md) | Engineering detail, plugin endpoints, every deviation from stock Jellyfin |
| [Changelog](CHANGELOG.md) | Release history |
| [Releasing](RELEASING.md) | Runbook for supporting a new Jellyfin release |
| [`compat.json`](compat.json) | Tested plugin/web versions per Jellyfin release |
| [10.11 back-port scoping](docs/BACKPORT-10.11.md) | Historical: what the 10.11 backport involved |
| [Android TV port notes](docs/ANDROID-TV-V20-PORT-PLAN.md) | Historical: old `jellyfin-androidtv` fork (superseded by Jellyfinx TV) |

## Contributing

Issues and pull requests are welcome. Please keep the server stock — server-side changes belong
in the plugin, not in a Jellyfin server fork. If you change the web client, rebuild the bundle
and test in a browser as well as with the server plugin installed. Never commit API keys,
tokens, or personal server details.

## Related projects

- **[Jellyfinx TV](https://github.com/jellyfinx-tv/builds)** — independent GPL-3.0 Android TV /
  Google TV client for Jellyfin with native Browse Modes integration (`/Discover/*` endpoints)
  when this plugin is installed; also works on stock Jellyfin servers without the plugin.
- **[AvonWilliams/jellyfin-web](https://github.com/AvonWilliams/jellyfin-web)** — the web client
  fork that carries the Browse Modes UI.
- **[Jellyfin](https://jellyfin.org)** — the free software media server this project extends.
  Jellyfin Browse Modes is not affiliated with or endorsed by the Jellyfin project.

## License

- **Plugin and installer:** [MIT](LICENSE) © 2026 Avon Williams.
- **Web client fork:** GPL-3.0 (a fork of Jellyfin's `jellyfin-web`).
- **Jellyfinx TV:** GPL-3.0, maintained as a separate project under
  [jellyfinx-tv/builds](https://github.com/jellyfinx-tv/builds).
