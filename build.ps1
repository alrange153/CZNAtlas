[CmdletBinding()]
param(
    [string]$DataDir,
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$compilerRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $compilerRoot 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Install .NET Framework 4.8 on 64-bit Windows.'
}

$demo = [string]::IsNullOrWhiteSpace($DataDir)
if ($demo) { $DataDir = Join-Path $PSScriptRoot 'sample' }
$data = (Resolve-Path -LiteralPath $DataDir).Path
$bin = Join-Path $PSScriptRoot 'bin'
$obj = Join-Path $PSScriptRoot 'obj'
New-Item -ItemType Directory -Force -Path $bin,$obj | Out-Null
$icon = Join-Path $obj 'app.ico'
& (Join-Path $PSScriptRoot 'scripts\Icon.ps1') -Destination $icon
$name = if ($demo) { 'CZNAtlas-Demo' } else { 'CZNAtlas' }
$mode = if ($Test) { 'exe' } else { 'winexe' }
if ($Test) { $name += '-Test' }
$output = Join-Path $bin ($name + '.exe')
$pack = Join-Path $data 'wiki.pack'
if ($demo) {
    $pack = Join-Path $obj 'empty.pack'
    [IO.File]::WriteAllBytes($pack, [byte[]]@(0,0,0,0))
}
$resources = @{
    icon = $icon
    pictures = $pack
    catalog = Join-Path $data 'catalog.json'
    gear = Join-Path $data 'gear.json'
    han = Join-Path $data 'han.txt'
    theme = Join-Path $PSScriptRoot 'src\Theme.xaml'
}
if ($demo) { $resources['demo'] = $pack }
$flags = @('/nologo','/codepage:65001','/optimize+','/platform:anycpu',"/target:$mode","/out:$output","/win32icon:$icon")
foreach ($ref in @('WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','System.Xaml','System.Web.Extensions')) {
    $flags += "/r:$compilerRoot\$ref.dll"
}
foreach ($entry in $resources.GetEnumerator()) {
    if (-not (Test-Path -LiteralPath $entry.Value -PathType Leaf)) {
        throw "Missing resource: $($entry.Value)"
    }
    $flags += "/resource:$($entry.Value),$($entry.Key)"
}
$source = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | ForEach-Object { $_.FullName })
$source += Join-Path $PSScriptRoot 'tests\SmokeTest.cs'
& $compiler @flags @source
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Write-Output $output
if ($Test) {
    & $output --selftest
    if ($LASTEXITCODE -ne 0) { throw 'Smoke test failed.' }
}
