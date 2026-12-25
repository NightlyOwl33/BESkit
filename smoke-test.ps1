$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ('BESkit-test-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $root | Out-Null
try {
 Set-Content (Join-Path $root 'sample.txt') 'hello'
 $v = & beskit --version
 if ($LASTEXITCODE -ne 0 -or $v -ne '4.3.0') { throw 'Version test failed' }
 & beskit find sample --path $root
 if ($LASTEXITCODE -ne 0) { throw 'Find failed' }
 & beskit rename sample changed --path $root --dry-run
 if ($LASTEXITCODE -ne 0 -or !(Test-Path (Join-Path $root 'sample.txt')) -or (Test-Path (Join-Path $root 'changed.txt'))) { throw 'Dry run failed' }
 & beskit checksum sample.txt --path $root
 if ($LASTEXITCODE -ne 0) { throw 'Checksum failed' }
 & beskit duplicate-files "*.txt" 2 --path $root --dry-run
 if ($LASTEXITCODE -ne 0 -or @(Get-ChildItem -LiteralPath $root -File).Count -ne 1) { throw "Duplicate dry run failed" }
 & beskit find-by-size 0 1024 --path $root
 if ($LASTEXITCODE -ne 0) { throw "Size filter failed" }
 $out = & beskit find sample --path $root --ext txt --depth 0
 if ($LASTEXITCODE -ne 0 -or !($out -match 'sample.txt')) { throw 'Shared include filter failed' }
 $out = & beskit find sample --path $root --ext pdf
 if ($LASTEXITCODE -ne 0 -or ($out -match 'sample.txt')) { throw 'Shared exclude filter failed' }
 Write-Host 'Smoke tests passed.' 
} finally { Remove-Item -LiteralPath $root -Recurse -Force }
