param([string]$InstallerPath)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path -Parent $PSScriptRoot
if(-not $InstallerPath){$InstallerPath=Join-Path $repoRoot 'artifacts/release/Read4Research-Setup-x64.exe'}
$InstallerPath=(Resolve-Path -LiteralPath $InstallerPath).Path
$registration='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{67D40A26-BE87-4B1B-9416-CC622EF1ECF1}_is1'
if(Test-Path -LiteralPath $registration){throw 'An installed copy exists. Run this test in an isolated Windows account.'}
$testRoot=Join-Path ([IO.Path]::GetTempPath()) ('Read4Research-installer-'+[guid]::NewGuid().ToString('N'))
$appDir=Join-Path $testRoot 'app'
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
function Install-TestCopy([string]$LogName){
    $arguments=@('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/NOICONS',('/DIR="'+$appDir+'"'),('/LOG="'+(Join-Path $testRoot $LogName)+'"'))
    $p=Start-Process -FilePath $InstallerPath -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
    if($p.ExitCode -ne 0){throw "Installer failed: $($p.ExitCode)"}
}
Install-TestCopy 'install.log'
if(-not (Test-Path -LiteralPath (Join-Path $appDir 'Read4Research.exe'))){throw 'Installed executable missing'}
if((Test-Path -LiteralPath (Join-Path $appDir 'data')) -or (Test-Path -LiteralPath (Join-Path $appDir 'paper_all'))){throw 'Installer unexpectedly contains a library'}
Write-Host 'PASS: fresh install contains app files and no personal/example library'
New-Item -ItemType Directory -Path (Join-Path $appDir 'data/events'),(Join-Path $appDir 'paper_all/_note_images') -Force | Out-Null
$sentinels=@(
    (Join-Path $appDir 'data/catalog.json'),
    (Join-Path $appDir 'data/events/preserved.json'),
    (Join-Path $appDir 'paper_all/preserved.pdf'),
    (Join-Path $appDir 'paper_all/preserved.md'),
    (Join-Path $appDir 'paper_all/_note_images/preserved.png')
)
$expected=@{}
foreach($path in $sentinels){
    [IO.File]::WriteAllText($path,'installer preservation fixture '+[guid]::NewGuid().ToString())
    $expected[$path]=(Get-FileHash -LiteralPath $path).Hash
}
Install-TestCopy 'reinstall.log'
foreach($path in $sentinels){if((Get-FileHash -LiteralPath $path).Hash -ne $expected[$path]){throw 'Reinstall changed user data'}}
Write-Host 'PASS: reinstall preserves catalog, events, PDF, Markdown and image bytes'
$uninstaller=Join-Path $appDir 'unins000.exe'
$p=Start-Process -FilePath $uninstaller -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',('/LOG="'+(Join-Path $testRoot 'uninstall.log')+'"') -WindowStyle Hidden -Wait -PassThru
if($p.ExitCode -ne 0){throw "Uninstall failed: $($p.ExitCode)"}
foreach($path in $sentinels){if((Get-FileHash -LiteralPath $path).Hash -ne $expected[$path]){throw 'Uninstall changed user data'}}
if(Test-Path -LiteralPath (Join-Path $appDir 'Read4Research.exe')){throw 'Uninstall left executable'}
if(Test-Path -LiteralPath $registration){throw 'Uninstall left registration'}
Write-Host 'PASS: uninstall removes app and registration while preserving user data'
Write-Host "Installer checks passed. Isolated fixtures: $testRoot"
