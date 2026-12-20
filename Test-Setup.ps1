$ErrorActionPreference='Stop'
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$root=(Resolve-Path "$PSScriptRoot\..\review-0.19.0\final").Path
$env:TEMP=$root
$env:TMP=$root
$app="$root\lab\App"
if(Test-Path "$root\lab"){throw "Use a fresh test directory"}
if((Start-Process "$root\lab.exe" -WindowStyle Hidden -ArgumentList /S -Wait -PassThru).ExitCode){throw 'Install failed'}
foreach($line in Get-Content "$root\payload.sha256"){
    $hash,$file=$line -split '  ',2
    if((Get-FileHash -LiteralPath "$app\$file").Hash -ne $hash){throw "Installed file mismatch $file"}
}
'Installed payload verified'
foreach($shortcut in 'Menu\Frocko','Menu\Verify Frocko update','Menu\Recover Frocko','Menu\About Frocko','Desktop\Frocko'){
    $lnk=(New-Object -ComObject WScript.Shell).CreateShortcut("$root\lab\$shortcut.lnk")
    if($lnk.TargetPath -ne "$app\Frocko.exe"){throw 'Wrong shortcut'}
}
Start-Process "$app\Frocko.exe" -WindowStyle Normal
for($i=0;$i -lt 120;$i++){
    Start-Sleep -Milliseconds 500
    $candidate=Get-Process frocko -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq "$app\runtime\engine-162.0.1\frocko.exe" -and $_.MainWindowTitle -like '*Welcome to Frocko*'}
    if($candidate){break}
}
if(!$candidate){throw 'Missing native welcome window'}
$win=Get-Process frocko | Where-Object {$_.Path -eq "$app\runtime\engine-162.0.1\frocko.exe" -and $_.MainWindowHandle -ne 0}
if($win.MainWindowTitle -notlike '*Welcome to Frocko*'){throw 'Missing onboarding'}
$policy=Get-Content -Raw "$app\runtime\engine-162.0.1\distribution\policies.json" | ConvertFrom-Json
if($policy.policies.DisableLaunchOnLogin -ne $true){throw 'Test engine could register for login'}
$port=Get-Content "$app\runtime\sound-port.txt"
Start-Process "$app\Frocko.exe" -WindowStyle Normal -ArgumentList "--url http://127.0.0.1:$port/settings#power"
Start-Sleep 5
$el=[System.Windows.Automation.AutomationElement]::FromHandle($win.MainWindowHandle)
$tabs=$el.FindAll([System.Windows.Automation.TreeScope]::Descendants,(New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ControlTypeProperty),([System.Windows.Automation.ControlType]::TabItem))) | ForEach-Object {$_.Current.Name}
$tabs
if($tabs -notcontains 'Frocko Settings'){throw 'Link failed'}
$base="http://127.0.0.1:$port"
$markup=(Invoke-WebRequest "$base/settings" -UseBasicParsing).Content
$nonce=[regex]::Match($markup,'<script nonce="([a-f0-9]+)"').Groups[1].Value
if(!$nonce){throw 'Missing settings nonce'}
function Invoke-LabCommand([string]$Command){
    (Invoke-WebRequest "$base/settings" -Method Post -UseBasicParsing -Headers @{'X-Froggo'=$nonce;Origin=$base} -ContentType 'text/plain' -Body ("tool:"+$Command)).Content
}
$totals=Invoke-LabCommand 'dashboard' | ConvertFrom-Json
if($totals.Count -ne 2 -or ($null -ne $totals[0] -and $totals[0].Count -ne 14) -or ($null -ne $totals[1] -and $totals[1].Count -ne 9)){throw 'Invalid dashboard response'}
foreach($cmd in 'profile:new:Lab:','profile:rename:Lab:Study','profile:switch:Study:','profile:switch:Default:','profile:archive:Study:'){
    if((Invoke-LabCommand $cmd) -notlike 'Saved*'){throw "Failed $cmd"}
}
foreach($cmd in 'triggers:010','install-on','install-off'){
    if((Invoke-LabCommand $cmd) -ne 'OK'){throw "Failed $cmd"}
}
if((Invoke-LabCommand 'status' | ConvertFrom-Json).triggers -ne '010'){throw 'Trigger persistence'}
'Profiles, update controls and reaction settings passed'
$fixture=@{keys=@('commands','files','','');gestures=$true;spaces=@(@{name='Lab';urls=@("$base/settings#commands","$base/scientist")});allow=@('https://music.example.org');block=@('https://news.example.org')}
if((Invoke-LabCommand ('savepower:'+ [uri]::EscapeDataString(($fixture | ConvertTo-Json -Depth 6 -Compress)))) -ne 'OK'){throw 'Save failed'}
if((Invoke-LabCommand 'power' | ConvertFrom-Json).config.spaces[0].name -ne 'Lab'){throw 'Read failed'}
if((Invoke-LabCommand 'space:0') -ne 'OK'){throw 'Workspace launch failed'}
Start-Sleep 4
$opened=$el.FindAll([System.Windows.Automation.TreeScope]::Descendants,(New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ControlTypeProperty),([System.Windows.Automation.ControlType]::TabItem))) | ForEach-Object {$_.Current.Name}
$opened
if($opened.Count -lt ($tabs.Count+2)){throw 'Expected two more tabs'}
if(!$win.CloseMainWindow()){throw 'Close failed'}
if(!$win.WaitForExit(15000)){throw 'Browser still open'}
Start-Sleep 10
Start-Process "$app\Frocko.exe" -WindowStyle Normal
for($i=0;$i -lt 120;$i++){
    Start-Sleep -Milliseconds 500
    $candidate=Get-Process frocko -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq "$app\runtime\engine-162.0.1\frocko.exe" -and $_.MainWindowTitle -like '*Welcome to Frocko*'}
    if($candidate){break}
}
if(!$candidate){throw 'Missing native welcome window'}
$policy=Get-Content -Raw "$app\runtime\engine-162.0.1\distribution\policies.json" | ConvertFrom-Json
if($policy.policies.Permissions.Autoplay.Allow -notcontains 'https://music.example.org' -or $policy.policies.Permissions.Autoplay.Block -notcontains 'https://news.example.org'){throw 'Audio rules missing'}
$win=Get-Process frocko | Where-Object {$_.Path -eq "$app\runtime\engine-162.0.1\frocko.exe" -and $_.MainWindowHandle -ne 0}
if(!$win.CloseMainWindow() -or !$win.WaitForExit(15000)){throw 'Second close failed'}
'Power preferences, workspace tabs and audio policies after restart passed'
Start-Sleep 10
$before=(Get-FileHash "$app\runtime\profile\prefs.js").Hash
if((Start-Process "$root\lab.exe" -WindowStyle Hidden -ArgumentList /S -Wait -PassThru).ExitCode){throw 'Upgrade failed'}
$backup=Get-ChildItem "$root\lab" -Directory -Filter 'App.previous-*'
if($backup.Count -ne 1 -or !(Test-Path "$($backup.FullName)\Frocko.exe")){throw 'Missing rollback copy'}
foreach($folder in $app,$backup.FullName){
 if((Get-FileHash "$folder\runtime\profile\prefs.js").Hash -ne $before){throw 'Profile mismatch'}
}
'Upgrade and rollback copy verified'
$other="$app\runtime\person-Test"
New-Item -ItemType Directory -Path $other | Out-Null
[IO.File]::WriteAllText("$app\runtime\next-profile.txt","Test")
Start-Process "$app\Frocko.exe" -WindowStyle Normal
try{
    for($i=0;$i -lt 90;$i++){
        Start-Sleep 1
        $win=Get-Process frocko -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq "$app\runtime\engine-162.0.1\frocko.exe" -and $_.MainWindowTitle -like '*Welcome to Frocko*'}
        if($win){break}
    }
    if(!$win -or !(Test-Path "$other\profile\parent.lock") -or (Test-Path "$other\power.bin")){throw 'Profile isolation failed'}
    if((Get-FileHash "$app\runtime\profile\prefs.js").Hash -ne $before){throw 'Default profile changed'}
    'New profile launched independently'
}finally{
    if($win){$null=$win.CloseMainWindow();$null=$win.WaitForExit(20000)}
}
Start-Sleep 10
Start-Process "$app\Uninstall.exe" -ArgumentList /S -WindowStyle Hidden -Wait
for($i=0;$i -lt 45 -and (Test-Path "$app\Uninstall.exe");$i++){Start-Sleep 1}
foreach($item in 'App\Frocko.exe','App\Uninstall.exe','App\runtime\engine-162.0.1\frocko.exe','Menu\Frocko.lnk','Desktop\Frocko.lnk','Menu\Verify Frocko update.lnk','Menu\Recover Frocko.lnk','Menu\About Frocko.lnk'){
    if(Test-Path "$root\lab\$item"){throw "Leftover $item"}
}
if(!(Test-Path "$app\runtime\profile\prefs.js")){throw 'Lost profile'}
'Install, shortcuts, onboarding, link, uninstall and profile preservation passed'
