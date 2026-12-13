# Frameryn

**FMS Gaming · [@FMSGamingX](https://github.com/FMSGamingX) · Windows x64 · 0.1.0 preview · GPL-3.0-or-later**

Frameryn pairs a native Windows launcher with a source-built LARP compatibility runtime. Its first performance changes target CPU time spent releasing deferred GPU submissions and inspecting pending fences. The launcher keeps profiles, saves, frame captures and runtime versions together without a browser engine or a background service.

The launcher and runtime have been compiled and tested without a game. There are no gameplay results, graphics parity claims or rankings against other forks. The synthetic timings in [Performance](docs/Performance.md) measure two CPU operations.

![Frameryn home screen](assets/Home.png)

## Start here

1. Use the per-user setup program, or extract the complete portable ZIP into a writable directory. Avoid extracting different releases on top of one another. Run `Frameryn.exe`.
2. Review **Hardware** and **Profiles**. On the development machine the starting point is Balanced, Series S, 1920×1080, a 60 FPS cap and frame generation off. The cap sets a target. NVIDIA users should check [the Series S image warning](docs/Components.md) before benchmarking.
3. When you have an authorized compatible Xbox Series installation, select **Add game** and locate `game_scarlett_master.exe`. The launcher checks an x64 PE header, the matching title manifest, key archives and graphics database. Under **Builds & runtimes**, inspect its ID. Validation does not certify a complete or compatible build.
4. Use **Save manager** to import a copy of existing saves if desired. Keep original folders. Review **Diagnostics** before the first launch. F9 switches the runtime overlay and F10 opens the upstream settings menu.
5. For frame analysis, turn on **Performance → Record title frames**. Exit normally, open **Benchmarks** and analyze the CSV. To compare other runtimes, follow [Benchmark](docs/Benchmark.md).

No game content, third-party launchers, patched vendor libraries or vendor graphics SDK binaries ship here. Use only trusted runtimes and your own authorized data. This project has no affiliation with the game's developer or publisher. Release packages are unsigned. The checksums detect changed bytes against a trusted copy of the manifest.

## What is included

- Rust compatibility runtime based on [LarpCity b201458](https://github.com/larpcity/larp/tree/b2014581845b1d369efa3954cb7ce09650dea17b), with a FIFO queue change, lazy fence scanning, staging reuse and optional asynchronous frame capture.
- WPF launcher, native DXGI/D3D12 adapter probe, editable profiles, dark/light themes, keyboard focus and per-monitor DPI awareness.
- Local build registration, executable fingerprints, version rollback, shader cache archiving, session logs and staged save backups.
- Offline test fixtures, a controlled three-runner comparison script, a separate translation timing script, Inno Setup installer and portable packaging.

## Build and inspect

See [Build and operations](docs/Build.md) for the compiler prerequisites and tool locations. From the repository root on Windows, use PowerShell 7.4 or newer.

```powershell
.\tools\Prepare.ps1 -WithPresentMon
.\Build.ps1 -Test -Package
.\tools\ValidateShaders.ps1
.\tests\VerifyPackages.ps1
.\tests\Comparison.ps1
```

The release build is under `out\App`. Packages, corresponding source and hashes are under `artifacts`. Download the installer or portable build from the [latest GitHub release](https://github.com/FMSGamingX/Frameryn/releases/latest).

## Documentation

[Performance and research](docs/Performance.md) · [Testing protocol](docs/Benchmark.md) · [Graphics providers](docs/Components.md) · [Build and data guide](docs/Build.md) · [Roadmap](docs/Roadmap.md) · [Release notes](CHANGELOG.md) · [Credits](docs/Credits.md) · [License](LICENSE)

The original upstream README, licenses, source notices and contributor list remain in `runtime/`. See [Credits and rights](docs/Credits.md) for ownership and license boundaries. The inherited upstream documentation describes its own release builds and defaults. Follow the Frameryn guides for this package.
