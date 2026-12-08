<#
Mirrors docker.io/library/redis:8.6 into Harbor so the "cache" service no
longer depends on Swarm nodes reaching Docker Hub directly. Run this ONCE
(re-run only if you bump the Redis version later).

Must be run from a machine that CAN reach Docker Hub (this dev machine
already pulled this image for local Aspire runs, so it's likely cached
locally already -- the pull below is a no-op in that case).
#>

$ErrorActionPreference = "Stop"

$RegistryPrefix = "192.168.10.143:80/aspireecheck/"
$SourceImage = "docker.io/library/redis:8.6"
$TargetImage = "${RegistryPrefix}redis:8.6"

Write-Host "==> Pulling $SourceImage" -ForegroundColor Cyan
docker pull $SourceImage
if ($LASTEXITCODE -ne 0) { throw "docker pull failed for $SourceImage" }

Write-Host "==> Tagging as $TargetImage" -ForegroundColor Cyan
docker tag $SourceImage $TargetImage
if ($LASTEXITCODE -ne 0) { throw "docker tag failed for $TargetImage" }

Write-Host "==> Pushing $TargetImage" -ForegroundColor Cyan
docker push $TargetImage
if ($LASTEXITCODE -ne 0) { throw "docker push failed for $TargetImage" }

Write-Host "Done. CACHE_IMAGE in .env already points at $TargetImage." -ForegroundColor Green
