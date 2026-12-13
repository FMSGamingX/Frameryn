# Comparing Frameryn, LarpCity and VODKA

FMS Gaming · FMSGaming · public Windows x64 project

No game captures exist for this release. The scripts automate process setup, timing, sample validation, resource collection and statistics. An operator must load and verify the same visible scene, return focus to the game, and exit normally at the end of each capture. There is no deterministic game replay.

## 1. Verify the offline path

Use PowerShell 7 in the portable or installed folder. In the source tree, use the repository root.

```powershell
.\Tools\Compare.ps1 -Mode Demo
```

This generates three identical synthetic inputs with rotating order, an unscored warm-up round and three scored rounds. Each sample has 1,200 intervals, 10 ms except every hundredth at 20 ms. Both tail rates must equal 50. The fixture names and the Demo column distinguish them from game runs. From source, `.\tests\Comparison.ps1` also tests planning, rotation and rejection of mismatched providers, repeated runners and missing driver confirmation.

## 2. Freeze the environment

- Use a single authorized game folder, one Windows login, the same GPU, driver, monitor, refresh rate, power mode, graphics options and background load. Pause downloads. Disable driver interpolation, Smooth Motion, overrides, third-party overlays, mods and external caps for all three executables. Keep VRR and VSync consistent. Record temperatures, clocks and any driver overrides separately.
- Use distinct, trusted x64 **runtime executables**, each with its matching `shader-replace` folder. The script targets compatible LARP command lines. Avoid launchers that spawn a child process. Establish that all runners honor the configuration and directory switches before using valuable saves. Use copies of runtime folders and offline disposable save data.
- Use a separate title folder containing `saves` or `storage` as the seed. Each capture session takes a local snapshot, then gives every run a fresh copy. Output directories contain private saves, logs, identifiers and file paths. Keep them outside repositories and public folders.
- Use an unchanged fixed-camera save first. Settle weather, traffic and time of day as far as possible. Repeat separately with a stable indoor scene, a reproducible fast drive through a streaming boundary, a camera zoom and a dense outdoor scene. Do not pool different routes or classify manual routes as deterministic.
- Default requests are Series S, 1920×1080, cap 240, no external upscaler, no generation, no Reflex, no mods, no performance overlay and even pacing off. A 240 ceiling can mask improvements. The title's built-in scaling may differ from the output size. Confirm actual render dimensions, lighting, RT, textures, dynamic scaling and HUD position against reference captures. A native FPS run means generation is disabled. A native-resolution claim also requires confirmed input dimensions.

