param([ValidateSet('configure','build','bootstrap','package','faster')][string]$Step='build',
      [ValidateRange(1,12)][int]$Jobs=4,[switch]$Optimized)
$ErrorActionPreference='Stop'
$saved=@{}
foreach($n in 'MOZILLABUILD','MOZBUILD_STATE_PATH','HOME','USERPROFILE','APPDATA','LOCALAPPDATA','TMP','TEMP','CARGO_HOME','RUSTUP_HOME','PIP_CACHE_DIR','PYTHONNOUSERSITE','MACH_NO_TELEMETRY','PATH','MOZCONFIG'){
    $saved[$n]=[Environment]::GetEnvironmentVariable($n)
}
Push-Location
try{
$t='C:\Froggo\gecko-tools'
$env:MOZILLABUILD="$t\MB\"
$env:MOZBUILD_STATE_PATH="$t\state"
$env:HOME="$t\home"
$env:USERPROFILE=$env:HOME
$env:APPDATA="$t\home\roaming"
$env:LOCALAPPDATA="$t\home\local"
$env:TMP="$t\tmp"
$env:TEMP=$env:TMP
$env:CARGO_HOME="$t\cargo"
$env:RUSTUP_HOME="$t\rustup"
$env:PIP_CACHE_DIR="$t\wheel-cache"
$env:PYTHONNOUSERSITE='1'
$env:MACH_NO_TELEMETRY='1'
$env:PATH="$t\MB\python3;$t\MB\python3\Scripts;$t\MB\bin;$t\MB\msys2\usr\bin;$t\cargo\bin;$env:PATH"
Set-Location C:\Froggo\gecko-src
$env:MOZCONFIG='C:\Froggo\gecko-src\frocko.mozconfig'
$env:PATH="$t\state\bin;$env:PATH"
[IO.Directory]::CreateDirectory("$t\MB\msys2\tmp") | Out-Null
[string[]]$options=switch ($Step) {
 'bootstrap' { '--no-interactive','bootstrap','--application-choice','browser','--no-system-changes' }
 'build' { 'build',"-j$Jobs" }
 'faster' { 'build','faster' }
 default { $Step }
}
$suffix=''
if($Optimized){
    $suffix='-opt'
    $env:MOZCONFIG="$PSScriptRoot\frocko-opt.mozconfig"
}
$log="$t\$Step$suffix.log"
if($Step -eq 'build'){Set-Content "$t\build$suffix.ok" 'pending'}
& "$t\MB\python3\python.exe" mach @options *> $log
$rc=$LASTEXITCODE
Get-Content $log -Tail 15 | Where-Object {$_ -notmatch '^\w+='}
if($Step -eq 'build' -and $rc -eq 0){Set-Content "$t\build$suffix.ok" (Get-FileHash "..\gecko-obj$suffix\dist\bin\frocko.exe").Hash}
}finally{
    Pop-Location
    foreach($n in $saved.Keys){[Environment]::SetEnvironmentVariable($n,$saved[$n])}
}
exit $rc
