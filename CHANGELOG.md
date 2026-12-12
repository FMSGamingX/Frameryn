# Frameryn release notes

## 0.1.0 preview · 12 December 2026

FMS Gaming · [FMSGaming](https://github.com/FMSGaming)

First private Windows x64 build. The bundled runtime derives from LarpCity `b2014581845b`. No public release or channel has been configured.

### New

- A desktop launcher with 12 sections, five presets and custom profiles, automatic settings backups, DXGI discovery, optional component checks, save migration, cache isolation and two themes.
- A ring buffer for held queue entries, a lazy check of the completed prefix on the relay thread and reuse of the in-flight write list. These changes do not modify shader outputs, pipeline blob scoping, draw distance, lighting or texture quality.
- Optional interval CSV output with sequence checks, explicit present counts, a synthetic analyzer and repeatable local comparisons.
- Local installation verification, source packaging, an x64 installer and portable build. The installer does not require administrator privileges.

### Validation and known limits

The preview uses system D3D12 on MinGW. Windows 11 with a recent graphics driver is the tested host family. Older D3D12 implementations can lack required enhanced barriers or interfaces. Other Windows versions, the MSVC/Agility build, vendor graphics providers and actual gameplay remain unverified. Do not compare frame rates until the live protocol passes.

The system's D3D12 debug interface returned `0x887A002D` in an optional descriptor test. The local PresentMon trace could not start without ETW permission. Neither issue prevents offline analysis. See the performance report for the complete scope and the roadmap for follow-up.
