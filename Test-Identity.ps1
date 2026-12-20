Push-Location $PSScriptRoot
try{
$ErrorActionPreference='Stop'
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$p=Start-Process .\Frocko.exe -ArgumentList '--about' -PassThru -WindowStyle Normal
try{
Start-Sleep 2
$p.Refresh()
if($p.MainWindowTitle -ne 'About Frocko'){throw "Unexpected window $($p.MainWindowTitle)"}
$el=[System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$labels=$el.FindAll([System.Windows.Automation.TreeScope]::Descendants,[System.Windows.Automation.Condition]::TrueCondition) | ForEach-Object {$_.Current.Name}
$labels | Where-Object {$_ -match 'Based on Mozilla|Frocko 0|Firefox engine|Check now|signed update|Verify installer'}
if($labels -notcontains 'Based on Mozilla Firefox' -or !($labels -match '0\.19\.0') -or !($labels -match '(Mozilla Firefox|Frocko Gecko) engine  ·  \d') -or $labels -notcontains 'Check now'){throw 'Missing About controls'}
}finally{if(!$p.HasExited){$null=$p.CloseMainWindow();if(!$p.WaitForExit(4000)){throw 'About window did not close'}}}
}finally{Pop-Location}
