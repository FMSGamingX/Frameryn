# Frameryn comparison lab • FMS Gaming (@FMSGaming)
[CmdletBinding()]
param(
    [ValidateSet('Demo','Plan','Capture')][string]$Mode='Demo',
    [string]$Game,[string]$LarpCity,[string]$Vodka,[string]$Frameryn,
    [string]$PresentMon="$env:LOCALAPPDATA\FMSGaming\research\PresentMon.exe",
    [string]$Seed,[string]$Scenario='Fixed camera after loading the same save',
    [ValidateSet('1280x720','1664x936','1920x1080','2560x1440','3840x2160')][string]$Resolution='1920x1080',
    [ValidateSet('series-s','series-x')][string]$Console='series-s',
    [ValidateSet('off','dlss','fsr')][string]$Upscaler='off',
    [ValidateRange(3,30)][int]$Rounds=3,[ValidateRange(30,1800)][int]$Seconds=120,
    [ValidateRange(5,900)][int]$Warmup=30,
    [string]$Output="$env:LOCALAPPDATA\FMSGaming\FrameTests",
    [switch]$DriverGenerationOff,[switch]$ElevateCollector
)
$ErrorActionPreference='Stop'
$PSDefaultParameterValues['Export-Csv:WarningAction']='SilentlyContinue'
$inv=[Globalization.CultureInfo]::InvariantCulture
$demo=$Mode -eq 'Demo'
if(!$Frameryn){
    $Frameryn=Join-Path $PSScriptRoot '..\Runtime\larp.exe'
    if(!(Test-Path -LiteralPath $Frameryn)){$Frameryn=Join-Path $PSScriptRoot '..\out\App\Runtime\larp.exe'}
}
$code=Join-Path $PSScriptRoot 'Frames.cs'
if(!(Test-Path $code)){$code=Join-Path $PSScriptRoot '..\launcher\Frames.cs'}
if(!('Frameryn.Frames' -as [type])){Add-Type -Path $code}
function Get-FileDigest([string]$File) { (Get-FileHash -Algorithm SHA256 -LiteralPath $File).Hash }
function Get-Median($Values) {
    $sorted=@($Values|Where-Object {$null -ne $_}|Sort-Object)
    if(!$sorted.Count){return $null}
    ($sorted[[int][math]::Floor(($sorted.Count-1)/2)]+$sorted[[int][math]::Floor($sorted.Count/2)])/2
}
function Read-Capture([string]$File,[int]$ProcessId) {
    $data=@(Import-Csv -LiteralPath $File)
    if(!$data.Count){throw 'No present events in capture.'}
    $chains=@($data|Group-Object SwapChainAddress)
    if($chains.Count -ne 1 -or !$chains[0].Name){throw 'Ambiguous swap chains. Inspect raw data and disable overlays.'}
    $ms=[Collections.Generic.List[double]]::new()
    $latency=[Collections.Generic.List[double]]::new()
    foreach($row in $data) {
        if([int]$row.ProcessID -ne $ProcessId){throw 'Unrelated process in capture.'}
        if($row.FrameType -and $row.FrameType -notmatch '^(Application|NotSet|Unknown|0|1|NA|Unspecified)$'){throw "Non-application or unrecognized frame type $($row.FrameType)"}
        if($ms.Count -eq 0 -and $row -eq $data[0] -and $row.MsBetweenPresents -in @('NA','0','0.0000','')){continue}
        $v=[double]::Parse($row.MsBetweenPresents,$inv)
        if($v -eq 0 -and $row -eq $data[0]){continue}
        $ms.Add($v)
        $l=0.0
        if([double]::TryParse($row.MsAllInputToPhotonLatency,[Globalization.NumberStyles]::Float,$inv,[ref]$l) -and $l -gt 0){$latency.Add($l)}
    }
    if($ms.Count -lt 1000){throw 'Under 1,000 intervals. Use a longer capture.'}
    if(!$demo -and [math]::Abs(($ms|Measure-Object -Sum).Sum/1000-$Seconds) -gt ($Seconds*.05)){throw 'Trace duration differs by more than 5%. Repeat this run.'}
    $series=if($demo){'Synthetic'}else{'PresentMon, FG requested off'}
    $metrics=[Frameryn.Frames]::Analyze($ms.ToArray(),$series)
    $metrics | Add-Member -NotePropertyName MedianInputToPhotonMs -NotePropertyValue (Get-Median $latency)
    $metrics | Add-Member -NotePropertyName InputSamples -NotePropertyValue $latency.Count
    $metrics
}
function Copy-SeedTree([string]$From,[string]$To) {
    if((Get-Item -LiteralPath $From -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked seed folders are unsupported.'}
    [IO.Directory]::CreateDirectory($To)|Out-Null
    foreach($item in Get-ChildItem -LiteralPath $From -Force){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked save data is unsupported.'}
        if($item.PSIsContainer){Copy-SeedTree $item.FullName (Join-Path $To $item.Name)}
        else{Copy-Item -LiteralPath $item.FullName -Destination $To}
    }
}
function Get-ProviderDigest([string]$Exe) {
    $dir=Split-Path $Exe
    if($Upscaler -eq 'dlss'){return Get-FileDigest "$dir\dlss\nvngx_dlss.dll"}
    if($Upscaler -eq 'fsr'){
        return (Get-FileDigest "$dir\fsr\amd_fidelityfx_loader_dx12.dll")+'-'+(Get-FileDigest "$dir\fsr\amd_fidelityfx_upscaler_dx12.dll")
    }
    return 'off'
}
function Get-Sample($Process,$Watch,$Previous) {
    $Process.Refresh()
    $wall=$Watch.Elapsed.TotalSeconds
    $cpu=$Process.TotalProcessorTime.TotalSeconds
    $load=$null
    if($Previous -and $wall -gt $Previous.Time){$load=100*($cpu-$Previous.CpuSeconds)/(($wall-$Previous.Time)*[Environment]::ProcessorCount)}
    $gpu=$null;$vram=$null
    $filter="Name LIKE 'pid_$($Process.Id)[_]%'"
    try {
        $engines=@(Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Filter $filter -ErrorAction Stop)
        if($engines.Count){$gpu=($engines|Measure-Object UtilizationPercentage -Maximum).Maximum}
    } catch { $gpu=$null }
    try {
        $mem=@(Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory -Filter $filter -ErrorAction Stop)
        if($mem.Count){$vram=($mem|Measure-Object DedicatedUsage -Sum).Sum/1MB}
    } catch { $vram=$null }
    [pscustomobject]@{Time=$wall;CpuSeconds=$cpu;CpuPercent=$load;WorkingMiB=$Process.WorkingSet64/1MB;BusiestEnginePercent=$gpu;DedicatedMiB=$vram}
}
$session=[IO.Path]::GetFullPath((Join-Path $Output ($Mode+'-'+[datetime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff'))))
[IO.Directory]::CreateDirectory($session)|Out-Null
$common=[ordered]@{LARP_FRAME_GENERATION='off';LARP_UPSCALER=$Upscaler;LARP_REFLEX='off';LARP_RESOLUTION=$Resolution;LARP_NO_MODS='1';LARP_PERF_OVERLAY='off';LARP_EVEN_PACING='0';LARP_FRAME_RATE='240'}
if($Upscaler -ne 'off'){$common.LARP_UPSCALER_SCALE='native'}
$engines=[ordered]@{Frameryn=$Frameryn;LarpCity=$LarpCity;VODKA=$Vodka}
$names=if($demo){'Fixture-A','Fixture-B','Fixture-C'}else{@($engines.Keys)}
$identity=[ordered]@{}
if(!$demo){
    if(!$Game -or !$LarpCity -or !$Vodka -or !$Seed){throw 'Supply -Game, -LarpCity, -Vodka and -Seed. Seed is a title folder containing saves or storage.'}
    $Game=(Resolve-Path -LiteralPath $Game).Path
    $Seed=(Resolve-Path -LiteralPath $Seed).Path
    if($session.StartsWith($Seed.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Choose an output folder outside the seed tree.'}
    $title=Join-Path $Game 'game_scarlett_master.exe'
    foreach($f in 'game_scarlett_master.exe','MicrosoftGame.config','appdata0.rpf','common.rpf','levels.rpf','data\ttdb\graphics\ttdb_graphics.ttpf'){
        if((Get-Item -LiteralPath (Join-Path $Game $f)).Length -le 0){throw "Missing file $f"}
    }
    if(!((Test-Path "$Seed\saves") -or (Test-Path "$Seed\storage"))){throw 'Seed lacks both save areas.'}
    $identity.Game=Get-FileDigest $title
    $identity.Manifest=Get-FileDigest "$Game\MicrosoftGame.config"
    $identity.Graphics=Get-FileDigest "$Game\data\ttdb\graphics\ttdb_graphics.ttpf"
    foreach($name in $names) {
        $engines[$name]=(Resolve-Path -LiteralPath $engines[$name]).Path
        $identity[$name]=Get-FileDigest $engines[$name]
        $provider=Get-ProviderDigest $engines[$name]
        if($identity.Provider -and $provider -ne $identity.Provider){throw 'Provider files differ across runtimes.'}
        $identity.Provider=$provider
        $shaders=Join-Path (Split-Path $engines[$name]) 'shader-replace'
        if(!(Get-ChildItem -LiteralPath $shaders -Filter '*.dxil' -File)){throw "Missing replacement shaders for $name"}
    }
    if(@($names|ForEach-Object {$identity[$_]}|Sort-Object -Unique).Count -ne 3){throw 'Three distinct runtime binaries required.'}
    if($Mode -eq 'Capture'){
        if(!$DriverGenerationOff){throw 'Turn off driver interpolation and frame overrides, then pass -DriverGenerationOff.'}
        $identity.PresentMon=Get-FileDigest $PresentMon
        if($identity.PresentMon -ne '809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A'){throw 'Expected the official PresentMon 2.6.1 x64 executable.'}
        foreach($area in 'saves','storage'){
            if(Test-Path -LiteralPath "$Seed\$area"){Copy-SeedTree "$Seed\$area" "$session\seed\$area"}
        }
        $Seed="$session\seed"
        $snapshot=@(Get-ChildItem -LiteralPath $Seed -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
            (Get-FileDigest $_.FullName)+'  '+$_.FullName.Substring($Seed.Length+1)
        })
        if(!$snapshot.Count){throw 'Empty seed. Use an actual save.'}
        [IO.File]::WriteAllLines("$session\seed-sha256.txt",[string[]]$snapshot)
        $identity.Seed=Get-FileDigest "$session\seed-sha256.txt"
    }
}
$plan=foreach($r in 0..$Rounds){foreach($i in 0..2){
    [pscustomobject]@{Round=$r;Runner=$names[($r+$i)%3];Measured=($r -gt 0)}
}}
$manifest=[ordered]@{Mode=$Mode;Scenario=$Scenario;Console=$Console;Environment=$common;WarmupSeconds=$Warmup;Duration=$Seconds;Hashes=$identity;Runs=$plan;DriverGenerationOff=$DriverGenerationOff.IsPresent;
    GPU=@(Get-CimInstance Win32_VideoController|Select-Object Name,DriverVersion,CurrentRefreshRate);CPU=(Get-CimInstance Win32_Processor|Select-Object -First 1 -ExpandProperty Name);
    RAM=(Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory;OS=[Environment]::OSVersion.VersionString}
$manifest|ConvertTo-Json -Depth 6|Set-Content "$session\plan.json" -Encoding UTF8
if($Mode -eq 'Plan'){Write-Output "$session\plan.json";return}
$results=foreach($step in $plan) {
    $name=$step.Runner
    $run=Join-Path $session ("{0:D2}-{1}" -f $step.Round,$name)
    [IO.Directory]::CreateDirectory($run)|Out-Null
    $csv="$run\present.csv"
    $window=$null;$ready=$null
    if($demo){
        $processId=42
        $data=1..1200 |ForEach-Object {
            $duration=if($_%100){10}else{20}
            [pscustomobject]@{ProcessID=42;SwapChainAddress='fixture';FrameType='Application';MsBetweenPresents=$duration;MsAllInputToPhotonLatency='NA'}
        }
        $data|Export-Csv $csv -NoTypeInformation
    } else {
        if((Get-FileDigest $engines[$name]) -ne $identity[$name] -or (Get-FileDigest $title) -ne $identity.Game -or
            (Get-FileDigest "$Game\MicrosoftGame.config") -ne $identity.Manifest -or (Get-FileDigest "$Game\data\ttdb\graphics\ttdb_graphics.ttpf") -ne $identity.Graphics -or
            (Get-ProviderDigest $engines[$name]) -ne $identity.Provider){throw 'Build or provider changed between runs.'}
        $dataRoot="$run\data\7952987A"
        foreach($area in 'saves','storage'){if(Test-Path -LiteralPath "$Seed\$area"){Copy-SeedTree "$Seed\$area" "$dataRoot\$area"}}
        $si=[Diagnostics.ProcessStartInfo]::new($engines[$name],('run "{0}" --execute --console {1}' -f $title,$Console))
        $si.UseShellExecute=$false;$si.WorkingDirectory=Split-Path $engines[$name]
        $si.RedirectStandardError=$true;$si.RedirectStandardOutput=$true;$si.CreateNoWindow=$true
        foreach($key in @($si.EnvironmentVariables.Keys|Where-Object {$_ -match '^(LARP_|FRAMERYN_)'})){$si.EnvironmentVariables.Remove($key)}
        foreach($key in $common.Keys){$si.EnvironmentVariables[$key]=$common[$key]}
        $si.EnvironmentVariables['LARP_GAME_DIR']=$Game
        $si.EnvironmentVariables['LARP_DATA_DIR']="$run\data"
        $si.EnvironmentVariables['LARP_CACHE_DIR']="$session\cache\$name"
        $si.EnvironmentVariables['LARP_SHADER_REPLACE']=Join-Path $si.WorkingDirectory 'shader-replace'
        Write-Host "Round $($step.Round) / $name    $Scenario"
        $clock=[Diagnostics.Stopwatch]::StartNew()
        $gameProcess=[Diagnostics.Process]::Start($si)
        $processId=$gameProcess.Id
        $out=[IO.File]::Create("$run\stdout.log");$err=[IO.File]::Create("$run\stderr.log")
        $a=$gameProcess.StandardOutput.BaseStream.CopyToAsync($out)
        $b=$gameProcess.StandardError.BaseStream.CopyToAsync($err)
        $collector=$null
        try {
            while(!$gameProcess.HasExited -and !$gameProcess.MainWindowHandle -and $clock.Elapsed.TotalSeconds -lt 900){Start-Sleep -Milliseconds 250;$gameProcess.Refresh()}
            if($gameProcess.HasExited -or !$gameProcess.MainWindowHandle){throw 'Runtime did not reach its first window. Inspect the logs.'}
            $window=$clock.Elapsed.TotalSeconds
            $answer=Read-Host "Confirm a visible 3D scene, matching settings and generation off. Type YES then return focus to the game for $Warmup seconds of warm-up"
            if($answer -ne 'YES'){throw 'Unconfirmed scene. No score will be recorded.'}
            $ready=$clock.Elapsed.TotalSeconds
            Start-Sleep -Seconds $Warmup
            if($gameProcess.HasExited){throw 'Runtime exited during warm-up.'}
            if((Get-FileDigest $PresentMon) -ne $identity.PresentMon){throw 'Collector changed.'}
            $argsPM="--process_id $processId --session_name Frameryn-$processId --no_console_stats --track_frame_type --timed $Seconds --terminate_after_timed --terminate_on_proc_exit --output_file ""$csv"""
            $opts=@{FilePath=$PresentMon;ArgumentList=$argsPM;PassThru=$true;WindowStyle='Hidden'}
            if($ElevateCollector){$opts.Verb='RunAs'}
            $collector=Start-Process @opts
            $watch=[Diagnostics.Stopwatch]::StartNew()
            $last=$null
            while(!$collector.HasExited -and !$gameProcess.HasExited -and $watch.Elapsed.TotalSeconds -lt ($Seconds+30)){
                $last=Get-Sample $gameProcess $watch $last
                $last|Export-Csv "$run\resources.csv" -Append -NoTypeInformation
                Start-Sleep -Milliseconds 850
            }
            if($gameProcess.HasExited){throw 'Early game exit. Discard this capture.'}
            if(!$collector.WaitForExit(5000) -or $collector.ExitCode -ne 0){throw 'PresentMon failed. Check ETW permission and the comparison guide.'}
        } finally {
            if(!$gameProcess.HasExited){Write-Host 'Capture ended. Exit the game normally to continue.';$gameProcess.WaitForExit()}
            $a.Wait();$b.Wait();$out.Dispose();$err.Dispose()
            [pscustomobject]@{Exit=$gameProcess.ExitCode;FirstWindowSeconds=$window;OperatorReadySeconds=$ready;Lifetime=$clock.Elapsed.TotalSeconds}|ConvertTo-Json|Set-Content "$run\session.json"
        }
        if($gameProcess.ExitCode -ne 0){throw 'Runtime returned a nonzero code. Inspect session.json.'}
        foreach($channel in 'stdout','stderr'){
            & $Frameryn startup-report --log "$run\$channel.log" *> "$run\startup-$channel.txt"
        }
    }
    if($step.Measured) {
        $m=Read-Capture $csv $processId
        $m|ConvertTo-Json|Set-Content "$run\metrics.json"
        [pscustomobject]@{Runner=$name;Round=$step.Round;Avg=$m.AverageFps;Low1=$m.Low1;Low01=$m.Low01;P99=$m.P99Ms;P999=$m.P999Ms;Sigma=$m.StdDevMs;Over50=$m.Over50Ms;InputMs=$m.MedianInputToPhotonMs}
    }
}
$results|Export-Csv "$session\runs.csv" -NoTypeInformation
$summary=foreach($group in ($results|Group-Object Runner)){
    $v=$group.Group
    [pscustomobject]@{Source=$Mode;Runner=$group.Name;Runs=$v.Count;MedianAvg=Get-Median $v.Avg;MedianLow1=Get-Median $v.Low1;MedianLow01=Get-Median $v.Low01;MedianP99=Get-Median $v.P99;
        MinLow1=($v.Low1|Measure-Object -Minimum).Minimum;MaxLow1=($v.Low1|Measure-Object -Maximum).Maximum}
}
$summary|Export-Csv "$session\medians.csv" -NoTypeInformation
if($demo -and (@($results).Count -ne 3*$Rounds -or @($results | Where-Object {$_.Low1 -ne 50 -or $_.Low01 -ne 50}).Count)){throw 'Synthetic tail test failed.'}
Write-Output $session
