# Validation roadmap

FMS Gaming · FMSGaming · 0.1.0 preview · 12 December 2026

## Completed locally

- Preserved the upstream snapshot before editing and reviewed three source trees, release histories and issue reports.
- Built a Windows x64 runtime and launcher. Changed the deferred queue and relay path. Added an opt-in title interval trace. Retained shader precision, queue ordering and driver-specific cache behavior.
- Added six profile choices including Custom, device checks, file checks, multiple runtime and game registrations, settings rollback, save management, cache archiving, diagnostics, local installation verification, portable storage and a per-user installer.
- Ran the release tests, CPU microbenchmarks, DXIL checks, selected hardware tests, mock title and save tests, rendering checks, package extraction and isolated install test. See [the results and open failures](Performance.md).
- Added the three-runner comparison and translation tools. Offline fixture checks cover rotation, provider mismatch, duplicated executables, driver confirmation and known tail rates.

## First game session

| Priority | Check | Accept only when |
| --- | --- | --- |
| 1 | Record title, manifest, runner and driver identities. Run with backed-up disposable data. | The title boots, loads a save, accepts input, produces audio and returns to desktop normally. |
| 2 | Compare Series S and Series X, with special attention to NVIDIA Series S without provider files. | No black image, missing geometry, broken menu or cutscene, stale reflections, corrupt HUD, exposure error or new device removal. |
| 3 | Save, quit, restore and restart. Repeat with copied LarpCity and VODKA saves. | The restored slot and expected progress are consistent across a restart and original files remain untouched. |
| 4 | Record a title trace and an independent capture with interpolation disabled. | Interval counts and duration agree after aligning the same window. No gaps or collector loss. |
| 5 | Run the [comparison protocol](Benchmark.md) with at least three scored rounds per scene. | Render configuration and visible work match. Retain all samples including failures. Separate cap-limited results. |
| 6 | Compare cold launches, warmed launches, translation and pipeline creation. | Logs show equivalent work. Record untranslatable programs, peak memory, compilation hitches and time to the same milestone. |
| 7 | Run a two-hour traversal loop and repeat launch, resize, suspend and resume cycles. | Track crashes, visual damage, CPU/GPU load, working set, dedicated allocations and budget pressure. Investigate sustained growth across repeated equivalent scenes. |

## Remaining dependencies and decisions

- The host lacks a working D3D12 debug interface for the optional null-descriptor check. Re-run with a matching Windows Graphics Tools installation. Preserve the failing result. Live ETW collection also needs tracing permission.
- Exercise AMD discrete, Intel Arc, older NVIDIA, hybrid and low-memory machines, different DPI scales, HDR, refresh rates, ultrawide modes and controller types. The current probe uses the primary display mode and a high-performance adapter preference. Confirm actual device selection in the runtime.
- Validate vendor files and driver support independently for Super Resolution, DLSS generation and multi-generation, Reflex, FSR upscaling and generation, and MVFG. Compare fast movement, disocclusion, particles, text, latency and pacing. Test Smooth Motion only in its own driver-controlled experiment. Avoid stacking interpolation paths.
- XeSS, ray reconstruction and dynamic resolution have no supported launcher controls in this build. Review the integration contracts and licensing first. Verify motion vectors, jitter, depth, exposure and history reset before adding a provider. Dynamic resolution also requires resize-safe lifetime management and a stable frame budget.
- Collect real relay queue depths, lock time, shader misses, GPU bubbles, descriptor retirement, allocation growth and ray-tracing pass durations. Prioritize changes according to measured slow frames. Compare queue changes independently and revert any that produce correctness or stability regressions. Avoid PGO training until representative traces exist.
- Resolve remaining lint warnings by subsystem. Test a second clean machine, an actual upgrade and uninstall with preserved user data, keyboard and screen-reader use, full-path provider installation and the MSVC toolchain.
- Updates use local trusted versions and manual rollback. A signed automatic update channel requires a publishing decision, trusted signing material and a recovery plan. Packages remain unsigned and private.

## Release decision

Promote a performance claim only after repeatable paired results across comparable scenes and hardware. Report 1% and 0.1% lows, P99 and P99.9 intervals, native average, image parity, failure rates, loading and input observations together. A higher displayed rate from generation cannot establish a native rendering improvement.
