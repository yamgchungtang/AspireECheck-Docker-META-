<#
Dumps all 9 AspireECheck images from the dev-site Harbor to a USB stick for
air-gapped transfer to the target site's Harbor. Pulls fresh from the dev
Harbor (not just whatever's cached locally) so the dump reflects exactly
what's actually there right now, docker-saves + gzips each one, and writes
SHA-256 checksums + a manifest alongside them so the restore step on the
target side can verify nothing got corrupted or substituted in transit.

Run on a machine that can reach the dev Harbor (192.168.10.143:80).
Format the USB stick as exFAT beforehand, not FAT32 -- FAT32 caps individual
files at 4GB and these image tarballs can exceed that.
#>

$ErrorActionPreference = "Stop"

$DevRegistryPrefix = "192.168.10.143:80/aspireecheck/"

# Point this at the USB drive's letter once it's plugged in and formatted exFAT.
$UsbDrive = "D:\"
$OutputFolder = Join-Path $UsbDrive "aspireecheck-images"

$Images = @(
    @{ Name = "apiservice";          Tag = "latest" },
    @{ Name = "niecheck-api";        Tag = "latest" },
    @{ Name = "nibank-api";          Tag = "latest" },
    @{ Name = "niadminv1-api";       Tag = "latest" },
    @{ Name = "blazornicheck";       Tag = "latest" },
    @{ Name = "apitestclientblazor"; Tag = "latest" },
    @{ Name = "webfrontend";         Tag = "latest" },
    @{ Name = "scheduler";           Tag = "latest" },
    @{ Name = "redis";               Tag = "8.6"    }
)

function Compress-ToGzip {
    param([string]$InputPath, [string]$OutputPath)
    $inStream = [System.IO.File]::OpenRead($InputPath)
    $outStream = [System.IO.File]::Create($OutputPath)
    $gzipStream = New-Object System.IO.Compression.GZipStream($outStream, [System.IO.Compression.CompressionMode]::Compress)
    try { $inStream.CopyTo($gzipStream) }
    finally { $gzipStream.Dispose(); $outStream.Dispose(); $inStream.Dispose() }
}

if (-not (Test-Path $UsbDrive)) { throw "USB drive $UsbDrive not found -- check the drive letter." }
New-Item -ItemType Directory -Path $OutputFolder -Force | Out-Null

$manifest = @()

foreach ($img in $Images) {
    $fullRef  = "$DevRegistryPrefix$($img.Name):$($img.Tag)"
    $baseName = "$($img.Name)-$($img.Tag)"
    $tarPath  = Join-Path $env:TEMP "$baseName.tar"
    $gzPath   = Join-Path $OutputFolder "$baseName.tar.gz"

    Write-Host "==> Pulling $fullRef" -ForegroundColor Cyan
    docker pull $fullRef
    if ($LASTEXITCODE -ne 0) { throw "docker pull failed for $fullRef" }

    Write-Host "==> Saving $fullRef to $tarPath" -ForegroundColor Cyan
    docker save -o $tarPath $fullRef
    if ($LASTEXITCODE -ne 0) { throw "docker save failed for $fullRef" }

    Write-Host "==> Compressing to $gzPath" -ForegroundColor Cyan
    Compress-ToGzip -InputPath $tarPath -OutputPath $gzPath
    Remove-Item $tarPath -Force

    $digest = (docker inspect --format '{{index .RepoDigests 0}}' $fullRef 2>$null)
    if (-not $digest) { $digest = "(no digest -- image was pulled by tag only)" }
    $hash = (Get-FileHash -Algorithm SHA256 -Path $gzPath).Hash

    $manifest += [PSCustomObject]@{
        Image  = $fullRef
        File   = "$baseName.tar.gz"
        Digest = $digest
        SHA256 = $hash
    }

    Write-Host "    $baseName.tar.gz  sha256:$hash" -ForegroundColor Green
}

$manifest | Export-Csv -Path (Join-Path $OutputFolder "manifest.csv") -NoTypeInformation
$manifest | ForEach-Object { "$($_.SHA256)  $($_.File)" } | Set-Content -Path (Join-Path $OutputFolder "checksums.sha256")

Write-Host ""
Write-Host "Done. $($Images.Count) images saved to $OutputFolder" -ForegroundColor Green
Write-Host "Alongside them: manifest.csv (image name + digest + checksum) and checksums.sha256 (for restore-side verification)." -ForegroundColor Green
Write-Host "Safely eject the USB stick before physically moving it." -ForegroundColor Yellow
