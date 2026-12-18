# Run only on fresh Frocko editions created by New-MozillaEdition.ps1.
param([ValidateSet('esr','release')][string[]]$Channels=@('esr','release'))
$ErrorActionPreference='Stop'
foreach($channel in $Channels){
$app="$PSScriptRoot\editions\$channel"
$engine="$app\runtime\engine-1.0"
$binary="$engine\firefox.exe"
$profile="$app\runtime\profile"
if(Test-Path "$app\runtime\addon-choice.txt"){throw 'Requires an unconfigured test edition'}
if(Get-Process -Name firefox -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $binary}){throw 'Test edition already open'}
if((Get-Content "$engine\.ready" -Raw).Trim() -ne "mozilla-$channel"){throw 'Unexpected channel'}
$label=if($channel -eq 'esr'){'Mozilla Firefox ESR'}else{'Mozilla Firefox'}
function Get-FrockoTestWindow {
    Get-Process -Name firefox -ErrorAction SilentlyContinue | Where-Object {
        $_.Path -eq $binary -and $_.MainWindowHandle -ne 0
    } | Select-Object -First 1
}
$clock=[Diagnostics.Stopwatch]::StartNew()
Start-Process "$app\Frocko.exe" -WorkingDirectory $app -WindowStyle Normal
try{
    for($i=0;$i -lt 1000;$i++){
        Start-Sleep -Milliseconds 100
        $window=Get-FrockoTestWindow
        if($window -and $window.MainWindowTitle -like '*Welcome to Frocko*'){break}
    }
    if(!$window){throw 'No Frocko edition window appeared'}
    if($window.MainWindowTitle -notlike '*Welcome to Frocko*'){throw "No welcome tab after $($clock.ElapsedMilliseconds) ms"}
    "Welcome title after $($clock.ElapsedMilliseconds) ms"
    $window.MainWindowTitle
    if(!(Test-Path "$profile\parent.lock")){throw 'Missing lab profile lock'}
    if(!(Test-Path "$profile\chrome\userChrome.css")){throw 'Missing custom styling'}
    Start-Sleep 5
    $port=[int](Get-Content "$app\runtime\sound-port.txt")
    Start-Process "$app\Frocko.exe" -WorkingDirectory $app -ArgumentList "--url http://127.0.0.1:$port/settings#about" -WindowStyle Normal
    for($i=0;$i -lt 25;$i++){
        Start-Sleep 1
        $window=Get-FrockoTestWindow
        if($window.MainWindowTitle -like '*Frocko Settings*'){break}
    }
    if($window.MainWindowTitle -notlike '*Frocko Settings*'){throw 'Edition link forwarding failed'}
    $window.MainWindowTitle
    $html=(Invoke-WebRequest "http://127.0.0.1:$port/settings" -UseBasicParsing).Content
    if(!$html.Contains($label+' engine') -or $html.Contains('ENGINE_NAME')){throw 'Incorrect About page'}
    if($html -notmatch '<script nonce="([^"]+)"'){throw 'Missing settings nonce'}
    $nonce=$Matches[1]
    $origin="http://127.0.0.1:$port"
    $policy=(Get-Content "$engine\distribution\policies.json" -Raw | ConvertFrom-Json).policies
    if($policy.AppAutoUpdate -ne $true -or $policy.DisableLaunchOnLogin -ne $true){throw 'Unexpected policy'}
    if((Invoke-WebRequest "$origin/scientist" -UseBasicParsing).Content -notmatch 'Scientist'){throw 'Soundboard unavailable'}
    $power=Invoke-WebRequest "$origin/settings" -Method Post -Headers @{Origin=$origin;'X-Froggo'=$nonce} -ContentType 'text/plain' -Body 'tool:power'
    if(!($power.Content | ConvertFrom-Json).config){throw 'Workspace service missing'}
    "$channel update policy, soundboard and workspace settings passed"
    $stats=Invoke-RestMethod "$origin/settings" -Method Post -Headers @{Origin=$origin;'X-Froggo'=$nonce} -ContentType 'text/plain' -Body 'tool:performance'
    if($stats -is [string]){$stats=$stats | ConvertFrom-Json}
    if($stats.rows.Count -ne $stats.processes -or $stats.rows[0].pid -lt 1){throw 'Invalid process list'}
    if($stats.processes -lt 1 -or $stats.mib -lt 1){throw 'Invalid memory measurement'}
    "$($stats.mib) MiB private memory in $($stats.processes) engine processes"
    $run=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Microsoft\Windows\CurrentVersion\Run')
    if($run){
        try{foreach($name in $run.GetValueNames()){
            if($run.GetValue($name) -like "*$app*"){throw 'Unexpected development startup entry'}
        }}finally{$run.Dispose()}
    }
    'Edition window, isolated profile, welcome tab, link forwarding, engine label and startup checks passed'
}finally{
    $testWindow=Get-FrockoTestWindow
    if($testWindow){
        if(!$testWindow.CloseMainWindow() -or !$testWindow.WaitForExit(30000)){throw 'Close development window manually'}
    }
}
}
