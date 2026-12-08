<#
Tags and pushes the 5 custom images that already exist locally (built earlier by
Aspire's own `dotnet run -- --publisher docker-compose` step) but were never
pushed to Harbor, because Harbor didn't exist yet at that point.

Does NOT rebuild anything -- it assumes these local images are already current.
If one of them is missing locally, or you've since changed that project's source
and need a fresh build, rebuild it via the Aspire AppHost publish step first:
    dotnet run --project AspireECheck.AppHost -- --publisher docker-compose --output-path aspire-output

Run from PowerShell at the solution root, same folder as rebuild-updated-images.ps1.
#>

$ErrorActionPreference = "Stop"

# Must match $RegistryPrefix in rebuild-updated-images.ps1
$RegistryPrefix = "192.168.10.143:80/aspireecheck/"
$Tag = "latest"

# Local tag -> image name, taken straight from aspire-output/.env
$images = @(
    "apiservice",
    "niecheck-api",
    "blazornicheck",
    "apitestclientblazor",
    "webfrontend"
)

foreach ($img in $images) {
    $local  = "${img}:$Tag"
    $remote = "$RegistryPrefix${img}:$Tag"

    Write-Host "==> Tagging $local as $remote" -ForegroundColor Cyan
    docker tag $local $remote
    if ($LASTEXITCODE -ne 0) { throw "docker tag failed for $local -- does the local image exist? Run 'docker images' to check, or rebuild it via the AppHost publish step." }

    Write-Host "==> Pushing $remote" -ForegroundColor Cyan
    docker push $remote
    if ($LASTEXITCODE -ne 0) { throw "docker push failed for $remote" }
}

Write-Host "Done. All 5 remaining images pushed to Harbor." -ForegroundColor Green
Write-Host "Combined with nibank-api, niadminv1-api, and scheduler, all 8 custom images referenced in docker-stack.swarm.yml are now in Harbor (cache uses the public redis:8.6 image and needs no push)." -ForegroundColor Green
