# Offline, no ETW session or game execution.
[CmdletBinding()]param([string]$Tools=(Join-Path $PSScriptRoot '..\tools'))
$ErrorActionPreference='Stop'
$compare=Join-Path $Tools Compare.ps1
$qa=Join-Path $env:TEMP ('Frameryn comparison '+[guid]::NewGuid().ToString('N'))
function Write-Fixture([string]$Path,[string]$Value){
    [IO.Directory]::CreateDirectory((Split-Path $Path))|Out-Null
    [IO.File]::WriteAllText($Path,$Value)
}
function Assert-Blocked([scriptblock]$Operation,[string]$Expected){
    try {& $Operation | Out-Null} catch {if($_.Exception.Message -match $Expected){return};throw}
    throw "Expected rejection for $Expected"
}
foreach($name in 'game_scarlett_master.exe','MicrosoftGame.config','appdata0.rpf','common.rpf','levels.rpf','data\ttdb\graphics\ttdb_graphics.ttpf'){
    Write-Fixture "$qa\game\$name" 'empty fixture for plan mode'
}
Write-Fixture "$qa\seed\saves\slot" 'offline slot'
$opts=@{Game="$qa\game";Seed="$qa\seed";Output="$qa\results"}
foreach($n in 'Frameryn','LarpCity','Vodka'){
    $opts[$n]="$qa\$n\runner.exe"
    Write-Fixture $opts[$n] "$n mock"
    Write-Fixture "$qa\$n\shader-replace\mock.dxil" 'fixture'
    Write-Fixture "$qa\$n\dlss\nvngx_dlss.dll" 'same'
}
$plan=Get-Content -Raw -LiteralPath (& $compare -Mode Plan @opts) |ConvertFrom-Json
if($plan.Runs.Count -ne 12 -or $plan.Environment.LARP_FRAME_GENERATION -ne 'off' -or $plan.Runs[0].Measured){throw 'Invalid plan'}
$main=$plan.Runs|Where-Object Measured
foreach($i in 0..2){
    if(@($main[$i,($i+3),($i+6)].Runner|Sort-Object -Unique).Count -ne 3){throw 'Order failed to rotate'}
}
$plan=Get-Content -Raw -LiteralPath (& $compare -Mode Plan -Upscaler dlss @opts) |ConvertFrom-Json
if($plan.Environment.LARP_UPSCALER_SCALE -ne 'native' -or $plan.Hashes.Provider.Length -ne 64){throw 'Provider verification failed'}
Write-Fixture "$qa\Vodka\dlss\nvngx_dlss.dll" 'different'
Assert-Blocked {& $compare -Mode Plan -Upscaler dlss @opts} 'Provider files differ'
Assert-Blocked {& $compare -Mode Capture @opts} 'driver interpolation'
$opts.Vodka=$opts.LarpCity
Assert-Blocked {& $compare -Mode Plan @opts} 'distinct runtime'
$dir=& $compare -Mode Demo -Output "$qa\results"
$medians=@(Import-Csv -LiteralPath "$dir\medians.csv")
if($medians.Count -ne 3 -or @($medians|Where-Object {$_.Runs -ne 3 -or $_.MedianLow01 -ne 50 -or $_.MedianLow1 -ne 50}).Count){throw 'Demo medians failed'}
Write-Host "Comparison checks passed. Fixtures in $qa"
