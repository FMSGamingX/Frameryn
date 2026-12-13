# Credits and source provenance

**Frameryn** is a project by FMS Gaming · GitHub [@FMSGamingX](https://github.com/FMSGamingX). Copyright © 2026 FMS Gaming. FMS Gaming owns its original Frameryn contributions, subject to the applicable license. Those contributions include the launcher, branding, Windows adapter probe, performance changes, scripts, tests and documentation. The combined source is distributed under GPL-3.0-or-later. Existing upstream and third-party notices and licenses remain in force. This notice does not transfer other contributors' work.

## Original work in this preview

FMS Gaming contributions include the Windows launcher and visual design, local data protection and profile handling, Windows adapter probe, packaging, comparison scripts, documentation, held-queue changes, lazy relay scan, scratch reuse, frame capture writer, build integration and associated tests. 

## Runtime lineage

The unmodified baseline came from [LarpCity](https://github.com/larpcity/larp/tree/b2014581845b1d369efa3954cb7ce09650dea17b) at `b2014581845b1d369efa3954cb7ce09650dea17b`. It is preserved in the first local Git commit `ecbd86a`. Original source, manuals and licensing are under `runtime` in the corresponding source. The original README is also included in the binary distribution as `Notices\LarpCity.md`. Its [full contribution roll](https://github.com/larpcity/larp/blob/b2014581845b1d369efa3954cb7ce09650dea17b/README.md#credits-contributors--license) remains authoritative.

Credit to CNF for the [original LARP base](https://github.com/larpcity/larp/tree/stock-original) at `1c2a608`, Marvisak and contributors for VIctory, [Darner and its contributors](https://github.com/tyr0nsur/Darner), and the LarpCity maintainers, reviewers, graphics, memory, input, platform, localization and testing contributors. The upstream history cites XCL by ivall and contributors as a GPL-2.0-only behavioral reference. No separate XCL source was imported.

The inherited work includes the executable loader, HLE layer, graphics and audio translation, input, resource lifetime machinery, pipeline and shader caches, D3D12 backend, replacement shaders, upscaler and generator integrations, runtime overlay and most of the Rust tests. These are substantial upstream contributions.

[skuza-oss/VODKA](https://github.com/skuza-oss/vodka/tree/b41937665944205050d39aca516887a53b2796c9) and [iceboerg00/larp-amd](https://github.com/iceboerg00/larp-amd/tree/6b5c936a56d376f6b3d24225be9cd855eae73b5a) informed the comparison study. VODKA's package metadata also helped identify vendor file versions. Their releases and assets are excluded. No endorsement is implied.

## Third-party materials

- The source carries the original AMD D3D12 Memory Allocator and NVIDIA Image Scaling notices. The distribution includes `Notices\D3D12MA.txt`, `D3D12MA-NOTICES.txt` and `NIS.txt`.
- `runtime\Cargo.lock` pins crate versions and checksums. The package includes the Cargo metadata inventory `Notices\Dependencies.json`, individual crate licenses, additional iced-x86 and valuable notices, and the Rust library copyright inventory and licenses.
- The notices folder includes the GCC Runtime Library Exception, winpthreads and LLVM-MinGW notices. Build tools include the Windows .NET Framework, Microsoft DirectX Shader Compiler, Rust, GCC, LLVM-MinGW, Git and Inno Setup.
- PresentMon and vendor graphics SDK binaries are optional user-supplied components. Review [the provider guide](Components.md) and the original terms. Game content, saves, vendor models and proprietary runtime installers are absent from these archives.

The repository and release packages contain material under their respective licenses. There is no affiliation with Rockstar Games, Take-Two, Microsoft, NVIDIA, AMD, Intel or the upstream projects. Names are used to identify compatibility and acknowledge work.
