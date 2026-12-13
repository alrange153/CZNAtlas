[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)] [string]$ImageDirectory,
    [Parameter(Mandatory=$true)] [string]$OutputPath
)
$ErrorActionPreference = 'Stop'
$images = @(Get-ChildItem -LiteralPath $ImageDirectory -File |
    Where-Object { $_.Extension -in '.jpg','.jpeg','.png' } |
    Sort-Object BaseName)
$duplicates = @($images | Group-Object BaseName | Where-Object Count -gt 1)
if ($duplicates.Count) { throw "Duplicate keys: $($duplicates.Name -join ', ')" }
$destination = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
$stream = [IO.File]::Open($destination, [IO.FileMode]::CreateNew)
try {
    $writer = New-Object IO.BinaryWriter($stream)
    try {
        $writer.Write([int]$images.Count)
        foreach ($image in $images) {
            $bytes = [IO.File]::ReadAllBytes($image.FullName)
            $writer.Write([string]$image.BaseName)
            $writer.Write([int]$bytes.Length)
            $writer.Write($bytes)
        }
    } finally { $writer.Dispose() }
} finally { $stream.Dispose() }
Write-Output "Packed $($images.Count) images."

