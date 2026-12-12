# Time identical shader inputs. Only use an authorized local collection.
[CmdletBinding()]param(
    [Parameter(Mandatory)][string]$InputPath,
    [Parameter(Mandatory)][string]$Frameryn,
    [Parameter(Mandatory)][string]$LarpCity,
    [Parameter(Mandatory)][string]$Vodka,
    [ValidateRange(1,32)][int]$Jobs=8,
    [ValidateRange(3,15)][int]$Rounds=3,
    [string]$Output="$env:LOCALAPPDATA\FMSGaming\Translation",
    [switch]$Pipelines
)
$ErrorActionPreference='Stop'
$root=Join-Path $Output ([datetime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff'))
$inputFile=(Resolve-Path -LiteralPath $InputPath).Path
if($root.StartsWith($inputFile.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Choose output outside the input tree.'}
[IO.Directory]::CreateDirectory($root)|Out-Null
$names='Frameryn','LarpCity','VODKA'
$paths=$Frameryn,$LarpCity,$Vodka
$results=foreach($wave in 32,64){
    foreach($round in 1..$Rounds){
        foreach($index in 0..2){
            $i=($round-1+$index)%3
            $name=$names[$i]; $exe=(Resolve-Path -LiteralPath $paths[$i]).Path
            $prefix="$root\$wave-$round-$name"
            $arguments='translate --list --jobs '+$Jobs+' "'+$inputFile+'"'
            if($Pipelines){$arguments+=' --pipelines'}
            $start=[Diagnostics.ProcessStartInfo]::new($exe,$arguments)
            $start.WorkingDirectory=Split-Path $exe
            $start.UseShellExecute=$false;$start.CreateNoWindow=$true
            $start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
            foreach($key in @($start.EnvironmentVariables.Keys |Where-Object {$_ -match '^(LARP_|FRAMERYN_)'})){$start.EnvironmentVariables.Remove($key)}
            $start.EnvironmentVariables['LARP_HOST_MAX_WAVE']="$wave"
            $start.EnvironmentVariables['LARP_HOST_NVIDIA']=if($wave -eq 32){'1'}else{'0'}
            $start.EnvironmentVariables['LARP_CACHE_DIR']="$prefix-cache"
            $start.EnvironmentVariables['LARP_DATA_DIR']="$prefix-data"
            $start.EnvironmentVariables['LARP_NO_MODS']='1'
            $time=[Diagnostics.Stopwatch]::StartNew()
            $proc=[Diagnostics.Process]::Start($start)
            $stdout=[IO.File]::Create("$prefix.log");$stderr=[IO.File]::Create("$prefix-errors.log")
            try{
                $first=$proc.StandardOutput.BaseStream.CopyToAsync($stdout)
                $second=$proc.StandardError.BaseStream.CopyToAsync($stderr)
                $proc.WaitForExit();$first.Wait();$second.Wait();$time.Stop()
            }finally{$stdout.Dispose();$stderr.Dispose()}
            $programs=Select-String -LiteralPath "$prefix.log" -Pattern '^programs\s+(\d+) translated of (\d+)' |Select-Object -First 1
            $n=0;$total=0
            if($programs){$n=[long]$programs.Matches[0].Groups[1].Value;$total=[long]$programs.Matches[0].Groups[2].Value}
            [pscustomobject]@{Runner=$name;Hash=(Get-FileHash $exe).Hash;Round=$round;Wave=$wave;Jobs=$Jobs;Pipelines=$Pipelines.IsPresent;Exit=$proc.ExitCode;WallMs=$time.Elapsed.TotalMilliseconds;Translated=$n;Total=$total}
        }
    }
}
$results|Export-Csv "$root\translation.csv" -NoTypeInformation
Write-Output $root
if(@($results|Where-Object {$_.Exit -ne 0 -or $_.Total -eq 0 -or $_.Translated -ne $_.Total}).Count -or
    @($results.Total|Sort-Object -Unique).Count -ne 1 -or @($results.Hash|Sort-Object -Unique).Count -ne 3){
    throw 'No valid comparison. Check distinct runners, exit codes, log format, translation errors and nonempty matching program counts.'
}
