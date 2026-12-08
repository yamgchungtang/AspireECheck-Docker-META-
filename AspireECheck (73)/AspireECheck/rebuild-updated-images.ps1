<#
Rebuild just the images whose source changed in the scheduler-extraction work:
  - nibank-api     (NIBankECheck.csproj)          -- .NET SDK container publish
  - niadminv1-api  (NIAdminV1.csproj)              -- .NET SDK container publish
  - scheduler      (InternalScheduler\Dockerfile)  -- brand new image, plain docker build

Run from PowerShell at the solution root (same folder as AspireECheck.sln / this script).
cache, apiservice, niecheck-api, blazornicheck, apitestclientblazor, webfrontend are
UNCHANGED this round and are intentionally not rebuilt here.
#>

$ErrorActionPreference = "Stop"

# Set this once Harbor is live, e.g. "harbor.yourbank.local/aspireecheck/".
# Leave "" to build local-only tags matching the current .env (nibank-api:latest, etc.)
# for single-node/manual testing -- in that case the tag/push block below is skipped.
$RegistryPrefix = "192.168.10.143:80/aspireecheck/"
$Tag = "latest"

function Build-DotnetContainer {
    param([string]$ProjectPath, [string]$ImageName)

    Write-Host "==> Building $ImageName from $ProjectPath" -ForegroundColor Cyan
    dotnet publish $ProjectPath `
        -c Release `
        --os linux --arch x64 `
        /t:PublishContainer `
        -p:ContainerImageName=$ImageName `
        -p:ContainerImageTag=$Tag
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $ProjectPath" }
}

Build-DotnetContainer -ProjectPath ".\NIBankECheck\NIBankECheck\NIBankECheck.csproj" -ImageName "nibank-api"
Build-DotnetContainer -ProjectPath ".\NIAdminV1\NIAdminV1\NIAdminV1.csproj" -ImageName "niadminv1-api"

Write-Host "==> Building scheduler from .\InternalScheduler\Dockerfile" -ForegroundColor Cyan
docker build -t "scheduler:$Tag" .\InternalScheduler
if ($LASTEXITCODE -ne 0) { throw "docker build failed for scheduler" }

if ($RegistryPrefix -ne "") {
    foreach ($img in @("nibank-api", "niadminv1-api", "scheduler")) {
        $local  = "${img}:$Tag"
        $remote = "$RegistryPrefix${img}:$Tag"
        Write-Host "==> Tagging $local as $remote" -ForegroundColor Cyan
        docker tag $local $remote
        Write-Host "==> Pushing $remote" -ForegroundColor Cyan
        docker push $remote
        if ($LASTEXITCODE -ne 0) { throw "docker push failed for $remote" }
    }
    Write-Host "Done. Point NIBANK_API_IMAGE / NIADMINV1_API_IMAGE / SCHEDULER_IMAGE in .env at the '$RegistryPrefix' tags before 'docker stack deploy'." -ForegroundColor Green
} else {
    Write-Host "Done. Built locally only: nibank-api:$Tag, niadminv1-api:$Tag, scheduler:$Tag." -ForegroundColor Green
    Write-Host "No registry configured in this script -- each Swarm node pulls images itself, so these local tags are NOT enough for a multi-node deploy. Set `$RegistryPrefix above (or tag/push manually) once Harbor is reachable." -ForegroundColor Yellow
}
