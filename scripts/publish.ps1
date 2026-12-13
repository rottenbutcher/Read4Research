param([ValidateSet('win-x64','win-arm64')][string]$Runtime='win-x64')
$ErrorActionPreference='Stop'
$repoRoot=Split-Path -Parent $PSScriptRoot
$project=Join-Path $repoRoot 'src/Read4Research.Desktop/Read4Research.Desktop.csproj'
$output=Join-Path $repoRoot "artifacts/Read4Research-$Runtime"
dotnet run --project (Join-Path $repoRoot 'tests/Read4Research.Tests/Read4Research.Tests.csproj') -c Release
if($LASTEXITCODE -ne 0){throw 'Tests failed'}
dotnet publish $project -c Release -r $Runtime --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=false -o $output
if($LASTEXITCODE -ne 0){throw 'Publish failed'}
Get-ChildItem -LiteralPath $output -File -Filter '*.pdb' | Remove-Item
Copy-Item -LiteralPath (Join-Path $repoRoot 'README.md') -Destination $output
Copy-Item -LiteralPath (Join-Path $repoRoot 'LICENSE') -Destination $output
Copy-Item -LiteralPath (Join-Path $repoRoot 'THIRD_PARTY_NOTICES.md') -Destination $output
Copy-Item -LiteralPath (Join-Path $repoRoot 'licenses') -Destination $output -Recurse -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'docs') -Destination $output -Recurse -Force
Write-Host "Ready: $output"
