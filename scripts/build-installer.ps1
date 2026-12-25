param([string]$ReleaseRepository = '')
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
if ($ReleaseRepository -and $ReleaseRepository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { throw 'Expected owner/repository' }
$publish = Join-Path (Split-Path $PSScriptRoot -Parent) 'publish'
if(Test-Path $publish){Remove-Item $publish -Recurse -Force}
foreach($project in @('src/BESkit.Cli/BESkit.Cli.csproj','src/BESkit.Desktop/BESkit.Desktop.csproj')) {
 dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $publish
 if($LASTEXITCODE -ne 0){throw "Build failed: $project"}
}
if($ReleaseRepository){Set-Content (Join-Path $publish 'release-repository.txt') $ReleaseRepository -Encoding ascii}
Copy-Item scripts/completion.ps1 $publish
$env:Path = "$publish;$env:Path"
& ./tests/smoke-test.ps1
$iscc = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'
if(!(Test-Path $iscc)){throw 'Install Inno Setup 6 (winget install JRSoftware.InnoSetup)'}
& $iscc installer/BESkit.iss
if($LASTEXITCODE -ne 0){throw 'Installer build failed'}
$exe = Join-Path (Split-Path $PSScriptRoot -Parent) 'dist/BESkit-Setup-win-x64.exe'
(Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant() | Set-Content "$exe.sha256" -Encoding ascii
