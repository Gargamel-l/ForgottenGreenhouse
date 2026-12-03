[CmdletBinding()]
param(
    [switch]$BuildOnly,
    [string]$GameDir
)

$ErrorActionPreference = 'Stop'
$game = if ($GameDir) { (Resolve-Path -LiteralPath $GameDir).ProviderPath } else { Split-Path -Parent $PSScriptRoot }
$managed = Join-Path $game 'Sun Haven_Data/Managed'
$core = Join-Path $game 'BepInEx/core'
$package = Join-Path $game 'BepInEx/plugins/ForgottenGreenhouse'
$sourceArt = Join-Path $PSScriptRoot 'Art'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'

if (!(Test-Path -LiteralPath $managed -PathType Container) -or !(Test-Path -LiteralPath $core -PathType Container)) {
    throw "Set -GameDir to the Sun Haven directory with BepInEx installed: $game"
}
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw "Missing .NET Framework C# compiler: $compiler"
}

$managedNames = @(
    'mscorlib.dll'
    'netstandard.dll'
    'System.dll'
    'System.Core.dll'
    'SunHaven.Core.dll'
    'PSS.Database.dll'
    'UnityEngine.dll'
    'UnityEngine.CoreModule.dll'
    'UnityEngine.ImageConversionModule.dll'
    'UnityEngine.InputLegacyModule.dll'
    'UnityEngine.AudioModule.dll'
    'UnityEngine.ParticleSystemModule.dll'
    'UnityEngine.Physics2DModule.dll'
    'UnityEngine.TilemapModule.dll'
    'Unity.2D.Tilemap.Extras.dll'
    'MemoryPack.Core.dll'
    'Sirenix.Serialization.dll'
    'Sirenix.OdinInspector.Attributes.dll'
    'Mirror.dll'
    'UnityEngine.UI.dll'
    'UnityEngine.UIModule.dll'
    'Unity.TextMeshPro.dll'
)
$references = @(
    $managedNames | ForEach-Object { "/reference:$(Join-Path $managed $_)" }
    'BepInEx.dll', '0Harmony.dll' | ForEach-Object { "/reference:$(Join-Path $core $_)" }
)
$files = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | Select-Object -ExpandProperty FullName
$assets = 'grounds.png', 'hall.png', 'moonflowers.png', 'forest-trail.png', 'forest-sign.png', 'journal.png', 'mira-quest.png', 'mira-walk.png', 'lantern.png'
$assets += 'grounds-spring.png', 'grounds-fall.png', 'grounds-winter.png'
$assets += 'mira-walk-wedding.png'
$assets += 'mira-emotions-spring.png', 'mira-emotions-summer.png', 'mira-emotions-fall.png', 'mira-emotions-winter.png',
    'mira-emotions-swimsuit.png', 'mira-emotions-halloween.png', 'mira-emotions-wedding.png'
foreach ($asset in $assets) {
    if (!(Test-Path -LiteralPath (Join-Path $sourceArt $asset))) { throw "Missing art asset: $asset" }
}

$staging = Join-Path $PSScriptRoot 'obj'
New-Item -ItemType Directory -Path $staging -Force | Out-Null
$dll = Join-Path $staging 'ForgottenGreenhouse.dll'
& $compiler /nologo /noconfig /nostdlib+ /target:library /optimize+ /codepage:65001 "/out:$dll" @references @files
if ($LASTEXITCODE -ne 0) { throw "Build failed (csc exit code $LASTEXITCODE)" }
if ($BuildOnly) {
    Get-Item -LiteralPath $dll
    return
}

$installedArt = Join-Path $package 'Art'
New-Item -ItemType Directory -Path $installedArt -Force | Out-Null
foreach ($asset in $assets) {
    Copy-Item -LiteralPath (Join-Path $sourceArt $asset) -Destination $installedArt
}
Copy-Item -LiteralPath $dll -Destination $package
Get-Item -LiteralPath (Join-Path $package 'ForgottenGreenhouse.dll')
