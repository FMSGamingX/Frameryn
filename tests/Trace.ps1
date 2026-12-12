# Called in the Windows GNU toolchain environment prepared by Build.ps1.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
$work=Join-Path $env:TEMP ('Frameryn writer '+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($work)|Out-Null
$actual=(Resolve-Path -LiteralPath "$PSScriptRoot\..\runtime\crates\larp-gpu\src\overlay\perf\trace.rs").Path
@"
use std::sync::atomic::{AtomicU64, Ordering};
static PRESENTS: AtomicU64 = AtomicU64::new(0);
#[path = r"$actual"]
mod trace;

fn main() {
    // Stop in the middle of a writer batch.
    for n in 1..=211 {
        PRESENTS.store(n * 2, Ordering::Relaxed);
        trace::record(20_000);
    }
    trace::flush_trace();
}
"@ |Set-Content "$work\driver.rs" -Encoding utf8
$deps="$env:CARGO_TARGET_DIR\release\deps"
function Get-RustLibrary([string]$Name) {
    $lib=Get-ChildItem -LiteralPath $deps -Filter "lib$Name-*.rlib" -File|Sort-Object LastWriteTime -Descending|Select-Object -First 1
    if(!$lib){throw "Build $Name before testing the trace writer."}
    $lib.FullName
}
$core=Get-RustLibrary 'larp_core'
$tracing=Get-RustLibrary 'tracing'
& rustc --edition 2024 -C lto=thin -C opt-level=2 -C link-arg=-static -L "dependency=$deps" --extern "larp_core=$core" --extern "tracing=$tracing" "$work\driver.rs" -o "$work\driver.exe"
if($LASTEXITCODE){throw 'Trace integration driver compilation failed.'}
$file="$work\frames اختبار.csv"
$p=Start-Process -FilePath "$work\driver.exe" -Environment @{FRAMERYN_TRACE=$file} -WindowStyle Hidden -PassThru -Wait
if($p.ExitCode){throw 'Trace driver failed.'}
if(!('Frameryn.Frames' -as [type])){Add-Type -Path "$PSScriptRoot\..\launcher\Frames.cs"}
$series=[Frameryn.Frames]::Load($file)
if($series.Count -ne 211 -or $series.AverageFps -ne 50 -or $series.Low1 -ne 50 -or $series.PresentRate -ne 100 -or $null -ne $series.Low01){
    throw 'Trace writer and analyzer disagree on the synthetic intervals.'
}
Write-Host "Trace writer and analyzer passed. All 211 synthetic intervals recovered in $work"
