# Package from an allowlist. Never archive a running installation or user data.
[CmdletBinding()]param([string]$Tools="$env:LOCALAPPDATA\FMSGaming\research")
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot\..").Path
$prefix=& git -C $repo rev-parse --show-prefix
if($LASTEXITCODE -or $prefix){throw 'Package from the root of the Frameryn Git repository.'}
$revision=& git -C $repo rev-parse --verify HEAD
if($LASTEXITCODE){throw 'Commit the matching source before packaging.'}
$changes=& git -C $repo status --porcelain --untracked-files=normal
if($LASTEXITCODE -or $changes){throw 'Commit the matching source and check for unexpected files before packaging.'}
$bin="$repo\out\App"
$dest="$repo\out\Package"
$art="$repo\artifacts"
$tag='Frameryn-0.1.0'
$installer="$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
if(!(Test-Path $installer)){$installer=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6\ISCC.exe'}
if(!(Test-Path $installer)){throw 'Inno Setup 6 is required.'}
if(Test-Path -LiteralPath $dest){
    $item=Get-Item -LiteralPath $dest -Force
    if($item.FullName -ne "$repo\out\Package" -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unexpected staging path.'}
    Rename-Item -LiteralPath $item.FullName -NewName ('Package-'+[guid]::NewGuid().ToString('N'))
}
foreach($folder in $dest,$art,"$dest\Runtime","$dest\Tools","$dest\Notices\Crates","$dest\Docs"){
    [IO.Directory]::CreateDirectory($folder)|Out-Null
}
foreach($name in 'Frameryn.exe','Frameryn.Probe.dll','LICENSE.txt'){Copy-Item -LiteralPath "$bin\$name" $dest}
Copy-Item -LiteralPath "$bin\Runtime\larp.exe" "$dest\Runtime"
Copy-Item -Recurse -LiteralPath "$repo\runtime\locales" "$dest\Runtime"
$src="$repo\runtime\target\shader-replace"
$files=Get-ChildItem -LiteralPath $src -Recurse -File|Where-Object {$_.Extension -in '.dxil','.views','.interface'}
if(!($files|Where-Object Extension -eq '.dxil')){throw 'No shader replacements.'}
foreach($file in $files){
    $path="$dest\Runtime\shader-replace"+$file.FullName.Substring($src.Length)
    [IO.Directory]::CreateDirectory((Split-Path $path))|Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $path
}
Copy-Item "$repo\docs\*.md","$repo\CHANGELOG.md" "$dest\Docs"
Copy-Item "$repo\assets" "$dest\Docs" -Recurse
$readme=[IO.File]::ReadAllText("$repo\README.md").Replace('](docs/','](').Replace('](LICENSE)','](../LICENSE.txt)')
[IO.File]::WriteAllText("$dest\Docs\README.md",$readme)
Copy-Item "$repo\tools\Compare.ps1","$repo\tools\Translate.ps1","$repo\tools\Components.ps1","$repo\launcher\Frames.cs" "$dest\Tools"
Copy-Item "$repo\docs\micro.csv","$repo\docs\hardware.csv" "$dest\Docs"
Copy-Item "$repo\Notices\*" "$dest\Notices" -Recurse
Copy-Item "$repo\runtime\README.md" "$dest\Notices\LarpCity.md"
Copy-Item "$repo\runtime\crates\larp-gpu\d3d12ma\LICENSE.txt" "$dest\Notices\D3D12MA.txt"
Copy-Item "$repo\runtime\crates\larp-gpu\d3d12ma\NOTICES.txt" "$dest\Notices\D3D12MA-NOTICES.txt"
Copy-Item "$repo\runtime\crates\larp-gpu\src\nis\LICENSE.txt" "$dest\Notices\NIS.txt"
$std=(& rustc --print sysroot)
if($LASTEXITCODE){throw 'Rust sysroot missing'}
Copy-Item -Recurse "$std\share\doc\rust\licenses" "$dest\Notices\Rust"
Copy-Item "$std\share\doc\rust\COPYRIGHT-library.html" "$dest\Notices\Rust"
Push-Location "$repo\runtime"
try{
    $meta=& cargo metadata --locked --format-version 1
    if($LASTEXITCODE){throw 'Cargo metadata failed.'}
    $packages=($meta|ConvertFrom-Json).packages |Where-Object source
    foreach($pkg in $packages){
        $folder=Split-Path $pkg.manifest_path
        $licenses=Get-ChildItem -File -LiteralPath $folder |Where-Object Name -Match '^(LICEN[CS]E|COPYING|COPYRIGHT|NOTICE|UNLICENSE)'
        foreach($license in $licenses){
            Copy-Item -LiteralPath $license.FullName -Destination ("$dest\Notices\Crates\"+$pkg.name+'-'+$pkg.version+'-'+$license.Name)
        }
        if(!$licenses -and $pkg.name -notin 'iced-x86','valuable'){throw "No license found for $($pkg.name)"}
    }
    $packages |Select-Object name,version,license,repository|ConvertTo-Json -Depth 4|Set-Content "$dest\Notices\Dependencies.json" -Encoding utf8
} finally {Pop-Location}
$sum=Get-ChildItem -LiteralPath $dest -File -Recurse|Sort-Object FullName|ForEach-Object {
    (Get-FileHash -LiteralPath $_.FullName).Hash+'  '+$_.FullName.Substring($dest.Length+1)
}
[IO.File]::WriteAllLines("$dest\SHA256SUMS.txt",[string[]]$sum)
& $installer /Q "$repo\packaging\Frameryn.iss"
if($LASTEXITCODE){throw 'Installer compilation failed.'}
[IO.File]::WriteAllText("$dest\portable.flag",'Frameryn portable')
Add-Type -AssemblyName System.IO.Compression.FileSystem
$portable="$art\$tag-Portable-x64.zip"
$temp="$portable."+[guid]::NewGuid().ToString('N')
[IO.Compression.ZipFile]::CreateFromDirectory($dest,$temp,[IO.Compression.CompressionLevel]::Optimal,$false)
Move-Item -LiteralPath $temp -Destination $portable -Force
& git -C $repo archive --format=zip --prefix="Frameryn/" --output="$art\$tag-Source.zip" $revision
if($LASTEXITCODE){throw 'Source archive failed.'}
$all=foreach($file in "$tag-Portable-x64.zip","$tag-Setup-x64.exe","$tag-Source.zip"){
    (Get-FileHash -LiteralPath "$art\$file").Hash+'  '+$file
}
[IO.File]::WriteAllLines("$art\SHA256SUMS.txt",[string[]]$all)
Write-Host "Artifacts in $art"
