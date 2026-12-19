param([string]$Work, [switch]$Preview)
# Regenerates Elin Kit's icon set from mods/HamElinKit/src/assets/icons/icons.json:
# the outlines of the listed Tabler icons (MIT), written as mods/HamElinKit/src/UiIconSet.cs.
# Needs Node.js. The npm packages go to work/kit-icons, which Git ignores.
# -Preview also writes work/kit-icons/preview.html with every icon and its name.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$repo = Get-RepoRoot
if (!(Get-Command node -ErrorAction SilentlyContinue)) { throw 'Node.js is required: https://nodejs.org' }
if (!$Work) { $Work = Join-Path $repo 'work/kit-icons' }
New-Item -ItemType Directory -Force $Work | Out-Null
$Work = (Resolve-Path -LiteralPath $Work).Path
# Pinned: a newer Tabler release can redraw an icon, so update the versions on purpose and look at the preview.
$packages = @('@tabler/icons-webfont@3.59.0', 'fonteditor-core@2.6.3')
$manifest = Join-Path $Work 'package.json'
if (!(Test-Path -LiteralPath $manifest)) { '{"name":"kit-icons","private":true}' | Set-Content -LiteralPath $manifest -Encoding utf8 }
& npm install --prefix $Work --no-audit --no-fund --silent @packages
if ($LASTEXITCODE -ne 0) { throw 'npm install failed' }
$list = Join-Path $repo 'mods/HamElinKit/src/assets/icons/icons.json'
$out = Join-Path $repo 'mods/HamElinKit/src/UiIconSet.cs'
$nodeArgs = @((Join-Path $PSScriptRoot 'icons/KitIcons.mjs'), $list, $out, $Work)
if ($Preview) { $nodeArgs += (Join-Path $Work 'preview.html') }
& node @nodeArgs
if ($LASTEXITCODE -ne 0) { throw 'The icon set was not written' }
Write-Host "Wrote  $out"
