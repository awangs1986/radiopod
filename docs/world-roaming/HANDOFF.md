# radioPod 2.0 preview — P0/P1 + World Roaming

## Product boundary
Keep the existing WinForms/GDI+ drawing, three cases, click-wheel, portable distribution, bilingual UI, station artwork and no sign-in. No browser framework, account system, telemetry or music downloads have been added. The executable in the original `dist/radioPod-Windows.zip` is the previous stable build, not this source preview.

## P0
- **Native playback first:** an `IRadioBackend` seam uses Windows 10/11 `Windows.Media.Playback.MediaPlayer` via the .NET Framework WinRT projection; optional portable mpv provides a genuinely independent decoder and broad stream compatibility, and legacy WMP ActiveX remains a final compatibility fallback. To provide mpv, obtain a reputable Windows build from [mpv installation](https://mpv.io/installation/) and place `mpv.exe` alongside radioPod or in the `mpv` subfolder (`mpv/mpv.exe`). It is not bundled. No SDK is needed to compile the late-bound native adapter. A Windows runtime check is required to confirm WinRT activation/loopback behavior before removing WMP support.
- **Recovery:** bounded retries, same-station alternative streams, explicit relay/direct fallback and backend fallback; approximately 9 seconds per stalled attempt, 90-second tuning-cycle cap, maximum 4 associated stream URLs and two rounds. Recovered playback for 30 seconds resets the retry budget. Stop and user switching cancel the previous backend and relay. No unrelated station hopping.
- **Directory:** a manual right-click refresh and optional weekly check on startup use Radio Browser HTTPS mirrors. First fetch is a paged full snapshot; subsequent fetches merge recent changes with overlap; a periodic full fetch is required at least every 14 days, or sooner if the change window did not reach the preceding refresh. Updates are atomic and apply on restart, preserving the live queue/index. No directory fetch is needed for first startup. The existing embedded snapshot remains the fallback.
- **Identity:** stable Radio Browser UUIDs, exact URL aliases and conservative same-country/name/homepage grouping; fallback candidates only within these groups. Legacy embedded rows are migrated by exact URL on refresh; where a station changed URL before the first successful refresh the original address may remain unmatched. It is never guessed by name alone. Grouping is conservative and may leave some redundant listings. Catalog health is API metadata, not a local guarantee of reachability.
- **Performance:** original compact compressed snapshot is retained; runtime station records and indexes add memory (Windows process measurement pending). No continuously animated UI was added. Directory network operations run in a worker thread.

## P1
- Last tuned station, volume, window size, graphite, topmost and window location persist. Startup restores the last station stopped, to avoid surprising autoplay. Global media keys are opt-in and refuse partial registration if another app owns them.
- Recent stations, most-played stations (successful tunes, not duration), and broadcaster-reported titles are local, bounded histories. Ctrl+C on Now Playing and click a history row copy the title. The history is not audio recording or recognition.
- Tray controls for next/previous, stop/resume, copy, roaming and refresh; current click-wheel interactions stay intact.
- Add a custom HTTP(S) station in My Stations. An already-listed exact URL tunes the existing record; arbitrary non-HTTP URL and embedded credentials are rejected. Playback depends on the installed backend.
- Persistence files: existing `library.tsv`, `language.txt`, `covers`; new `session.tsv`, `history.json`, `catalog-v2.gz`, `custom-stations.gz` under LocalAppData/radioPod.

## World Roaming
Top-level menu and tray shortcut. Routes: country-balanced random world radio, Tokyo (explicitly labeled Japan if no city match), NYC jazz (explicitly labeled US jazz if no city match), European classical, 90s-labeled radio, late-night chill, game/film music, and stations in a selection of countries whose representative local civil time is 22:00–04:59. The time zones use Windows' timezone database including DST; exact city/genre is based on available broadcaster metadata, not a universal location or playlist guarantee. Each route shows up to 120 randomly sampled, non-repeated station entries; normal wheel navigation and favorites apply.

## Genre fallback covers
56 original 512×512 SVG sleeves, 27 named genres plus unclassified; 192×192 offline JPEG derivatives in a ~612 KiB embedded bundle. The playing page still prefers real album art, then selects genre and a stable colorway per station, then falls back to the old procedural station cover if a resource is unavailable. Browsing covers remain unchanged. Source artwork and reproducible generator are in `artwork/`.

## Verification
- `build.cmd` builds a portable app with the installed Framework compiler. `checks/check.cmd` runs ICY byte-preservation and metadata tests, catalog refresh fixtures, old URL/UUID migration, dedup/backup grouping, bounded retry, mpv metadata event parsing, and roaming category checks. It does not connect to live stations unless `online` is passed explicitly.
- `dotnet run --project checks/portable/Portable.csproj -c Release` repeats independent CPU-only checks with a test-only JSON adapter on .NET 8. It is not an actual .NET Framework runtime test.
- Linux build: actual .NET Framework 4.8 reference assemblies, Roslyn C# 5 language mode, both x64 application and test runner successfully compiled.
- Windows first run: `build.cmd`; run `checks\check.cmd` and `python checks/offline_audio.py --backend native`. The offline script serves a generated diagnostic tone from localhost, runs the app muted and in an isolated temporary profile, requires actual playing state and reports the backend. Run with `--backend wmp`, and `--backend mpv` if installed, to verify explicit engines independently.
- Remaining Windows acceptance: native activation without WMP installed/enabled; direct and ICY relay compatibility for MP3/AAC/AAC+/HLS, mute and volume, dropout and quick switch, system media keys while minimized/hidden, cold startup and private working set, two launches preserving last station/skin/position, refresh against a real Radio Browser mirror and restart, custom URL, bilingual menu switching and all three skins. Confirm the user's existing library survives migration. Existing `--smoke` uses live broadcast examples and is not part of the offline result.
- The Linux run does not certify Windows playback, UI, global shortcuts, or live directory availability. No Windows runtime has been run. Keep the existing distribution and do not replace it with an unvalidated preview release.

References: [Radio Browser API](https://docs.radio-browser.info/), [Windows MediaPlayer](https://learn.microsoft.com/en-us/windows/apps/develop/media-playback/play-audio-and-video-with-mediaplayer), [mpv JSON IPC](https://mpv.io/manual/stable/#json-ipc).

## iPod-style power-off
The original iPod classic [user guide](https://cdsassets.apple.com/live/6GJYWVAV/user/ma630_ipod_classic_120gb_en.pdf#page=6) describes turning off the device with Play/Pause. radioPod adapts this into a desktop Quit command: only the LCD fades (420 ms), briefly rests in an unlit glass state (180 ms minimum), then closes the application. This timing is an original approximation, not a measurement of Apple hardware.

- Quit is the last item in both the case and tray right-click menus, localized in Chinese and English. Tray quit reveals the player to display the animation.
- The Click Wheel and shell stay lit/unchanged; no new window or CRT scan-line effect. Applies to all three cases and DPI settings.
- During the transition, retry timers and media keys stop, audio is muted on a best-effort basis, and new inputs/artwork are ignored. Normal FormClosing persists settings/history and disposes playback, relay, tray, artwork and timers. System shutdown and diagnostic closes bypass the animation.
- Windows acceptance: try Quit from Home, Now Playing, and while reconnecting in each case, with English and Chinese menus; try tray Quit, rapid repeated clicks, and Alt+F4. Confirm that the LCD darkens before the shell disappears, the process/tray icon/audio stop, and launch restores the previous volume and station selection without autoplay.
