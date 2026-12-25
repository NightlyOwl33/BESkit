param([switch]$Release)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
function Run($exe, [string[]]$arguments) { & $exe @arguments; if ($LASTEXITCODE -ne 0) { throw "$exe failed ($LASTEXITCODE)" } }
Run gh @('auth','status')
$owner = (& gh api user --jq .login).Trim()
if ($LASTEXITCODE -ne 0 -or !$owner) { throw 'Cannot determine GitHub account' }
if (!(Test-Path .git)) { Run git @('init','-b','main') }
Run git @('add','.')
& git diff --cached --quiet
if ($LASTEXITCODE -eq 1) { Run git @('commit','-m','BESkit 4.4.0') } elseif ($LASTEXITCODE -ne 0) { throw 'git diff failed' }
& gh repo view "$owner/BESkit" --json visibility --jq .visibility
if ($LASTEXITCODE -ne 0) { Run gh @('repo','create',"$owner/BESkit",'--public') }
$visibility = (& gh repo view "$owner/BESkit" --json visibility --jq .visibility).Trim()
if ($LASTEXITCODE -ne 0 -or $visibility -ne 'PUBLIC') { throw 'Expected a public BESkit repository' }
$url = "https://github.com/$owner/BESkit.git"
$origin = $null
if ((git remote) -contains 'origin') { $origin = git remote get-url origin }
if (!$origin) { Run git @('remote','add','origin',$url) } elseif ($origin -ne $url) { throw 'Unexpected origin; refusing to push' }
Run git @('push','-u','origin','main')
if ($Release) { Run git @('tag','v4.4.0'); Run git @('push','origin','v4.4.0') }
