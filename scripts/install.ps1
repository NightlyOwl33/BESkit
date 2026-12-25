$ErrorActionPreference = 'Stop'
$target = Join-Path $env:LOCALAPPDATA 'BESkit'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install .NET 10 SDK first: https://dotnet.microsoft.com/download/dotnet/10.0' }
dotnet publish "$(Split-Path $PSScriptRoot -Parent)\src/BESkit.Cli/BESkit.Cli.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $target
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
dotnet publish "$(Split-Path $PSScriptRoot -Parent)\src\BESkit.Desktop\BESkit.Desktop.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $target
if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed' }
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'BESkit.lnk'))
$shortcut.TargetPath = Join-Path $target 'BESkit.Desktop.exe'
$shortcut.WorkingDirectory = $env:USERPROFILE
$shortcut.Save()
[string]$path = [Environment]::GetEnvironmentVariable('Path','User')
if (($path -split ';') -notcontains $target) { [Environment]::SetEnvironmentVariable('Path', (($path.TrimEnd(';') + ';' + $target).TrimStart(';')), 'User') }
$env:Path += ";$target"
& "$target\beskit.exe" --version
Write-Host 'BESkit installed. Open a new terminal if necessary.'
Copy-Item "$PSScriptRoot\completion.ps1" (Join-Path $target 'completion.ps1') -Force
Write-Host 'Optional completion: dot-source completion.ps1 from your PowerShell profile.'
