# Run from a built Frocko directory. Never change an existing installation.
[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('release','esr')][string]$Channel,
      [string]$Installer,[string]$SevenZip="$env:ProgramFiles\7-Zip\7z.exe")
$ErrorActionPreference='Stop'
$Channel=$Channel.ToLowerInvariant()
if(!(Test-Path -LiteralPath $SevenZip -PathType Leaf)){throw 'Specify the trusted 7z.exe path with -SevenZip'}
$base=Join-Path $PSScriptRoot 'editions'
$target=Join-Path $base $Channel
if((Test-Path $base) -and ((Get-Item -LiteralPath $base).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Linked editions directory'}
if(Test-Path -LiteralPath $target){throw "Already exists. Launch $target\Frocko.exe or use a fresh build folder."}
$assets=@('Frocko.exe','frog.ico','Choose Extensions.bat','Recover Frocko.bat','user.js','Settings.html','Welcome.html','Soundboard.html','chrome\userChrome.css','chrome\userContent.css','chrome\frog.svg','chrome\Moonlit-Pond.svg','addons\NN.json','addons\NY.json','addons\YN.json','addons\YY.json')
foreach($file in $assets){
    if(!(Test-Path -LiteralPath "$PSScriptRoot\$file" -PathType Leaf)){throw "Missing $file"}
}
function Assert-MozillaBinary([string]$Path){
    $signature=Get-AuthenticodeSignature -LiteralPath $Path
    if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.GetNameInfo([Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false) -cne 'Mozilla Corporation'){
        throw "Expected a valid Mozilla Corporation signature on $Path"
    }
}
$runtime="$target\runtime"
$engine="$runtime\engine-1.0"
if(!$Installer){
    $product=if($Channel -eq 'esr'){'firefox-esr-latest-ssl'}else{'firefox-latest-ssl'}
    [IO.Directory]::CreateDirectory($base) | Out-Null
    $Installer=Join-Path $base ("Mozilla-{0}-{1}.exe" -f $Channel,[guid]::NewGuid())
    Invoke-WebRequest -UseBasicParsing -Uri "https://download.mozilla.org/?product=$product&os=win64&lang=en-US" -OutFile $Installer
}
$source=(Get-Item -LiteralPath $Installer).FullName
Assert-MozillaBinary $source
New-Item -ItemType Directory -Path $target | Out-Null
New-Item -ItemType Directory -Path $runtime | Out-Null
& $SevenZip x -y "-o$runtime" $source 'core\*' | Out-Null
if($LASTEXITCODE){throw "Extraction failed with code $LASTEXITCODE"}
if((Get-Item -LiteralPath "$runtime\core").Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked engine'}
Rename-Item -LiteralPath "$runtime\core" -NewName 'engine-1.0'
Assert-MozillaBinary "$engine\firefox.exe"
Assert-MozillaBinary "$engine\updater.exe"
$channelPrefs=Get-Content -LiteralPath "$engine\defaults\pref\channel-prefs.js" -Raw
if($channelPrefs -notmatch ('(?m)^\s*pref\("app\.update\.channel",\s*"'+$Channel+'"\);')){throw 'Wrong Mozilla channel'}
if(Test-Path "$engine\distribution\policies.json"){throw 'Unexpected pre-existing policy'}
foreach($file in $assets){
    if($file -eq 'Frocko.exe'){continue}
    [IO.Directory]::CreateDirectory((Split-Path -Parent "$target\$file")) | Out-Null
    Copy-Item -LiteralPath "$PSScriptRoot\$file" -Destination "$target\$file"
}
Set-Content -LiteralPath "$engine\.ready" -Value "mozilla-$Channel" -Encoding ascii
Copy-Item -LiteralPath "$PSScriptRoot\Frocko.exe" -Destination "$target\Frocko.exe"
"Ready: $target\Frocko.exe"
