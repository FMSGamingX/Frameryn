# Local toolchain setup • FMS Gaming • Frameryn
[CmdletBinding()]
param([string]$Tools="$env:LOCALAPPDATA\FMSGaming\research",[switch]$WithPresentMon)
$ErrorActionPreference='Stop'
[IO.Directory]::CreateDirectory($Tools)|Out-Null
function Request-PinnedFile([string]$Url,[string]$Dest,[string]$Digest) {
    if((Test-Path -LiteralPath $Dest) -and (Get-FileHash -LiteralPath $Dest).Hash -eq $Digest){return}
    $stage="$Dest."+[guid]::NewGuid().ToString('N')
    & curl.exe -fsSL --retry 3 --proto '=https' --proto-redir '=https' $Url -o $stage
    if($LASTEXITCODE -or (Get-FileHash -LiteralPath $stage).Hash -ne $Digest){throw "Download or digest check failed: $Url"}
    Move-Item -LiteralPath $stage -Destination $Dest -Force
}
$name='llvm-mingw-20261117-ucrt-x86_64'
if(!(Test-Path "$Tools\$name\bin\clang++.exe")){
    Request-PinnedFile "https://github.com/mstorsjo/llvm-mingw/releases/download/20261117/$name.zip" "$Tools\$name.zip" '4D002E330A0F703625AA5CCBC37E96F8F824413E163BFC7336774AABD2C3A412'
    tar.exe -xf "$Tools\$name.zip" -C $Tools
    if($LASTEXITCODE){throw 'LLVM extraction failed'}
}
if(!(Test-Path "$Tools\dxc\bin\x64\dxc.exe")){
    Request-PinnedFile 'https://github.com/microsoft/DirectXShaderCompiler/releases/download/v1.10.2611/dxc_2026_11_26.zip' "$Tools\dxc.zip" 'C3A3A2AE487B80907671EB2B141749A875FE316F50DE228D1BF20EB96374F113'
    [IO.Directory]::CreateDirectory("$Tools\dxc")|Out-Null
    tar.exe -xf "$Tools\dxc.zip" -C "$Tools\dxc"
    if($LASTEXITCODE){throw 'DXC extraction failed'}
}
$env:CARGO_HOME="$Tools\cargo";$env:RUSTUP_HOME="$Tools\rustup"
if(!(Test-Path "$Tools\cargo\bin\rustup.exe")){
    $url='https://static.rust-lang.org/rustup/dist/x86_64-pc-windows-gnu/rustup-init.exe'
    $digest=(& curl.exe -fsSL "$url.sha256").Split(' ')[0]
    if($digest -notmatch '^[0-9a-f]{64}$'){throw 'Missing rustup checksum'}
    Request-PinnedFile $url "$Tools\rustup-init.exe" $digest
    & "$Tools\rustup-init.exe" -y --no-modify-path --default-host x86_64-pc-windows-gnu --profile minimal --default-toolchain 1.98.1 --component rustfmt,clippy
    if($LASTEXITCODE){throw 'Rust setup failed'}
}
if($WithPresentMon){
    Request-PinnedFile 'https://github.com/GameTechDev/PresentMon/releases/download/v2.6.1/PresentMon-2.6.1-x64.exe' "$Tools\PresentMon.exe" '809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A'
}
Write-Host "Tools ready in $Tools. Build.ps1 also uses MSYS2 UCRT64 GCC, the Windows .NET Framework and Inno Setup 6."
