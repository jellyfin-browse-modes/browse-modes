import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

export const BASE = import.meta.env.BASE_URL.replace(/\/$/, '');
export const href = (path: string) => `${BASE}${path.startsWith('/') ? path : `/${path}`}`;
export const iconUrl = (name: string) => href(`/icons/browse-modes/${name}.svg`);

export const GITHUB_REPO = 'https://github.com/jellyfin-browse-modes/browse-modes';
export const RELEASES_URL = `${GITHUB_REPO}/releases/latest`;
export const WEB_FORK = 'https://github.com/jellyfin-browse-modes/jellyfin-web';
export const JELLYFINX_TV = 'https://github.com/jellyfinx-tv/builds';
export const JELLYFINX_TV_RELEASES = `${JELLYFINX_TV}/releases/latest`;
export const MANIFEST_URL = 'https://jellyfin-browse-modes.github.io/browse-modes/manifest.json';
export const INSTALLER_RAW =
  'https://raw.githubusercontent.com/jellyfin-browse-modes/browse-modes/refs/heads/main/install-browse-modes.sh';
export const INSTALLER_URL = `${GITHUB_REPO}/blob/main/install-browse-modes.sh`;

export type Accent = 'slate' | 'gold' | 'sage';

export interface ModeTile {
  name: string;
  icon: string;
  blurb: string;
  accent: Accent;
}

export const primaryModes: ModeTile[] = [
  {
    name: 'All',
    icon: 'all',
    blurb: 'The ordinary library list, exactly as stock Jellyfin shows it.',
    accent: 'slate',
  },
  {
    name: 'Trending',
    icon: 'trending',
    blurb: 'What is popular worldwide right now, narrowed to titles you own, with rank badges.',
    accent: 'sage',
  },
  {
    name: 'Top Rated',
    icon: 'top-rated',
    blurb: 'The all-time highest-rated titles you own, with rank badges.',
    accent: 'gold',
  },
  {
    name: 'New Releases',
    icon: 'new-releases',
    blurb: 'Newest titles by release or premiere date.',
    accent: 'slate',
  },
  {
    name: 'Just Added',
    icon: 'just-added',
    blurb: 'Newest arrivals in your library by date added.',
    accent: 'sage',
  },
  {
    name: 'Random',
    icon: 'random',
    blurb: 'A shuffled view for when you cannot decide.',
    accent: 'gold',
  },
];

export interface LeafMode {
  name: string;
  icon: string;
  blurb: string;
  tags?: string;
}

export interface MetaGroup {
  name: string;
  icon: string;
  tagline: string;
  accent: Accent;
  leaves: LeafMode[];
  extraIcons?: { label: string; icon: string }[];
  note?: string;
}

export const metaGroups: MetaGroup[] = [
  {
    name: 'Categories',
    icon: 'categories',
    tagline: 'Genres, studios and networks, decades, years and age ratings.',
    accent: 'slate',
    leaves: [
      { name: 'Genres', icon: 'genres', blurb: 'Pick from 19 genre tiles and browse matching items.' },
      {
        name: 'Studios / Networks',
        icon: 'studios',
        blurb: 'Pick a studio — or a TV network — and browse its titles.',
      },
      { name: 'Decades', icon: 'decades', blurb: 'A 1910s–2020s timeline: pick a decade, then browse.' },
      { name: 'Year', icon: 'year', blurb: 'Pick an individual year, then browse.' },
      { name: 'Age Rating', icon: 'age-rating', blurb: 'Pick a rating band and browse.' },
    ],
    extraIcons: [
      { label: 'TV networks', icon: 'networks' },
    ],
  },
  {
    name: 'Mood & Themes',
    icon: 'mood-and-themes',
    tagline: 'Curated TMDb keywords for mood, stories, plots, worlds and styles.',
    accent: 'gold',
    leaves: [
      {
        name: 'Mood',
        icon: 'mood',
        blurb: 'Emotional and aesthetic qualities — suspenseful, heartwarming, whimsical…',
        tags: '510 TMDb keywords',
      },
      {
        name: 'Story Themes',
        icon: 'story-themes',
        blurb: 'Narrative concepts — time travel, heist, revenge, coming of age…',
        tags: '1,517 TMDb keywords',
      },
      {
        name: 'Plot Elements',
        icon: 'plot-elements',
        blurb: 'Story mechanics — based on a true story, unreliable narrator, road trip…',
        tags: '1,749 TMDb keywords',
      },
      {
        name: 'Worlds',
        icon: 'worlds',
        blurb: 'Settings and time periods — new york city, 1950s, medieval, space…',
        tags: '1,975 TMDb keywords',
      },
      {
        name: 'Styles',
        icon: 'styles',
        blurb: 'Filmmaking styles — stop motion, film noir, anime, musical, satire…',
        tags: '627 TMDb keywords',
      },
    ],
  },
  {
    name: 'People',
    icon: 'people',
    tagline: 'Actors, directors and writers with paging, sorting and a letter jump bar.',
    accent: 'sage',
    leaves: [
      {
        name: 'Actors',
        icon: 'actors',
        blurb: 'The library’s actors, paged and sorted A–Z, Z–A, most titles or fewest titles.',
      },
      {
        name: 'Directors',
        icon: 'directors',
        blurb: 'The library’s directors, same paging, sorting and letter jump bar.',
      },
      {
        name: 'Writers',
        icon: 'writers',
        blurb: 'The library’s writers, same paging, sorting and letter jump bar.',
      },
    ],
  },
  {
    name: 'Discover',
    icon: 'discover',
    tagline: 'Quality-led picks and your own watch history.',
    accent: 'gold',
    leaves: [
      {
        name: 'Critics’ Picks',
        icon: 'critics-picks',
        blurb: 'Best critic scores. Movies libraries only — series rarely carry critic ratings.',
      },
      {
        name: 'Hidden Gems',
        icon: 'hidden-gems',
        blurb: 'Highest community-rated titles you have not watched yet.',
      },
      {
        name: 'Watch Again',
        icon: 'watch-again',
        blurb: 'Titles sorted by when you last played them.',
      },
    ],
    note: 'The multi-level Showcase (vault) hub is deferred; its vault icon ships in the icon set.',
  },
];

