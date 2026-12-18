param(
    [ValidateSet('win-x64','win-arm64')][string]$Runtime='win-x64',
    [string]$OutputDirectory
)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path -Parent $PSScriptRoot
$project=Join-Path $repoRoot 'src/Read4Research.Desktop/Read4Research.Desktop.csproj'
$output=if($OutputDirectory){[IO.Path]::GetFullPath($OutputDirectory)}else{Join-Path $repoRoot "artifacts/Read4Research-$Runtime"}
if((Test-Path -LiteralPath (Join-Path $output 'data')) -or (Test-Path -LiteralPath (Join-Path $output 'paper_all'))){
    throw 'This output contains a library. Use -OutputDirectory with an empty folder; existing reading data will not be removed.'
}
dotnet run --project (Join-Path $repoRoot 'tests/Read4Research.Tests/Read4Research.Tests.csproj') -c Release
if($LASTEXITCODE -ne 0){throw 'Tests failed'}
dotnet run --project (Join-Path $repoRoot 'tests/Read4Research.Desktop.Tests/Read4Research.Desktop.Tests.csproj') -c Release
if($LASTEXITCODE -ne 0){throw 'Desktop tests failed'}
dotnet publish $project -c Release -r $Runtime --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=false -o $output
if($LASTEXITCODE -ne 0){throw 'Publish failed'}
Get-ChildItem -LiteralPath $output -File -Filter '*.pdb' | Remove-Item
Copy-Item -LiteralPath (Join-Path $repoRoot 'README.md') -Destination $output
Copy-Item -LiteralPath (Join-Path $repoRoot 'LICENSE') -Destination $output
Copy-Item -LiteralPath (Join-Path $repoRoot 'THIRD_PARTY_NOTICES.md') -Destination $output
Copy-Item -LiteralPath (Join-Path $repoRoot 'licenses') -Destination $output -Recurse -Force
$docsOutput=Join-Path $output 'docs'
New-Item -ItemType Directory -Path $docsOutput -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repoRoot 'docs') -File -Filter '*.md' | Copy-Item -Destination $docsOutput -Force
Write-Host "Ready: $output"
