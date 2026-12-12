# Build, run and recover

FMS Gaming · FMSGaming · 0.1.0 preview

## Requirements

Use a 64-bit Windows PC, preferably Windows 11, with .NET Framework 4.8, PowerShell 7.4 or newer, Git, curl and tar. The native runtime needs a D3D12 adapter with enhanced barriers and the required device interfaces. The probe requests feature level 12.0 and reports shader model, binding tier, wave limits, dedicated memory and DXR. These are preliminary capability checks. Only a runtime device and a real build can establish compatibility.

The tested compiler stack uses Rust 1.98.1 Windows GNU, MSYS2 UCRT64 GCC 16.2 with g++, windres and the GNU libraries, LLVM-MinGW 20261117 for the probe, Microsoft DXC v1.10.2611 for replacement shaders, the inbox 64-bit Framework C# compiler and Inno Setup 6. Install MSYS2's `mingw-w64-ucrt-x86_64-toolchain` group and Inno Setup 6 if missing. Pass `-Gcc C:\msys64\ucrt64\bin` to select an explicit MinGW directory. An existing UCRT64 installation was reused on the development machine.

```powershell
.\tools\Prepare.ps1 -WithPresentMon
.\Build.ps1 -Test -Package
.\tools\ValidateShaders.ps1
.\tests\VerifyPackages.ps1
```

Prepare installs Rust, DXC and LLVM under `%LOCALAPPDATA%\FMSGaming\research` without permanently modifying PATH. The optional PresentMon console binary stays there. The 87 Cargo dependencies are pinned by `runtime/Cargo.lock`. The first build on this machine also used a local checksum-verified source cache. A fresh Cargo home fetches the locked dependencies from crates.io. `-Tools` selects another tool directory. Keep build output separate for incompatible targets. Use a clean shell between toolchains.

`-LauncherOnly` reuses a previously built runtime. `-Msvc` selects the inherited alternative toolchain with the Visual Studio C++ environment, Windows SDK and Rust 1.98.1 MSVC installed. That target has upstream Agility exports and delay loading, untested here. The default MinGW target links the C++ standard library statically, uses system D3D12, and copies a version without debug sections to the distribution. Keep the full symbols in the local target directory for debugging.

Packaging uses `git archive HEAD`. Commit your intended source first. From an extracted source ZIP, initialize Git and commit the source before requesting new packages. Compiling without `-Package` does not require Git history. Runtime source identity for this preview is `0a094b4`. When changing the runtime for another release, update that identifier, the version resources and the installer metadata.

## Tests

`-Test` runs the GPU unit suite, the two opt-in CPU comparisons and the launcher self-test. The latter renders all 12 pages to PNG, tests damaged settings and interrupted inputs, then executes the runtime's read-only config command against fake data. Samples stay under `out\qa-*`. The GNU build also compiles a short driver for the actual trace writer, closes mid-batch, and uses the launcher's analyzer to verify all 211 synthetic samples. The installer test uses a private temporary folder and its smoke mode suppresses shortcuts, launch and uninstall registration. Keep the normal installer for actual use.

For the 19 isolated hardware checks use `.\tests\Hardware.ps1` after `.\Build.ps1 -Test` in PowerShell 7.4 or newer. Use a clean shell on a native Windows D3D12 machine with enhanced barriers. This replays the test names in `docs\hardware.csv` using separate processes and a new temporary folder. One sampler test assumes NVIDIA on Windows. The separate debug-layer check is excluded.

For the rest of the suites, in the same tool environment as Build.ps1, change to `runtime` and use these commands. Check each complete result line. Nested child test executions count only once.

```powershell
cargo clippy --locked --release -p larp -p larp-gpu --lib --bins
cargo test --locked --release --lib -p larp-core -p larp-formats -p larp-game -p larp-pe -p larp-loader -p larp-pipeline -p larp-shader --no-fail-fast -- --test-threads=2
cargo test --locked --release -p larp-hle -p larp --lib --bins --no-fail-fast -- --test-threads=1
cargo test --locked --release -p larp-gpu --lib -- --ignored --test-threads=1 suspend_returns_once root_signatures_and_device2_are_kept_per_device sampler_heaps_null_fill
```

## Data and recovery

Installed user data is under `%LOCALAPPDATA%\FMSGaming\Frameryn`. A portable package uses `User` beside the executable when `portable.flag` is present. Moving the portable folder may require choosing absolute game and external runtime paths again.

| Location | Purpose |
| --- | --- |
| `settings.json` and `settings.json.bak` | Active profile, saved profiles, paths and previous configuration. Invalid JSON is preserved with a dated extension. |
| `data\7952987A` | Title data shared across local runtime selections. Saves and storage are separate from the runtime's settings.ini. |
| `backups` | UTC save snapshots. A partial copy is never offered as a restore point. |
| `cache\<digest>` | Derived data separated by executable SHA-256 prefix. Archive cache moves the entire cache folder aside. |
| `logs` | Captured console output, diagnostics, exit status and optional title frame CSV. Logs can contain private paths. |

Keep the game closed during import, restore and runtime changes. Select the LarpCity or VODKA title folder, its data parent or a root with `data\7952987A`. Frameryn copies ordinary files, rejects links, backs up current data and replaces only matching save areas. A missing source area stays unchanged. There is no conversion of incompatible save formats. If power fails during a transaction, keep the dated backup and staging directories, then restore into an idle copy. Backups and cache archives are retained until manually removed.

Local registration stores a path and executable hash. A changed binary requires explicit re-registration. Adjacent dependencies must still come from a trusted source. The launcher disables the upstream mods folder at launch and clears inherited LARP variables. Driver settings and the Windows registry are left alone. Keep separate complete runtime folders for rollback. A launched process must exit before closing the launcher so logs and exit status can be finalized.

For a crash, preserve the log and working profile, try a fresh cache, turn off generation, then retry the same scene. Compare the recorded GPU, driver, build digest, exit code and startup milestones. Driver-device removal is a symptom with multiple possible causes. Avoid changing system timeout and driver settings without isolating a cause.
