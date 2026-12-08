<#
Restores the AspireECheck images dumped by dump-images-to-usb.ps1 from a USB
stick into the TARGET site's Harbor. Verifies each file's SHA-256 against
checksums.sha256 BEFORE loading anything, so a corrupted or tampered-with
file during the USB transfer is caught up front, not halfway through.

Run on a machine at the target site that has Docker and can reach the
target Harbor. If the target Harbor is also HTTP-only (no TLS), add it to
Docker's insecure-registries first -- same step as for the dev-site Harbor
(Docker Desktop: Settings -> Docker Engine -> "insecure-registries"; a
Linux Engine host: /etc/docker/daemon.json -- see swarm-cluster-setup.md).
#>

$ErrorActionPreference = "Stop"

# Point this at the USB drive's letter once it's plugged in at the target site.
$UsbDrive = "D:\"
$SourceFolder = Join-Path $UsbDrive "aspireecheck-images"

# Fill this in once you know the target site's Harbor address/project.
$TargetRegistryPrefix = "<TARGET_HARBOR_IP>:<PORT>/aspireecheck/"

if ($TargetRegistryPrefix -like "<*>*") {
    throw "Set `$TargetRegistryPrefix (top of this script) to the real target Harbor address before running this."
}

$checksumFile = Join-Path $SourceFolder "checksums.sha256"
if (-not (Test-Path $checksumFile)) { throw "checksums.sha256 not found in $SourceFolder -- wrong drive letter, or USB not copied yet?" }

Write-Host "==> Verifying checksums" -ForegroundColor Cyan
$expected = Get-Content $checksumFile | ForEach-Object {
    $parts = $_ -split '\s+', 2
    [PSCustomObject]@{ Hash = $parts[0]; File = $parts[1] }
}

foreach ($entry in $expected) {
    $filePath = Join-Path $SourceFolder $entry.File
    if (-not (Test-Path $filePath)) { throw "Missing file: $($entry.File) -- USB transfer incomplete?" }
    $actual = (Get-FileHash -Algorithm SHA256 -Path $filePath).Hash
    if ($actual -ne $entry.Hash) {
        throw "CHECKSUM MISMATCH for $($entry.File): expected $($entry.Hash), got $actual -- do NOT proceed, re-copy this file from the source and try again."
    }
    Write-Host "    OK  $($entry.File)" -ForegroundColor Green
}
Write-Host "All checksums verified." -ForegroundColor Green
Write-Host ""

Write-Host "==> Loading and re-pushing images" -ForegroundColor Cyan
$manifest = Import-Csv (Join-Path $SourceFolder "manifest.csv")

foreach ($entry in $manifest) {
    $gzPath = Join-Path $SourceFolder $entry.File
    $devRef = $entry.Image   # e.g. 192.168.10.143:80/aspireecheck/nibank-api:latest -- the exact tag docker load restores it under

    Write-Host "==> Loading $($entry.File)" -ForegroundColor Cyan
    docker load -i $gzPath
    if ($LASTEXITCODE -ne 0) { throw "docker load failed for $($entry.File)" }

    $imageNameAndTag = ($devRef -split '/')[-1]   # e.g. nibank-api:latest
    $targetRef = "$TargetRegistryPrefix$imageNameAndTag"

    Write-Host "==> Tagging $devRef as $targetRef" -ForegroundColor Cyan
    docker tag $devRef $targetRef
    if ($LASTEXITCODE -ne 0) { throw "docker tag failed for $devRef -> $targetRef" }

    Write-Host "==> Pushing $targetRef" -ForegroundColor Cyan
    docker push $targetRef
    if ($LASTEXITCODE -ne 0) { throw "docker push failed for $targetRef" }
}

Write-Host ""
Write-Host "Done. $($manifest.Count) images restored to $TargetRegistryPrefix" -ForegroundColor Green
Write-Host "Remember to update the target site's .env *_IMAGE values to this registry prefix before deploying there." -ForegroundColor Yellow
