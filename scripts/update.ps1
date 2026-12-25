param([Parameter(Mandatory=$true)][string]$Package,[Parameter(Mandatory=$true)][string]$Sha256)
$ErrorActionPreference='Stop'
if ((Get-FileHash -LiteralPath $Package -Algorithm SHA256).Hash -ne $Sha256) { throw 'Checksum mismatch' }
$temp=Join-Path ([IO.Path]::GetTempPath()) ('BESkit-update-'+[guid]::NewGuid())
try { Expand-Archive -LiteralPath $Package -DestinationPath $temp; & (Join-Path $temp 'scripts\install.ps1') } finally { if(Test-Path $temp){Remove-Item -LiteralPath $temp -Recurse -Force} }
