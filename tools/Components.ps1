# Publisher downloads for a user's local Frameryn install. No vendor binaries in the distribution.
[CmdletBinding()]
param([ValidateSet('FSR','DLSS','DLSS-G')][string]$Component='FSR',
      [string]$Runtime=(Join-Path $PSScriptRoot '..\Runtime'),[switch]$Install)
$ErrorActionPreference='Stop'
$spec=@()
$archive=$null
switch($Component){
    'FSR' {
        $folder='fsr'
        $base='https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/raw/7539ae8b6568ad29ed78a753404351daf3b5cca7/Kits/FidelityFX'
        $spec=@(
            'docs/license.md 32357259B965D6A8001E9E508BA60EDA6034027C5923A7D226FFBAFF813C2BFB'
            'signedbin/amd_fidelityfx_loader_dx12.dll E2191D3C0828BE45EB8AFFD4E3EC0378F2293ADC345B772A7170EDCF3B021ECB'
            'signedbin/amd_fidelityfx_upscaler_dx12.dll AAD4FCCCCB29084A655F9A4F9F613BD22C8C03FB4A0F8840148CC6543B4CCACE'
            'signedbin/amd_fidelityfx_framegeneration_dx12.dll E6843252F58B0341A0D80F6A20BC0D840643EE95BC48C22CAC08745344577BB6'
        )
    }
    'DLSS' {
        $folder='dlss'
        $base='https://github.com/NVIDIA/DLSS/raw/9981c6350dc58c0ce21f024fd65e31e851c31689'
        $spec=@(
            'LICENSE.txt D4216E39EBEF5F9B50A6712EBB37BEEB5379862A67733A9999C651F21592AAF0'
            'lib/Windows_x86_64/rel/nvngx_dlss.dll D00B5B0AB29C3CA101B70C3A5ECB3A01B7EF33766A3383A28A18623083E6123E'
        )
    }
    'DLSS-G' {
        $folder='streamline'
        $base='https://github.com/NVIDIA-RTX/Streamline/releases/download/v2.14.16/streamline-sdk-v2.14.16.zip'
        $archive='32041E51DB0CAB709A271B72A352281B690C2ABBD669A827809401A5DD23956B'
        $spec=@('license.txt','3rd-party-licenses.md','bin/x64/nvngx_dlss.license.txt','bin/x64/reflex.license.txt','bin/x64/sl.interposer.dll','bin/x64/sl.common.dll','bin/x64/sl.dlss_g.dll','bin/x64/sl.reflex.dll','bin/x64/sl.pcl.dll','bin/x64/nvngx_dlssg.dll')
    }
}
Write-Host "Source $base"
$spec|ForEach-Object {Write-Host $_}
if(!$Install){Write-Host 'Preview only. Review publisher terms before using -Install.';return}
$Runtime=(Resolve-Path -LiteralPath $Runtime).Path
if(!(Test-Path -LiteralPath "$Runtime\larp.exe")){throw 'Select the Frameryn Runtime directory.'}
$dest=Join-Path $Runtime $folder
if(Test-Path -LiteralPath $dest){throw "Already present. Back up $dest and move it aside first."}
$stage=Join-Path $Runtime ('.stage-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage)|Out-Null
function Get-VerifiedComponent([string]$Url,[string]$File,[string]$Sha){
    curl.exe -fsSL --proto '=https' --proto-redir '=https' --retry 2 $Url -o $File
    if($LASTEXITCODE -or (Get-FileHash -LiteralPath $File).Hash -ne $Sha){throw "Publisher file mismatch for $Url"}
}
if($archive){
    $zip="$stage.zip"
    Get-VerifiedComponent $base $zip $archive
    tar.exe -xf $zip -C $stage --strip-components 2 @($spec|Where-Object {$_ -like 'bin/*'})
    if($LASTEXITCODE){throw 'Streamline extraction failed'}
    tar.exe -xf $zip -C $stage license.txt 3rd-party-licenses.md
    if($LASTEXITCODE){throw 'Streamline notices missing'}
    Remove-Item -LiteralPath $zip
}
foreach($item in $spec){
    $src,$sha=$item.Split(' ')
    $file=Join-Path $stage (Split-Path $src -Leaf)
    if(!$archive){Get-VerifiedComponent "$base/$src" $file $sha}
    if(!(Test-Path -LiteralPath $file)){throw "Missing $src"}
    if($file.EndsWith('.dll')){
        $cert=Get-AuthenticodeSignature -LiteralPath $file
        if($cert.Status -ne 'Valid' -or $cert.SignerCertificate.Subject -notmatch 'NVIDIA|Advanced Micro Devices'){throw "Unverified vendor signature on $src"}
    }
}
[IO.Directory]::Move($stage,$dest)
Write-Host "Installed in $dest"
