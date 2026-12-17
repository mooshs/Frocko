$ErrorActionPreference='Stop'
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$root=(Resolve-Path "$PSScriptRoot\..\review-0.11.0\final").Path
$env:TEMP=$root
$env:TMP=$root
$app="$root\lab\App"
if(Test-Path "$root\lab"){throw "Use a fresh test directory"}
if((Start-Process "$root\lab.exe" -WindowStyle Hidden -ArgumentList /S -Wait -PassThru).ExitCode){throw 'Install failed'}
foreach($shortcut in 'Menu\Frocko','Menu\Verify Frocko update','Menu\Recover Frocko','Desktop\Frocko'){
    $lnk=(New-Object -ComObject WScript.Shell).CreateShortcut("$root\lab\$shortcut.lnk")
    if($lnk.TargetPath -ne "$app\Frocko.exe"){throw 'Wrong shortcut'}
}
Start-Process "$app\Frocko.exe" -WindowStyle Normal
Start-Sleep 7
$win=Get-Process firefox | Where-Object {$_.Path -eq "$app\runtime\engine-162.0.1\firefox.exe" -and $_.MainWindowHandle -ne 0}
if($win.MainWindowTitle -notlike '*Welcome to Frocko*'){throw 'Missing onboarding'}
$policy=Get-Content -Raw "$app\runtime\engine-162.0.1\distribution\policies.json" | ConvertFrom-Json
if($policy.policies.DisableLaunchOnLogin -ne $true){throw 'Test engine could register for login'}
$port=Get-Content "$app\runtime\sound-port.txt"
Start-Process "$app\Frocko.exe" -WindowStyle Normal -ArgumentList "--url http://127.0.0.1:$port/settings"
Start-Sleep 5
$el=[System.Windows.Automation.AutomationElement]::FromHandle($win.MainWindowHandle)
$tabs=$el.FindAll([System.Windows.Automation.TreeScope]::Descendants,(New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ControlTypeProperty),([System.Windows.Automation.ControlType]::TabItem))) | ForEach-Object {$_.Current.Name}
$tabs
if($tabs -notcontains 'Frocko Settings'){throw 'Link failed'}
if(!$win.CloseMainWindow()){throw 'Close failed'}
if(!$win.WaitForExit(15000)){throw 'Browser still open'}
Start-Process "$app\Uninstall.exe" -ArgumentList /S -WindowStyle Hidden -Wait
for($i=0;$i -lt 45 -and (Test-Path "$app\Uninstall.exe");$i++){Start-Sleep 1}
foreach($item in 'App\Frocko.exe','App\Uninstall.exe','App\runtime\engine-162.0.1\firefox.exe','Menu\Frocko.lnk','Desktop\Frocko.lnk','Menu\Verify Frocko update.lnk','Menu\Recover Frocko.lnk'){
    if(Test-Path "$root\lab\$item"){throw "Leftover $item"}
}
if(!(Test-Path "$app\runtime\profile\prefs.js")){throw 'Lost profile'}
'Install, shortcuts, onboarding, link, uninstall and profile preservation passed'
