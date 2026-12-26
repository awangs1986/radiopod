# radioPod — Retro Internet Radio Player for Windows

<p align="center"><strong>The whole world on a click wheel.</strong><br>A little desktop radio from the golden age of the 2000s.<br>一台从千禧年音乐黄金年代寄来的桌面电台。</p>

**radioPod** is a lightweight, portable **internet radio player for Windows 10/11**, inspired by classic iPod, iPod mini and iPod nano designs. Discover live online radio from around the world with a nostalgic click wheel, a compact desktop interface, live song information and album art. The player requires no music-service login and has no embedded web browser.

[**Single-EXE 2.0 preview**](dist/radioPod-2.0-single-exe-preview.zip) · [Previous stable build](dist/radioPod-Windows.zip) · [简体中文](README.zh-CN.md) · [Quick start](#side-b--your-first-three-minutes) · [Controls](#the-click-wheel)

<p align="center">
  <img src="docs/ipod.png" width="256" alt="radioPod in the full-size silver case">
  <img src="docs/dark.png" width="190" alt="Graphite mini with the English menu">
  <img src="docs/nanoplay.png" width="142" alt="A slim nano tuned to Groove Salad">
</p>

<p align="center"><strong>63,029 stream addresses · 233 countries &amp; regions · 149 languages · 3 retro player designs</strong><br><sub>Built-in Radio Browser directory snapshot, December 16, 2026. Stream addresses are not unique stations; availability varies.</sub></p>

## 2.0 source preview

The 2.0 source preview adds native Windows MediaPlayer playback (with optional mpv and legacy WMP fallbacks), bounded reconnect, UUID-aware refresh, persistent player settings, listening history, custom stations, tray/media keys, and **World Roaming**. The preview also includes 56 original genre-specific fallback album sleeves (28 categories, two colorways each). Try Tokyo Radio, New York Jazz, European Classical, 90s Hits or Night Around the World. See the [implementation and acceptance guide](docs/world-roaming/HANDOFF.md).

**[Download the single-EXE preview](dist/radioPod-2.0-single-exe-preview.zip).** Extract the archive and run the only file, `radioPod.exe`. All built-in stations, country/language indexes, localized labels, 56 fallback covers and the third-party notice are embedded. The three classic cases are drawn in code. No data folder, browser, companion DLL or bundled decoder is necessary for native playback. Windows 10/11 x64 with .NET Framework 4.8 and its media components is still required; optional user-provided mpv is not part of the single-file distribution. User settings, favorites and downloaded cache are mutable data stored in `%LOCALAPPDATA%\radioPod`, not resources next to the EXE.

This is a source-preview distribution, not a replacement for the previous stable ZIP. Windows playback and visual acceptance remain pending.

## Original genre sleeves

[Browse all 28 genre designs](artwork/fallback-covers/README.md). Each has two editable SVG colorways, bundled as small JPEG thumbnails for the native WinForms player. No extra runtime dependency or cover server is needed.

## Why radioPod?

| Feature | What you get |
| --- | --- |
| 🌍 Global internet radio | Discover online broadcasts by country, language, genre or station name. The built-in directory can be browsed offline. |
| 🎛️ Retro click-wheel player | Three switchable iPod-inspired cases: classic, mini and nano, with mouse and keyboard controls. |
| 🎵 Live now-playing information | Song titles, artists and album artwork when metadata and artwork are available; original genre sleeves during playback when artwork is missing; generated station covers in browsing lists. |
| 🔀 Radio discovery | Search, shuffle, favorites and editable genre tags. Find something new without choosing a playlist. |
| 📌 Desktop companion | Keep the player always on top, or hide it to the Windows system tray while listening. |
| 💾 Portable, native Windows app | Extract and launch; no installation package or embedded browser. Native C# WinForms UI; .NET Framework 4.8. The previous stable ZIP uses Windows Media Player Legacy. |
| 🌐 Bilingual interface | English and Simplified Chinese, switchable while playing. |

### Side A · 2004, the last bus home

There’s a spindle of blank CDs on the desk. Someone has written *For the ride home* on the top one in blue marker. A pair of white earphones is slowly tying itself into a knot in your coat pocket.

At 11:47 the DJ plays something you’ve never heard. You catch the bass line, half the chorus, and the last two syllables of the singer’s name. The next night, you tune in early.

**radioPod** is a present-day Windows player built around that small ritual. Turn the wheel, pick a city’s late shift or somebody else’s Sunday morning, and come in halfway through a song. Each station lives on the dial as an album. Its sleeve is drawn locally from the stream address, so a familiar sunset or a row of mint-green waves can lead you back to a station whose name you forgot.

### Side B · Your first three minutes

1. Download the [portable Windows build](dist/radioPod-Windows.zip), extract it and open **radioPod.exe**. The unsigned build targets Windows 10/11 x64 with .NET Framework 4.8 and Windows Media Player Legacy.
2. Open **Search**, type **Groove Salad**, then choose an MP3 stream. Or open **Shuffle** for a new list of stations. Hover over a shortened name to read it in full.
3. Press **F** when you hear something worth finding again. Right-click the case and choose **Hide to tray** to keep listening. A click on the tiny player in the notification area brings it back. Choose **Quit** at the bottom of either right-click menu to dim the LCD, briefly show dark glass, and exit completely (Alt+F4 does the same).

<p align="center">
  <img src="docs/styles.png" width="200" alt="Browse by genre">
  <img src="docs/find.png" width="200" alt="Search for Groove Salad">
  <img src="docs/playing.png" width="200" alt="Live artist, title and cover">
</p>

**English is the first-run language.** Right-click the case or tray icon and choose **简体中文** or **English**. The interface changes while the station keeps playing. Your choice survives a restart. Broadcasters keep their original station names.

### The name of that song

When the station sends a track title, the display follows the music. Hover over the screen to see the full broadcast text, station, genre and stream format. You can try **Radio Paradise Main Mix 128k MP3** or **SomaFM Groove Salad**.

<p align="center">
  <img src="docs/playing.png" width="214" alt="Pulp, Spike Island, with artwork from Radio Paradise">
  <img src="docs/fallback.png" width="160" alt="Klangstein, Oxident, with the original Groove Salad station sleeve">
  <img src="docs/second.png" width="160" alt="Oxident after the album artwork arrives">
</p>

- For MP3 and AAC, a temporary loopback relay reads ICY metadata from the audio connection and forwards audio to Windows Media Player. If that path fails, radioPod tries direct playback. The station controls the information and timing, so it may be delayed, incomplete or missing.
- For a new track, radioPod checks its cache and recognizes Radio Paradise cover links. Otherwise it can send the reported artist and title to [MusicBrainz](https://musicbrainz.org/) and fetch artwork by release ID from the [Cover Art Archive](https://coverartarchive.org/). Different releases may have different sleeves. Artwork belongs to its respective owners.
- Up to 64 small JPEGs are stored in `%LOCALAPPDATA%\radioPod\covers`. The generated station sleeve stays in the browser; Now Playing uses an original locally embedded genre sleeve whenever album art is unavailable. No microphone or audio recognition service is involved.

### Where is the music coming from?

Open **Countries** to browse by the station’s listed country or region, or **Languages** to follow a language across borders. These menus are independent of the interface language. Scroll down the home menu to reach Search and Favorites.

<p align="center">
  <img src="docs/countries.png" width="200" alt="Browse by country or region">
  <img src="docs/languages.png" width="200" alt="Browse by broadcast language">
</p>

The directory lists **233 countries and regions** and **149 languages**. Larger groups come first. The number below the artwork counts streams in the highlighted group. A multilingual station can appear in several lists. Missing or unrecognized metadata goes under **Unknown** at the end. The language comes from station metadata and may vary by programme.

### The click wheel

| To… | On the player | Keyboard |
| --- | --- | --- |
| Browse | Drag around the wheel, scroll or click a row | ↑ ↓, Page Up / Page Down |
| Select | Center button or screen row | Enter or → |
| Go back | MENU or the top-left arrow | Esc, or ← in a list |
| Change station | Left or right wheel button | ← → while listening |
| Change volume | Turn the wheel or click the volume bar | ↑ ↓ while listening |
| Stop or reconnect | Bottom wheel button | Space, or Enter on Now Playing |
| Save a station or edit its genre | Click the star or genre | F or G on Now Playing |

Live radio resumes at the current broadcast. In Search, the arrow keys ← →, Space and Backspace edit the query. Use ↑ ↓ to pick a result and Enter to listen.

### Three cases, one library

Right-click to switch cases mid-song. **iPod** has the widest display, **iPod mini** has rounded aluminum sides, and **iPod nano** is the first-run default. The latter two draw on the [second-generation mini and first-generation nano](https://support.apple.com/en-us/103823). The color display and artwork are radioPod’s own interpretation.

Drag the case to move it, or use Shift-drag or the middle mouse button. **Graphite** darkens the case. **Always on top** keeps it above ordinary windows. In the source preview, these appearance choices and the last selected station persist; the player does not autoplay on launch.

### Liner notes

- **Directory** — The December 16, 2026 [Radio Browser](https://www.radio-browser.info/) snapshot contains **63,029 distinct stream addresses**. Multiple bitrates can represent one station. Of those entries, 32,708 have a suggested category and 30,321 are unclassified. Press G to correct a genre locally.
- **Connections** — Browsing and generated station sleeves work offline. Tuning in connects to the broadcaster, sometimes over unencrypted HTTP. Streams can go offline, be region-limited or require a different decoder. Try another bitrate or an MP3 stream. Programming belongs to the broadcasters.
- **Storage** — Language and library live in `%LOCALAPPDATA%\radioPod\language.txt` and `library.tsv`. When no new library exists, radioPod reads the earlier DialPod library. Your first edit saves a copy in the new folder.
- **Under the hood** — C# WinForms, GDI+ and the Windows media component. No embedded browser or continuous animation loop. The wheel math is adapted from [iPod.js](https://github.com/tvillarete/ipod-classic-js/tree/master/app/components/ClickWheel) by Tanner Villarete under its [MIT license](LICENSE.ipod-js). This is an independent project, unaffiliated with Apple.

### Build and refresh

Run `build.cmd` in the repository root on Windows x64. The updated source can refresh its directory from the right-click menu, without rebuilding; the downloaded directory is applied on restart. It uses the x64 .NET Framework compiler and embeds all five application resources. Run `python checks/verify_single_exe.py radioPod.exe --package dist/radioPod-2.0-single-exe-preview.zip` to verify resource bytes and create a ZIP with exactly one executable. Run `radioPod.exe --smoke` in a writable test folder for a muted playback and UI check. It saves screenshots, a temporary profile and `report.txt` there, then closes after about one minute.

To refresh the directory, save a [Radio Browser API](https://docs.radio-browser.info/) response from `/json/stations/search?hidebroken=true&order=clickcount&reverse=true&limit=90000` as `stations.json`. Run `python catalog.py stations.json` with Python 3, then rebuild. The importer keeps non-HLS MP3, AAC, AAC+ and WMA streams and deduplicates resolved URLs.

The catalog tool also runs `browse.py` to build the matching country and language index. Keep both archives together. To rebuild the index alone with the same source export, run `python browse.py stations.json`. Bilingual labels in `locales.tsv` are based on Intl.DisplayNames with additional translations.

Run `checks\check.cmd` for offline ICY parsing, track changes and audio integrity checks. Add `online` to check a live artwork lookup.