export const genreIcons: { label: string; icon: string }[] = [
  { label: 'Action', icon: 'genre-action' },
  { label: 'Adventure', icon: 'genre-adventure' },
  { label: 'Animation', icon: 'genre-animation' },
  { label: 'Comedy', icon: 'genre-comedy' },
  { label: 'Crime', icon: 'genre-crime' },
  { label: 'Documentary', icon: 'genre-documentary' },
  { label: 'Drama', icon: 'genre-drama' },
  { label: 'Family', icon: 'genre-family' },
  { label: 'Fantasy', icon: 'genre-fantasy' },
  { label: 'History', icon: 'genre-history' },
  { label: 'Horror', icon: 'genre-horror' },
  { label: 'Music', icon: 'genre-music' },
  { label: 'Mystery', icon: 'genre-mystery' },
  { label: 'Romance', icon: 'genre-romance' },
  { label: 'Sci-Fi', icon: 'genre-scifi' },
  { label: 'Thriller', icon: 'genre-thriller' },
  { label: 'War', icon: 'genre-war' },
  { label: 'Western', icon: 'genre-western' },
  { label: 'Other', icon: 'genre-other' },
];

export const decadeIcons: { label: string; icon: string }[] = [
  1910, 1920, 1930, 1940, 1950, 1960, 1970, 1980, 1990, 2000, 2010, 2020,
].map((year) => ({ label: `${year}s`, icon: `decade-${year}s` }));

export const ratingIcons: { label: string; icon: string }[] = [
  { label: 'Everyone', icon: 'rating-everyone' },
  { label: 'Guidance', icon: 'rating-guidance' },
  { label: 'Teen', icon: 'rating-teen' },
  { label: 'Mature', icon: 'rating-mature' },
  { label: 'Adult', icon: 'rating-adult' },
  { label: 'Special Adult', icon: 'rating-special-adult' },
  { label: 'Unrated', icon: 'rating-unrated' },
  { label: 'Pending', icon: 'rating-pending' },
];

export const tagTaxonomy = [
  { name: 'MOOD_TAGS', count: 510, label: 'Mood' },
  { name: 'STORY_THEME_TAGS', count: 1517, label: 'Story Themes' },
  { name: 'PLOT_ELEMENT_TAGS', count: 1749, label: 'Plot Elements' },
  { name: 'WORLD_TAGS', count: 1975, label: 'Worlds' },
  { name: 'STYLE_TAGS', count: 627, label: 'Styles' },
];

export interface Endpoint {
  method: string;
  path: string;
  note: string;
}

export const endpoints: Endpoint[] = [
  {
    method: 'GET',
    path: '/Discover/Trending/Movies',
    note: 'Trending movies owned locally, ranked, plus optional missing-title stubs.',
  },
  {
    method: 'GET',
    path: '/Discover/Trending/Shows',
    note: 'Trending shows owned locally.',
  },
  {
    method: 'GET',
    path: '/Discover/TopRated/Movies',
    note: 'All-time top-rated movies owned locally.',
  },
  {
    method: 'GET',
    path: '/Discover/TopRated/Shows',
    note: 'All-time top-rated shows owned locally.',
  },
  {
    method: 'GET',
    path: '/Discover/SourceLists',
    note: 'Stored snapshot source lists in full, with last-refresh time.',
  },
  {
    method: 'GET',
    path: '/Discover/Posters/{key}',
    note: 'Cached source poster image (anonymous, cached 24 h).',
  },
  {
    method: 'GET',
    path: '/Discover/Studios',
    note: 'Studios extracted from item metadata.',
  },
  {
    method: 'GET',
    path: '/Discover/StudioCounts',
    note: 'Studio name → item count (cached 24 h).',
  },
  {
    method: 'GET',
    path: '/Discover/Counts',
    note: 'Picker counts: type=genre | rating | tag | decade | year | studio | person | personitems.',
  },
  {
    method: 'GET',
    path: '/Discover/People',
    note: 'Paged, sorted People index: kind=Actor | Director | Writer, sort=az | za | most | fewest, nameStartsWith, includeLetters.',
  },
  {
    method: 'GET',
    path: '/Discover/Similar/{itemId}',
    note: 'Movies + shows recommendations blending TMDb signals with full-library cross-type scoring. Episodes and seasons anchor on their parent series.',
  },
  {
    method: 'GET',
    path: '/Discover/TileLayout',
    note: 'Deprecated; always returns an empty list (clients use a fixed order).',
  },
];

