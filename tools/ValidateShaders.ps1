[CmdletBinding()]
param([string]$Tools="$env:LOCALAPPDATA\FMSGaming\research")
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\..\runtime\target\shader-replace"
try {
    $validator="$Tools\dxc\bin\x64\dxv.exe"
    if(!(Test-Path $validator)){$validator=(Get-Command dxv.exe).Source}
    $normal=@(Get-ChildItem -File -Filter *.dxil)
    if(!$normal.Count){throw 'No compiled shaders.'}
    foreach($item in $normal){if(!(Test-Path "heap-2097152\$($item.Name)")){throw "Missing second layout for $item"}}
    $all=Get-ChildItem -Recurse -File -Filter *.dxil
    foreach($shader in $all){
        $path=Resolve-Path -LiteralPath $shader.FullName -Relative
        $msg=& $validator $path 2>&1
        if($LASTEXITCODE -or "$msg" -notmatch 'Validation succeeded'){throw "$path $msg"}
    }
    Write-Host "$($all.Count) DXIL modules validated across $($normal.Count) base shaders and variants."
} finally {Pop-Location}
