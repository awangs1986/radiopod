# Preview verification report (Dec 25, 2026)

| Check | Result |
| --- | --- |
| Application compilation | PASS — Roslyn C# 5 against Microsoft .NET Framework 4.8 reference assemblies, x64 PE executable |
| Windows test-runner compilation | PASS — same Framework references, C# 5 |
| Portable logic run (.NET 8, test-only JSON adapter) | PASS — 34 assertions, plus ICY audio-preservation and metadata checks |
| Embedded directory integrity | PASS — 63,029 rows, valid HTTP(S) URL and six fields per row; indexing completed in 786 ms in the portable harness (not a Windows startup benchmark) |
| Radio Browser metadata endpoints | PASS — two-row live requests to the documented search (URL ordering & offset) and lastchange endpoints, both supplied UUID, URL, codec, language, homepage and health/time fields |
| Python offline diagnostic script | Syntax check passed |
| Windows MediaPlayer / WMP / mpv actual audio, UI, persistence & keyboard | NOT RUN — Linux cloud has no Windows/WinRT or Wine. Run the offline check on Windows first. |
| Live full directory refresh | NOT RUN — full and incremental merge, periodic full refresh, changed URL mapping and atomic failure behavior exercised against fixtures only. |
| Production distribution ZIP | Unchanged; do not release preview before Windows acceptance |

The tests did not fetch or play live music. The two API calls retrieved station directory metadata only. The portable suite uses a JSON adapter for test purposes; the actual Framework serializer compiled but has not been executed in this environment.

Reproduce:
- Windows: `build.cmd`, `checks\check.cmd`, `python checks/offline_audio.py --backend native`
- CPU-only logic: `dotnet run --project checks/portable/Portable.csproj -c Release`

## Original SVG fallback sleeve follow-up
- 56 source SVG files are valid XML with a 512×512 viewBox, and 56 JPEG derivatives decode at 192×192; all entries in the compressed bundle exactly match the rendered JPEGs.
- All 28 embedded catalog genre keys (27 named + unclassified) map to the correct two colorways. The portable suite now passes 65 assertions plus the ICY checks.
- Windows application and test runner cross-compiled again against .NET Framework 4.8/C# 5 with the embedded cover resource.
- Actual Windows rendering and replacement of a fallback by downloaded album art remain untested on Windows. Artwork priority is explicit in `DrawFront`: real art first, genre sleeve second, prior station art if the resource fails.

## LCD power-off follow-up
- The application and Windows test runner compiled successfully as x64 PE executables with Roslyn C# 5 and Microsoft .NET Framework 4.8 reference assemblies.
- Portable logic suite: **72 assertions passed**, including 7 new assertions for fade bounds, monotonic progression, fully dark frame, delayed ticks and minimum dark-frame hold, plus the existing ICY checks.
- The WinForms animation, tray quit and actual process/audio shutdown on Windows are **NOT RUN**; the Windows acceptance checklist is in HANDOFF.md. The 420+180 ms timing is intentional and not a measured reproduction of the original iPod firmware.
- The original stable binary ZIP remains unchanged; this build is a separate preview.

## Single-executable preview distribution (Dec 26, 2026)

- The prior cross-compiled LCD-power-off preview executable was extracted, **not recompiled**. The entire application `src/` tree, previous build command and the five input resources were identical to main e0ab9d6 before the packaging-only update. There are no new application code changes.
- PE inspection: x64 Windows GUI managed assembly, 3,059,712 bytes. All five managed resources are byte-identical to the current inputs, including the 63,029-address station snapshot and the 56 fallback-cover bundle.
- SHA-256: `7b07188b7d2e683f11e99ca6460961c88c4814001f57414fc57c2f2f9bebeedc`.
- The single-EXE ZIP contains exactly `radioPod.exe`. `checks/verify_single_exe.py` verifies resources and packaging without executing the EXE; negative controls check a changed payload and unexpected ZIP sidecar.
- The build command explicitly sets x64 and manifest resource names for future reproducibility. Rebuilding with the Windows compiler and launching from an otherwise empty directory on Windows are **NOT RUN** here. Existing Windows runtime and OS media dependencies remain; optional mpv is not bundled.
- Previous stable `dist/radioPod-Windows.zip` unchanged.
