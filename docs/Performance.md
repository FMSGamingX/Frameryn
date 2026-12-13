# Runtime performance and engineering report

FMS Gaming · [@FMSGamingX](https://github.com/FMSGamingX) · 12 December 2026 · Windows x64 preview

## What the measurements establish

Two CPU operations got cheaper in controlled synthetic tests. Their share of a game frame is unknown. The test machine has no game build. No native FPS, 1% low, 0.1% low, latency, load time, image quality or stability comparison is available. No hardware ranking follows from these numbers.

Each cell is **median elapsed milliseconds** for a complete batch, followed by the range of seven runs. Lower is better. [Recorded nanoseconds](micro.csv) include both implementations in the same release test process. Each pair alternates which implementation goes first. The older column models the previous algorithm. No competitor binary ran these tests.

| Isolated workload | Previous algorithm | Frameryn algorithm |
| --- | ---: | ---: |
| FIFO, depth 4, 400,000 entries | 4.8999 (4.8185–5.2420) | 3.4178 (3.3152–3.7726) |
| FIFO, depth 32, 400,000 entries | 7.5678 (7.4087–7.8304) | 3.2660 (3.1525–3.4605) |
| FIFO, depth 128, 400,000 entries | 17.4231 (16.5699–18.7004) | 3.2117 (3.1565–3.7634) |
| Fence prefix, 32 slots, 250,000 scans | 14.2215 (11.4909–17.9635) | 2.0597 (2.0095–2.4204) |

Hardware was Windows 11, Ryzen 5 7600X with 12 logical processors, 16 GiB RAM and a GeForce RTX 5060 with 7895 MiB reported dedicated memory. The host also enumerated AMD integrated graphics. Recorded driver versions were 32.0.16.2124 and 32.0.13018.6 respectively. The tests used Rust 1.98.1, Windows GNU, static linking, the release profile and a single test thread. No core affinity or power plan changes were made. See [build instructions](Build.md) to repeat the tests. The standard test runner leaves these timing cases disabled until requested.

## Implementation

### Held queue

In `runtime/crates/larp-gpu/src/queue.rs`, deferred waits, GPU submissions, value checks, markers and signals formerly shared a vector. Removing element zero shifts every remaining item. Draining a batch of size n could move n(n−1)/2 entries while holding the queue lock. A `VecDeque` now pushes at the back and pops at the front. Prefix diagnostics use an iterator, which can traverse the ring across its wrap point. The same mutex guards access. Wait tests still run before the corresponding removal. A blocked head continues to hold all later work. A capacity increase can still allocate.

The test fills and drains preallocated containers with the actual held PIX end-event variant. It includes construction, container operations and optimizer barriers. There is no GPU submission, lock contention, signal handling or driver work in this timing. A real workload that seldom defers work may gain very little. VODKA also uses a deque. This change alone gives no reason to expect an advantage over VODKA.

### Relay worker

In `runtime/crates/larp-gpu/src/host.rs` the relay previously materialized a fresh list of optional fence values on each check, even when the first flight was waiting. A lazy iterator now compares each graphics or compute fence against the completed value for its own queue and stops at the first unfinished flight. Non-flight items in the ready prefix retain their order. Completion queries and the decision remain under the existing line lock. The scratch list of writes in hand retains capacity across batches. The vector drained for settlement still allocates. Retained scratch capacity may increase idle memory after an unusually large batch.

The model copies a 32-slot optional-fence slice for the old path and iterates the same slice for the new path. Both alternate queues and vary completed values from 0 to 32. The real worker's larger entries, driver calls, sleeping, wakeups, writes and downstream processing are excluded. A correctness test covers both queues, an empty input, interleaved writes and early termination. No fence wait was bypassed. Profiling lock duration, real backlog depths and GPU idle time is the next step.

### Capture and compiler decisions

An optional `FRAMERYN_TRACE` writer receives the runtime's title intervals and a separate cumulative present counter. Once active, the render path attempts a nonblocking send to a bounded 1,024-entry channel. The writer flushes every 16 samples. On orderly shutdown and on return from the title, the caller requests a final flush and waits up to 250 ms for confirmation. A test with an injected flush error rejects premature acknowledgement. Removing the flush in an isolated copy made that test fail. A full channel, a failed flush or a sequence gap invalidates the capture. Forced termination can still lose the tail. Cross-runtime testing uses the same external collector on all runners. Leave internal capture off during those tests.

The build retains upstream release optimization and thin LTO. The GNU build links C++ dependencies statically, uses the system D3D12 implementation and strips debug information from the shipped copy. The compiler can merge or duplicate functions under optimization. A failed address-identity assertion in a queue ABI test was replaced with a check of the relevant slots and an invocation through the actual entry. The production ABI was unchanged. Process priority, timer resolution, graphics timeouts, texture filtering, shader precision and ray counts were left alone.

## Upstream review

The local baseline is an unmodified source snapshot in Git commit `ecbd86a`. Runtime changes begin at `18e93df` and end at `0a094b4` for this preview. The following repositories were reviewed separately. The linked issue reports are test leads and may reflect operator settings, a different build or a driver change.

| Project and snapshot | CPU, memory and scheduling | Shaders and graphics | Implication |
| --- | --- | --- | --- |
| [LarpCity b201458](https://github.com/larpcity/larp/tree/b2014581845b1d369efa3954cb7ce09650dea17b) · [v1.3.1 notes](https://github.com/larpcity/larp/releases/tag/v1.3.1) | Held vector and full fence scans. D3D12MA pools, deferred writes and [upload accounting](https://github.com/larpcity/larp/commit/aad1425). | [Reused shader metadata and bounded persistence](https://github.com/larpcity/larp/commit/6499127), driver-aware caches, pacing and multiple provider paths. | Selected for wide hardware coverage and mature diagnostics. Preserve its loader checks, shader work and resource accounting. Check [Arc](https://github.com/larpcity/larp/issues/6231) and [AMD faults](https://github.com/larpcity/larp/issues/6224) on real devices. |
| [VODKA b419376](https://github.com/skuza-oss/vodka/tree/b41937665944205050d39aca516887a53b2796c9) · [0.6.3](https://github.com/skuza-oss/vodka/releases/tag/v0.6.3) | NVIDIA focus, x86-64-v3 tuning and a [deque](https://github.com/skuza-oss/vodka/blob/b41937665944205050d39aca516887a53b2796c9/crates/larp-gpu/src/queue.rs). The [relay](https://github.com/skuza-oss/vodka/blob/b41937665944205050d39aca516887a53b2796c9/crates/larp-gpu/src/host.rs) still constructs a fence list. | Startup input during compilation, aligned reflection tiles, [zoom hitch and DLAA changes](https://github.com/skuza-oss/vodka/releases/tag/v0.6.2). | Retain a general CPU target. Check [generation and ultrawide](https://github.com/skuza-oss/vodka/issues/943), [device removal](https://github.com/skuza-oss/vodka/issues/941) and [save behavior](https://github.com/skuza-oss/vodka/issues/942). Test reflection alignment against matching captures before any port. |
| [larp-amd 6b5c936](https://github.com/iceboerg00/larp-amd/tree/6b5c936a56d376f6b3d24225be9cd855eae73b5a) · [amd-4.6.1](https://github.com/iceboerg00/larp-amd/releases/tag/amd-4.6.1) | [Atomic placement budget](https://github.com/iceboerg00/larp-amd/commit/b53f699), [descriptor retirement](https://github.com/iceboerg00/larp-amd/commit/c7d9aa1) and [tile mapping order](https://github.com/iceboerg00/larp-amd/commit/be97eb5). | FSR flicker fixes, XeSS generation work and ultrawide changes. [Indirect binding profile](https://github.com/iceboerg00/larp-amd/issues/1055) and [VRAM report](https://github.com/iceboerg00/larp-amd/issues/1063) merit independent reproduction. | Audit resource lifetime and queue dependencies as a unit. Importing individual barriers or assuming RDNA results on NVIDIA could hide a synchronization bug. |

No other fork was merged wholesale. No shader, RT or streaming optimization was accepted on the strength of an issue report. A visual capture and memory trace are required before changing those paths.

## Offline QA ledger

| Release test group | Passed | Ignored by default |
| --- | ---: | ---: |
| GPU | 915 | 54 |
| Core, formats, game, loader, PE, pipeline and shader | 698 | 13 |
| CLI and HLE | 816 | 9 |
| **Total** | **2,429** | **76** |

Totals exclude nested child-process lines. Two opt-in timing tests and [19 isolated D3D12 checks](hardware.csv) passed. These included queue waits, suspend, copy scopes, shader-cache replay, buffer readback, residency and a bit-exact compute shader check. Cold and cached native pipeline dispatch returned the same 64 words. These tests used the RTX 5060 with debug validation disabled. A separate sampler initialization test returned success, with no independent assurance that debug messages were available.

An opt-in descriptor test failed to acquire the D3D12 debug interface with `0x887A002D`. A private SDK-layer probe did not resolve it. That test remains open. Clippy completed with 103 warnings across the selected crates and dependencies, including existing pointer, arithmetic and argument-count warnings. The preview has no clean-lint or exhaustive correctness claim.

Microsoft DXIL validation accepted 188 replacement variants, including 87 standard, 87 large-heap, 12 render-target-count and two NVIDIA variants. This checks bytecode structure. Two additional shader tests passed. DXC disassembly confirmed the cube level clamp, and a synthetic 6×6 partial-wave dispatch matched all 36 values and all 28 padding words on both the RTX 5060 and integrated Radeon. In-game rendering remains unverified.

WPF checks include offscreen page rendering, compact and light layouts, UTF-8 folders, corrupt settings, an invalid title, save replacement and recovery, changed runners, runtime configuration and frame statistics. In a separate integration check, the actual Rust writer passed 211 synthetic intervals to the C# reader via a CSV in a Unicode path. The last three rows survived shutdown, the analyzer reported 50 title frames and 100 presents per second, and it withheld the 0.1% low. The installer was exercised in isolated per-user smoke mode and both extracted copies were tested with only Windows system directories on PATH. Installation on another machine remains open.

Use [the benchmark protocol](Benchmark.md) and [validation backlog](Roadmap.md) for further work. Retain the per-run traces including anomalies and failures before drawing conclusions.
