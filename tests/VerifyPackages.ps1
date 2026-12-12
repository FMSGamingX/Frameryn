[CmdletBinding()]param([string]$Artifacts=(Join-Path $PSScriptRoot '..\artifacts'))
$ErrorActionPreference='Stop'
$Artifacts=(Resolve-Path -LiteralPath $Artifacts).Path
$tag='Frameryn-0.1.0'
$qa=Join-Path $env:TEMP ('Frameryn verification '+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($qa)|Out-Null
function Test-FileManifest([string]$Folder) {
    $lines=Get-Content -LiteralPath "$Folder\SHA256SUMS.txt"
    foreach($line in $lines){
        if($line -notmatch '^[A-Fa-f0-9]{64}  '){throw 'Invalid checksum line'}
        $target=[IO.Path]::GetFullPath((Join-Path $Folder $line.Substring(66)))
        if(!$target.StartsWith("$Folder\",[StringComparison]::OrdinalIgnoreCase)){throw "Invalid path $target"}
        if((Get-FileHash -LiteralPath $target).Hash -ne $line.Substring(0,64)){throw "File mismatch $target"}
    }
    if(!$lines.Count){throw 'Empty manifest'}
    Write-Host "$($lines.Count) checksums verified in $Folder"
}
Test-FileManifest $Artifacts
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$Artifacts\$tag-Portable-x64.zip","$qa\portable")
[IO.Compression.ZipFile]::ExtractToDirectory("$Artifacts\$tag-Source.zip","$qa\source")
if(!(Test-Path "$qa\source\Frameryn\runtime\crates\larp-gpu\src\overlay\perf\trace.rs")){throw 'Runtime source missing'}
foreach($item in 'README.md','Build.ps1','LICENSE','runtime\Cargo.lock','launcher\Model.cs','tests\Comparison.ps1','docs\Performance.md','packaging\Frameryn.iss'){
    if(!(Test-Path -LiteralPath "$qa\source\Frameryn\$item" -PathType Leaf)){throw "Missing source item $item"}
}
$setup=Start-Process "$Artifacts\$tag-Setup-x64.exe" -WindowStyle Hidden -Wait -PassThru -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOICONS','/smoke=1',('/DIR="{0}\installed"' -f $qa),('/LOG="{0}\install.log"' -f $qa))
if($setup.ExitCode -ne 0){throw "Installer failed. See $qa\install.log"}
$savedPath=$env:Path
try{
    $env:Path="$env:WINDIR\System32;$env:WINDIR"
    foreach($kind in 'installed','portable'){
        $base=Join-Path $qa $kind
        if((Test-Path "$base\portable.flag") -ne ($kind -eq 'portable')){throw 'Storage mode mismatch'}
        Test-FileManifest $base
        foreach($item in 'Docs\Credits.md','Docs\Benchmark.md','Docs\Components.md','Docs\assets\Home.png','Notices\LarpCity.md','Notices\Dependencies.json','Docs\micro.csv'){
            if(!(Test-Path -LiteralPath "$base\$item" -PathType Leaf)){throw "Missing packaged document $item"}
        }
        $binaries=Get-ChildItem -LiteralPath $base -File -Recurse|Where-Object Extension -in '.exe','.dll','.rpf','.xvd','.asi'
        if($binaries.Count -ne 3 -or @($binaries|Where-Object Name -notin 'Frameryn.exe','Frameryn.Probe.dll','larp.exe').Count){throw 'Unexpected binary payload'}
        $test="$qa\$kind-check"
        $p=Start-Process "$base\Frameryn.exe" -WorkingDirectory $base -ArgumentList @('--self-test',('"{0}"' -f $test)) -WindowStyle Hidden -PassThru
        if(!$p.WaitForExit(90000)){$p.Kill();throw 'Timeout'}
        if($p.ExitCode -or !(Test-Path "$test\passed.txt")){throw "Packaged application failed. Inspect $test"}
        Get-Content "$test\passed.txt"
        & "$base\Runtime\larp.exe" inspect "$base\Frameryn.exe" *> "$qa\$kind-inspection.log"
        if($LASTEXITCODE -or !(Select-String -Path "$qa\$kind-inspection.log" -Pattern 'blake3\s+[a-f0-9]{64}')){throw 'Runtime inspect failed'}
    }
}finally{$env:Path=$savedPath}
Write-Host "Verified both packages. Reports in $qa"