**Check NVIDIA Series S output first.** The [upstream build guide](https://github.com/larpcity/larp/blob/b2014581845b1d369efa3954cb7ce09650dea17b/README.md) reports a possible black 3D scene on that path without an external provider. Discard a black or incomplete frame. For a separate experiment, add `Upscaler='dlss'` or `Upscaler='fsr'` to the options below. This requests native input scale and requires the same provider binary hashes beside all three runtimes. Verify each initialization and actual input size. Record provider runs separately.

## 3. Plan, then capture

Change only the example paths and scenario to match the experiment. Use full paths. The Frameryn executable is normally discovered automatically. Optional `-Frameryn` overrides it.

```powershell
$run = @{
    Game = 'D:\Games\AuthorizedBuild'
    Seed = 'D:\TestCopies\7952987A'
    LarpCity = 'D:\TestRuntimes\LarpCity\larp.exe'
    Vodka = 'D:\TestRuntimes\VODKA\larp.exe'
    Scenario = 'Slot 2, stationary camera, courtyard, daylight'
    Console = 'series-s'
    Resolution = '1920x1080'
    Rounds = 3
    Seconds = 120
    Warmup = 30
}
.\Tools\Compare.ps1 -Mode Plan @run
```

Plan checks file presence, nonempty key files, executable identities and shader folders. It records CPU, GPU, drivers, RAM, OS, scenario, flags and order in `plan.json`. Also validate the build with the launcher. Keep an independent hash manifest for large game archives if they could change. Preflight does not validate every game byte or certify a compatible fork.

Capture requires [PresentMon 2.6.1 x64](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1). The source bootstrap with `-WithPresentMon` stages it in `%LOCALAPPDATA%\FMSGaming\research`. For another location, supply `-PresentMon`. The script checks its SHA-256. Windows must allow the collector to use ETW. This development session received access denied. No permissions were changed.

```powershell
# Confirm generation is disabled in the driver before making this assertion.
.\Tools\Compare.ps1 -Mode Capture @run -DriverGenerationOff
```

If ETW access is denied, an authorized operator may add `-ElevateCollector` to request UAC for PresentMon alone. Keep the launcher, scripts and games at normal privilege. A UAC desktop switch can interrupt focus. Prefer a preauthorized tracing account and repeat any interrupted samples.

Round zero warms one private cache per runner. Each measured round rotates which runner goes first. Three measured rounds require **12 launches** including warm-up. Use six or more measured rounds for close differences. The runtime must reach a main window within 15 minutes. Once the scene and settings match, type `YES` and switch focus back to the game immediately. The warm-up precedes the timed capture. Keep the game running until the script asks for normal exit. An early exit or collector failure invalidates the session. An unresponsive process may require manual closure. Keep failed session folders for diagnosis.

## 4. Read the evidence

Results default to `%LOCALAPPDATA%\FMSGaming\FrameTests`. Use `-Output` for a different directory.

| Output | Meaning and limits |
| --- | --- |
| `plan.json`, `seed-sha256.txt` | Experiment inputs, executable, manifest, graphics database and seed digests. The seed listing is written in Capture mode. |
| `present.csv` | [PresentMon output](https://github.com/GameTechDev/PresentMon/blob/main/README-ConsoleApplication.md). `MsBetweenPresents` measures app submission spacing. A single process and swap chain are required. Recognized generated frame types fail validation. Unclassified events still require manual driver confirmation. Dropped presents may differ from what the display showed. |
| `resources.csv` | Process CPU time normalized to logical processors, process working set, busiest GPU engine and process dedicated GPU allocation. The first CPU interval is empty. Missing GPU counters remain blank. These are sampled estimates. Dedicated allocation can differ from resident VRAM. |
| `session.json` | Exit status, elapsed time to first window, operator confirmation time and lifetime. Operator time includes manual delay. Use matching log markers for load-to-play timing. |
| `stdout.log`, `stderr.log`, `startup-*.txt` | Runtime logs and best-effort startup reports. Confirm a given fork emits comparable milestones before comparing shader or pipeline times. |
| `metrics.json`, `runs.csv`, `medians.csv` | Measured intervals, per-run rates and summary medians. Keep individual runs and spread. A blank input latency requires an independent measurement. |

The script rejects scored runs under 1,000 intervals, multiple chains, unrelated PIDs, nonpositive or nonfinite durations and elapsed intervals more than 5% from target. A missing first baseline interval is skipped. Examine stale frames, focus loss, pause menus, missing event warnings and unusual display intervals in the raw data. A passed script alone cannot establish rendering parity.

- Average FPS is 1,000 divided by the arithmetic mean interval in milliseconds.
- The 1% low is 1,000 divided by the mean of the slowest `ceil(n/100)` intervals. The 0.1% low uses `ceil(n/1000)`. The launcher withholds each below 100 and 1,000 samples respectively.
- P99 and P99.9 use nearest rank on ascending intervals. Also inspect population standard deviation, worst interval and counts above 50 ms. Lower interval metrics and higher low rates indicate smoother timing.
- `MsAllInputToPhotonLatency` is summarized as a median of positive samples if available. It depends on valid input and display event coverage. Check the count. This measure cannot independently establish full peripheral-to-pixel latency.
- Frameryn's optional title trace counts title intervals and cumulative presents separately. It can include startup or menus. Presentation rate can include generated output and miss driver interpolation. Never multiply native FPS by a selected ratio to report observed generation.

Compare paired rounds by scene, including a median and range for the 1% low. Inspect 0.1% lows and frame times before averages. Repeat marginal results on a different day. Record failures and time to failure separately. Reject a regression in image correctness, latency or stability even if the average rises. Keep cold startup, warm runs and long-session data in separate tables.

## 5. Isolate shader translation

Point this at the same read-only, authorized shader collection for every runner. Select a fresh output directory outside the input tree.

```powershell
.\Tools\Translate.ps1 -InputPath 'D:\TestCopies\Shaders' -Frameryn '.\Runtime\larp.exe' -LarpCity $run.LarpCity -Vodka $run.Vodka -Jobs 8 -Rounds 3
```

Use `.\out\App\Runtime\larp.exe` in the source tree. Optional `-Pipelines` requests pipeline work. The script rotates runners using fresh caches and separate data folders for forced wave-32 and wave-64 settings. These translation flags simulate host choices. They cannot establish cross-vendor hardware compatibility. Wall time includes startup, enumeration, translation and log output. Empty inputs, mismatched totals, duplicate executables or incomplete translation invalidate the result. Keep this test separate from in-session shader hitches and driver compilation.