export const scheduledTasks = [
  {
    name: 'BM: Refresh TMDb discover lists',
    triggers: 'Startup; every 4 hours',
    note: 'Keeps the TMDb trending and top-rated lists warm.',
  },
  {
    name: 'BM: Refresh snapshot source lists',
    triggers: 'Startup; daily',
    note: 'Downloads and stores IMDb, Letterboxd and Rotten Tomatoes ranked lists.',
  },
  {
    name: 'BM: Refresh studio item counts',
    triggers: 'Startup; every 24 hours',
    note: 'Caches how many titles each studio has.',
  },
  {
    name: 'BM: Refresh browse mode counts',
    triggers: 'Startup; every 24 hours',
    note: 'Pre-computes picker item counts and the people index per library.',
  },
  {
    name: 'BM: Clean up cached source posters',
    triggers: 'Startup; daily',
    note: 'Deletes cached posters not served for two months.',
  },
];

export const faqItems: { q: string; body: string; code?: string }[] = [
  {
    q: 'The installer says “No tested Browse Modes release for Jellyfin X.Y”',
    body: 'There is no entry for your Jellyfin version in compat.json yet, so nothing was changed and you remain on stock Jellyfin. Wait for a tested release for that version, or stay on a Jellyfin version listed under Compatibility.',
  },
  {
    q: 'The tiles disappeared after a Jellyfin upgrade',
    body: 'An apt upgrade or reinstall replaces /usr/share/jellyfin/web, and a new Docker image has stock web files. Re-run the installer (or let automatic updates run); it checks the web file fingerprints and reinstalls the bundle even when the version marker is still present. Then hard-refresh the browser (Ctrl+Shift+R). For Docker, recreating the container also drops the copied bundle — the next auto-update run restores it once a tested release exists.',
  },
  {
    q: 'Checking the server through its API returns 401',
    body: 'On Jellyfin 12.3 the X-Emby-Token header is rejected. Send the token in the Authorization header instead:',
    code: 'curl -s -H \'Authorization: MediaBrowser Token="YOUR_API_KEY"\' http://localhost:8096/Plugins',
  },
  {
    q: 'Trending or Top Rated is empty or very short',
    body: 'Normal for a small library — it is the overlap between your collection and the ranked source. Make sure a TMDb API key is saved (only those modes need one), and remember the lists build on server startup and refresh every 4 hours, so give it a moment after a restart.',
  },
  {
    q: 'Will Trending show films I don’t own?',
    body: 'Ranked lists only return library items by default. The optional missing-title stubs (controlled by the plugin’s Show missing setting and cap) show wanted titles as “coming soon” cards; they are display-only and are never added to your Jellyfin library.',
  },
  {
    q: 'Do I need a TMDb account or API key?',
    body: 'Only for Trending and Top Rated (and the TMDb signal in Similar recommendations). The key is free from themoviedb.org/settings/api and goes in the plugin settings. Every other mode works without one.',
  },
  {
    q: 'Browse Modes does not appear on my Android TV',
    body: 'Check that you are using Jellyfinx TV (the old patched jellyfin-androidtv APK is superseded) and that the Browse Modes plugin is installed on your Jellyfin server. Jellyfinx TV works on stock servers, but without the plugin it hides the ranked sections and opens libraries as plain grids. Browse modes can be toggled per library in Jellyfinx TV’s Libraries settings.',
  },
  {
    q: 'Why is there no Most Watched tile?',
    body: 'It was dropped. Ranking by total plays across all users needed a new sort key inside the Jellyfin server’s closed ItemSortBy enum, which a plugin cannot add; keeping it would have meant forking the server. Keeping your server stock was the better trade.',
  },
  {
    q: 'Will this survive a Jellyfin update?',
    body: 'Partly. The plugin survives — it is a normal plugin. The web bundle does not: a Jellyfin package upgrade or new Docker image restores stock web files, so the installer or auto-update must re-apply the bundle once a tested release exists for the new version. Jellyfinx TV is unaffected by server updates and updates itself from its own release channel.',
  },
];

export interface CompatRelease {
  plugin: string;
  web: string;
  webSha256?: string;
}

export function loadCompat(): Record<string, CompatRelease> {
  const file = resolve(process.cwd(), '..', 'compat.json');
  const parsed = JSON.parse(readFileSync(file, 'utf8')) as {
    releases: Record<string, CompatRelease>;
  };
  return parsed.releases;
}
