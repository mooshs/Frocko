# Test only a freshly staged native build in the dedicated development folder.
param([switch]$Optimized,[switch]$Baseline,[switch]$Saver,[switch]$Repeat)
$ErrorActionPreference='Stop'
$app='C:\Froggo\Frocko-0.19.0-dev'
$stamp='C:\Froggo\gecko-tools\build.ok'
if($Baseline){
    if($Optimized){throw 'Choose a single build'}
    $app="$PSScriptRoot\preview\baseline016"
}
if($Optimized){
    $app='C:\Froggo\Frocko-0.19.0-opt'
    $stamp='C:\Froggo\gecko-tools\build-opt.ok'
}
if($Saver){
    if(!$Optimized){throw 'Saver test requires optimized build'}
    $app="$PSScriptRoot\preview\saver016"
}
$engine=Join-Path $app 'runtime\engine-162.0.1'
$binary=Join-Path $engine 'frocko.exe'
$profile=Join-Path $app 'runtime\profile'
if((Get-Content "$engine\.ready" -Raw).Trim() -ne 'frocko-native'){throw 'Expected a staged native build'}
if((Get-FileHash $binary).Hash -ne (Get-Content $stamp -Raw).Trim()){throw 'Engine mismatch'}
if($Repeat){
    if(!(Test-Path "$profile\chrome\userChrome.css") -or (Test-Path "$app\runtime\addon-choice.txt")){throw 'Expected an untouched test profile'}
    if(Get-Process -Name frocko -ErrorAction SilentlyContinue | Where-Object {$_.Path -in @($binary,"$app\Frocko.exe")}){throw 'Test copy still open'}
}elseif(Test-Path $profile){throw 'Test needs a fresh development profile'}
if((Get-Content "$engine\distribution\policies.json" -Raw | ConvertFrom-Json).policies.DisableLaunchOnLogin -ne $true){throw 'Missing startup protection'}
function Get-FrockoTestWindow {
    Get-Process -Name frocko -ErrorAction SilentlyContinue | Where-Object {
        $_.Path -eq $binary -and $_.MainWindowHandle -ne 0
    } | Select-Object -First 1
}
$clock=[Diagnostics.Stopwatch]::StartNew()
Start-Process "$app\Frocko.exe" -WorkingDirectory $app -WindowStyle Normal
try{
    for($i=0;$i -lt 600;$i++){
        Start-Sleep -Milliseconds 100
        $window=Get-FrockoTestWindow
        if($window -and $window.MainWindowTitle -like '*Welcome to Frocko*'){break}
    }
    if(!$window){throw 'No native Frocko window appeared'}
    if($window.MainWindowTitle -notlike '*Welcome to Frocko*'){throw "No welcome tab after $($clock.ElapsedMilliseconds) ms"}
    "Welcome title after $($clock.ElapsedMilliseconds) ms"
    $window.MainWindowTitle
    if(!(Test-Path "$profile\parent.lock")){throw 'Missing lab profile lock'}
    if(!(Test-Path "$profile\chrome\userChrome.css")){throw 'Missing custom styling'}
    if($Saver -and !(Select-String -Quiet -SimpleMatch -Path "$profile\user.js" -Pattern 'restore_pinned_tabs_on_demand", true')){throw 'Missing saver preference'}
    $port=[int](Get-Content "$app\runtime\sound-port.txt")
    Start-Process "$app\Frocko.exe" -WorkingDirectory $app -ArgumentList "--url http://127.0.0.1:$port/settings#about" -WindowStyle Normal
    for($i=0;$i -lt 25;$i++){
        Start-Sleep 1
        $window.Refresh()
        if($window.MainWindowTitle -like '*Frocko Settings*'){break}
    }
    if($window.MainWindowTitle -notlike '*Frocko Settings*'){throw 'Native link forwarding failed'}
    $window.MainWindowTitle
    $html=(Invoke-WebRequest "http://127.0.0.1:$port/settings" -UseBasicParsing).Content
    if(!$html.Contains('Frocko Gecko') -or $html.Contains('ENGINE_NAME')){throw 'Incorrect About page'}
    if($html -notmatch '<script nonce="([^"]+)"'){throw 'Missing settings nonce'}
    $origin="http://127.0.0.1:$port"
    Start-Sleep -Seconds 10
    $stats=Invoke-RestMethod "$origin/settings" -Method Post -Headers @{Origin=$origin;'X-Froggo'=$Matches[1]} -ContentType 'text/plain' -Body 'tool:performance'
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
    'Native window, isolated profile, welcome tab, link forwarding, engine label and startup checks passed'
}finally{
    $testWindow=Get-FrockoTestWindow
    if($testWindow){
        if(!$testWindow.CloseMainWindow() -or !$testWindow.WaitForExit(30000)){throw 'Close development window manually'}
    }
}
