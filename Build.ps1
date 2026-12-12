[CmdletBinding()]
param([switch]$Test,[switch]$Package,[switch]$LauncherOnly,[switch]$Msvc,
      [string]$Tools="$env:LOCALAPPDATA\FMSGaming\research",[string]$Gcc)
$ErrorActionPreference="Stop"
Push-Location -LiteralPath $PSScriptRoot
try {
    $output=Join-Path $PSScriptRoot 'out'
    $bin=Join-Path $output 'App'
    [IO.Directory]::CreateDirectory($bin) | Out-Null
    $llvm=Join-Path $Tools 'llvm-mingw-20261117-ucrt-x86_64\bin'
    $cc=Join-Path $llvm 'clang++.exe'
    if(!(Test-Path $cc)){ $cc=(Get-Command clang++.exe).Source }
    $env:CARGO_TARGET_DIR=Join-Path $Tools 'target'
    if (Test-Path "$Tools\cargo\bin\rustup.exe") {
        $env:CARGO_HOME="$Tools\cargo"
        $env:RUSTUP_HOME="$Tools\rustup"
        $env:Path="$Tools\cargo\bin;$env:Path"
    }
    $env:RUSTUP_TOOLCHAIN=if($Msvc){'1.98.1-x86_64-pc-windows-msvc'}else{'1.98.1-x86_64-pc-windows-gnu'}
    if(Test-Path "$Tools\dxc\bin\x64\dxc.exe"){$env:DXC="$Tools\dxc\bin\x64\dxc.exe"}
    if(!$Gcc){$Gcc=@("$Tools\msys64\ucrt64\bin","C:\msys64\ucrt64\bin","$env:LOCALAPPDATA\FrameBridge\Tools\msys64\ucrt64\bin") | Where-Object {Test-Path "$_\gcc.exe"}|Select-Object -First 1}
    if(!$Msvc){
        if($Gcc){$env:Path="$Gcc;$env:Path"}
        $env:RUSTFLAGS='-C link-arg=-static'
        $env:CXXSTDLIB_STATIC='1'
    }
    $env:CARGO_BUILD_JOBS='4'
    $env:LARP_BUILD='0.1.0-preview'
    $env:LARP_COMMIT='0a094b4'
    if (!$LauncherOnly) {
        Push-Location runtime
        try {
            & cargo build --locked --release -p larp
            if ($LASTEXITCODE){throw 'Runtime compilation failed.'}
            if($Test) {
                & cargo test --locked --release -p larp-gpu --lib -- --test-threads=1 *> "$output\gpu.log"
                if ($LASTEXITCODE -or !(Select-String -LiteralPath "$output\gpu.log" -Pattern '^test result: ok\. [1-9]')) {throw "See $output\gpu.log"}
                & cargo test --locked --release -p larp-gpu --lib _cost -- --ignored --test-threads=1 --nocapture *> "$output\micro.log"
                if ($LASTEXITCODE -or !(Select-String -LiteralPath "$output\micro.log" -Pattern '^test result: ok\. [1-9]')) {throw "See $output\micro.log"}
            }
        } finally { Pop-Location }
    }
    if(!(Test-Path "$env:CARGO_TARGET_DIR\release\larp.exe")) {
        throw 'No compiled runtime. Run Build.ps1 without -LauncherOnly first.'
    } else {
        [IO.Directory]::CreateDirectory("$bin\Runtime")|Out-Null
        if(!$Msvc -and (Test-Path "$llvm\llvm-strip.exe")){
            & "$llvm\llvm-strip.exe" --strip-debug -o "$bin\Runtime\larp.exe" "$env:CARGO_TARGET_DIR\release\larp.exe"
            if($LASTEXITCODE){throw 'Debug symbol stripping failed.'}
        } else {Copy-Item -Force "$env:CARGO_TARGET_DIR\release\larp.exe" "$bin\Runtime\larp.exe"}
        Copy-Item -Recurse -Force runtime/target/shader-replace "$bin\Runtime"
        Copy-Item -Recurse -Force runtime/locales "$bin\Runtime"
    }
    & $cc -std=c++17 -Wall -Wextra -Werror -O2 -static -shared launcher/Adapter.cpp -ld3d12 -ldxgi -luuid -o "$bin/Frameryn.Probe.dll"
    if ($LASTEXITCODE) {throw 'Adapter probe compilation failed.'}
    & .\tools\Icon.ps1 "$output\Frameryn.ico"
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs=@('WPF\WindowsBase','WPF\PresentationFramework','WPF\PresentationCore','System.Xaml','System.Xml','System.Core','System.Management','System.Web.Extensions','System.Windows.Forms','System.Drawing') | ForEach-Object {"/reference:$fx\$_.dll"}
    $cs=Get-ChildItem launcher -Filter '*.cs' |ForEach-Object FullName
    & "$fx\csc.exe" /nologo /warnaserror+ /utf8output /codepage:65001 /platform:x64 /optimize+ /target:winexe /win32manifest:launcher\app.manifest "/win32icon:$output\Frameryn.ico" /resource:launcher\Theme.xaml,Theme.xaml "/out:$bin\Frameryn.exe" @refs @cs tests\Checks.cs
    if ($LASTEXITCODE){throw 'Launcher compilation failed.'}
    Copy-Item LICENSE "$bin\LICENSE.txt" -Force
    Copy-Item -Recurse -Force docs "$bin"
    if($Test){
        $qa=Join-Path $output ('qa-'+[guid]::NewGuid().ToString('N'))
        $proc=Start-Process "$bin\Frameryn.exe" -ArgumentList @('--self-test',('"{0}"' -f $qa)) -PassThru -WindowStyle Hidden
        if(!$proc.WaitForExit(90000)){$proc.Kill();throw 'Self-test timeout'}
        if($proc.ExitCode -or !(Test-Path "$qa\passed.txt")){
            if(Test-Path "$qa\failure.txt"){Get-Content "$qa\failure.txt"}
            throw 'Launcher tests failed.'
        }
        Get-Content "$qa\passed.txt";Write-Host "Screenshots in $qa"
        if(!$Msvc){& .\tests\Trace.ps1}
    }
    if($Package){& .\tools\Package.ps1 -Tools $Tools}
    Write-Host "$bin\Frameryn.exe"
} finally {Pop-Location}
