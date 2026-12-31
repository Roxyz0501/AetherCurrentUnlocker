# 1.0.2.0 validation

- The Release build succeeded with zero warnings and errors. The localization tests cover
  command tokens, both full input strings, all seven languages, fallback, root-only and
  empty lists. Existing progress, routing and configuration migration tests passed.
- The three shared UI files match the workspace templates byte for byte.
- A local headless ImGui check loaded the Release DLL, drew the five shared tabs and
  clicked each tab. The order was Config, Commands, Information, Language settings, Support.
  The Commands tab stayed selected across seven language changes. It displayed two rows
  with separate command and subcommand columns. An in-memory clipboard callback captured
  exactly `/acnav` and `/acnav stop` in all seven languages (14 button clicks).
- The build script checked the three ZIP entries and compared the version, both listing
  strings, repository and icon URLs against the source and distribution metadata.
- No live game client, system clipboard or in-game font rendering was exercised.

# 1.0.1.1 validation — 2026-12-12

Run the Release localization test executable with DOTNET_TieredCompilation=0. SDK 10.0.401 on Windows.
Each synthetic benchmark warms up for 500 operations. Times are medians of five batches of
2,000 operations (100,000 for hidden/idle). Allocation is per-thread managed bytes per operation
in the final batch. The old calculations are reproduced in PerformanceChecks.cs. The new calculations
use the plugin's TerritoryReadout and TravelDistances. These timings exclude ImGui rendering, native
game calls, sheet retrieval and pathfinding, so they cannot predict in-game FPS.

| Work per operation | Before | After |
| --- | --- | --- |
| Progress flags, 29 areas, 152 fields and 116 quests, all details open | 804 reads, 3.122 µs, 2,048 B | 268 reads, 0.700 µs, 0 B |
| 14 target scores, 3 destinations, simulated scan by copying the list | 14 scans, 6.866 µs, 23,632 B | 1 scan, 0.118 µs, 80 B |

- Closed window Draw plus idle Tick returned without services and allocated 0 B. Both early returns were already present. Hidden automation still runs.
- Fifteen changing flag sets matched. All 1,536 score and candidate order comparisons plus ties passed, including empty and duplicate candidates, different subindices and swimming. Departure paths still use a fresh scan.
- Shared template and copied file hashes matched the pre-change baseline. Embedded shared tabs were unchanged. No settings, history, timers, event handlers or persistence paths changed. The benchmark writes no settings or history.
- Seven-language checks (134 literals and 40 formats), clean Release and locked restore passed with zero warnings and errors. ZIP contains only the DLL, deps.json and manifest. DLL and manifest report 1.0.1.1, API 15. Public repository and PNG icon returned HTTP 200.
- Live rendering, map textures, actual flag reads, navigation, installation and game performance remain unverified.
- ZIP SHA256: E6EB08F808A00B61148291E80DDD5446346433B74E9653AC5C3806A726A888EF.

# 1.0.1.0 validation — 2026-11-23

- Seven-language resolver, migration and placeholders passed; 134 literals and 40 format keys covered.
- Release build: zero warnings and errors. ZIP contains only DLL, deps.json and plugin manifest.
- Shared Information and trailing-tab sources match the canonical templates.
- Existing status tab and settings retained. Four dependency definitions include indirect Questionable requirements.
- Real-game rendering and installer click actions have not been exercised.
- ZIP SHA256: 9791FAF8D5055FC205C66443CECA2F142A93DDBE2C31E67E380A2447ADC4CC32.
