param([switch]$Release)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Run($exe, [string[]]$arguments) { & $exe @arguments; if ($LASTEXITCODE -ne 0) { throw "$exe failed ($LASTEXITCODE)" } }
Run gh @('auth','status')
$owner = (& gh api user --jq .login).Trim()
if ($LASTEXITCODE -ne 0 -or !$owner) { throw 'Cannot determine GitHub account' }
if (!(Test-Path .git)) { Run git @('init','-b','main') }
Run git @('add','.')
& git diff --cached --quiet
if ($LASTEXITCODE -eq 1) { Run git @('commit','-m','BESkit 4.3.0') } elseif ($LASTEXITCODE -ne 0) { throw 'git diff failed' }
& gh repo view "$owner/BESkit" --json visibility --jq .visibility
if ($LASTEXITCODE -ne 0) { Run gh @('repo','create',"$owner/BESkit",'--public') }
$visibility = (& gh repo view "$owner/BESkit" --json visibility --jq .visibility).Trim()
if ($LASTEXITCODE -ne 0 -or $visibility -ne 'PUBLIC') { throw 'Expected a public BESkit repository' }
$url = "https://github.com/$owner/BESkit.git"
$origin = & git remote get-url origin 2>$null
if ($LASTEXITCODE -ne 0) { Run git @('remote','add','origin',$url) } elseif ($origin -ne $url) { throw 'Unexpected origin; refusing to push' }
Run git @('push','-u','origin','main')
if ($Release) { Run git @('tag','v4.3.0'); Run git @('push','origin','v4.3.0') }
