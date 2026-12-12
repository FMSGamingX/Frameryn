# Run optional D3D12 tests one per process, without a game or the debug layer.
[CmdletBinding()]
param([string]$Tools="$env:LOCALAPPDATA\FMSGaming\research")
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot\..").Path
$line=Select-String -LiteralPath "$repo\out\gpu.log" -Pattern 'Running unittests .+\\(larp_gpu-[0-9a-f]+\.exe)\)'|Select-Object -First 1
if(!$line){throw 'Build the GPU test executable first with Build.ps1 -Test.'}
$test=Join-Path "$Tools\target\release\deps" $line.Matches[0].Groups[1].Value
$dest=Join-Path $env:TEMP ('Frameryn GPU '+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dest)|Out-Null
Copy-Item -LiteralPath $test -Destination "$dest\gpu.exe"
$names=@((Import-Csv -LiteralPath "$repo\docs\hardware.csv").Test)
if(!$names.Count){throw 'Missing hardware test list.'}
$results=foreach($name in $names){
    if($name -notmatch '^[a-zA-Z0-9_:]+$'){throw 'Invalid test selector.'}
    $file=Join-Path $dest $name.Split(':')[-1]
    $timing=if($name -like 'cardzones::*'){'1'}else{'0'}
    $child=@{
        LARP_CARD_TIMES=$timing
        LARP_D3D12_DEBUG='0'
        LARP_DATA_DIR="$dest\data"
        LARP_CACHE_DIR="$dest\cache"
        LARP_SHADER_REPLACE="$repo\runtime\target\shader-replace"
    }
    $proc=Start-Process -FilePath "$dest\gpu.exe" -WorkingDirectory "$repo\runtime" -WindowStyle Hidden -ArgumentList @('--ignored','--exact',$name,'--nocapture','--test-threads=1') -PassThru -RedirectStandardOutput "$file.log" -RedirectStandardError "$file.err" -Environment $child
    if(!$proc.WaitForExit(45000)){$proc.Kill();$proc.WaitForExit()}
    $ok=$proc.ExitCode -eq 0 -and [bool](Select-String -LiteralPath "$file.log" -Pattern '^test result: ok\. 1 passed')
    [pscustomobject]@{Test=$name;Passed=$ok;Exit=$proc.ExitCode}
}
$results|Export-Csv "$dest\results.csv"
$results|Format-Table -AutoSize
Write-Host "Isolated hardware logs in $dest"
if(@($results|Where-Object {!$_.Passed}).Count){throw 'One or more hardware tests failed. Check the logs for GPU and driver requirements.'}
