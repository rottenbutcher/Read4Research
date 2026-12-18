param([string]$CompilerPath, [switch]$InstallCompiler)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path -Parent $PSScriptRoot
$project=Join-Path $repoRoot 'src/Read4Research.Desktop/Read4Research.Desktop.csproj'
$version=([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'Expected a stable semantic version in the desktop project.'}
$seed=Get-Content -LiteralPath (Join-Path $repoRoot 'seed/catalog.json') -Raw | ConvertFrom-Json
foreach($field in 'chapters','sections','papers','memberships'){
    if(@($seed.$field).Count -ne 0){throw "Public seed must be empty: $field"}
}
if(-not $CompilerPath){
    $candidates=@(
        (Join-Path $repoRoot 'artifacts/tools/inno/ISCC.exe'),
        "${env:ProgramFiles}\Inno Setup 7\ISCC.exe"
    )
    $CompilerPath=$candidates | Where-Object {Test-Path -LiteralPath $_} | Select-Object -First 1
}
if(-not $CompilerPath -and $InstallCompiler){
    $toolsDir=Join-Path $repoRoot 'artifacts/tools'
    New-Item -ItemType Directory -Path $toolsDir -Force | Out-Null
    $compilerSetup=Join-Path $toolsDir 'innosetup-7.1.1-x64.exe'
    Invoke-WebRequest -Uri 'https://github.com/jrsoftware/issrc/releases/download/is-7_1_1/innosetup-7.1.1-x64.exe' -OutFile $compilerSetup
    $expected='8A5A6711C3766A6E5FB74F280BA0E3551E719CE94538D901FDBD1F8F9920B3F0'
    if((Get-FileHash -LiteralPath $compilerSetup -Algorithm SHA256).Hash -ne $expected){throw 'Compiler download checksum mismatch'}
    $signature=Get-AuthenticodeSignature -LiteralPath $compilerSetup
    if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'Pyrsys'){throw 'Compiler signature verification failed'}
    $compilerDir=Join-Path $toolsDir 'inno'
    $compilerArgs=@('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/CURRENTUSER','/NOICONS','/TASKS=',('/DIR="'+$compilerDir+'"'))
    $process=Start-Process -FilePath $compilerSetup -ArgumentList $compilerArgs -WindowStyle Hidden -PassThru -Wait
    if($process.ExitCode -ne 0){throw "Compiler setup failed: $($process.ExitCode)"}
    $CompilerPath=Join-Path $compilerDir 'ISCC.exe'
}
if(-not $CompilerPath -or -not (Test-Path -LiteralPath $CompilerPath)){throw 'Install Inno Setup or use -InstallCompiler / -CompilerPath.'}

# A new staging directory on every run prevents packaging previous test libraries.
$staging=Join-Path $repoRoot ('artifacts/package-'+[guid]::NewGuid().ToString('N'))
$publishDir=Join-Path $staging 'Read4Research-win-x64'
& (Join-Path $PSScriptRoot 'publish.ps1') -OutputDirectory $publishDir
$allowed=@('Read4Research.exe','Freesentation-OFL.txt','LICENSE','THIRD_PARTY_NOTICES.md','README.md','licenses','docs')
foreach($entry in Get-ChildItem -LiteralPath $publishDir -Force){
    if($entry.Name -notin $allowed){throw "Unexpected public payload: $($entry.Name)"}
}
if((Get-Item -LiteralPath (Join-Path $publishDir 'Read4Research.exe')).VersionInfo.ProductVersion.Split('+')[0] -ne $version){throw 'Executable version mismatch'}
$releaseDir=Join-Path $repoRoot 'artifacts/release'
New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null
& $CompilerPath "/DAppVersion=$version" "/DPublishDir=$publishDir" "/DReleaseDir=$releaseDir" (Join-Path $repoRoot 'installer/Read4Research.iss')
if($LASTEXITCODE -ne 0){throw 'Installer compilation failed'}
$zip=Join-Path $releaseDir 'Read4Research-win-x64.zip'
Compress-Archive -LiteralPath $publishDir -DestinationPath $zip -Force
$hashes=foreach($name in 'Read4Research-Setup-x64.exe','Read4Research-win-x64.zip'){
    $hash=Get-FileHash -LiteralPath (Join-Path $releaseDir $name) -Algorithm SHA256
    $hash.Hash.ToLowerInvariant()+'  '+$name
}
[IO.File]::WriteAllLines((Join-Path $releaseDir 'SHA256SUMS.txt'),[string[]]$hashes,[Text.UTF8Encoding]::new($false))
Write-Host "Release $version ready: $releaseDir"
Write-Host "Clean staging: $publishDir"
