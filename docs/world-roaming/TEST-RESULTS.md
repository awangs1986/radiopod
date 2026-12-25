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
