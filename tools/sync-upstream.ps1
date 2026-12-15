# Fork only: brings this checkout up to date and rebuilds the Yata that runs from it.
# Branches (see .github/workflows/sync-upstream.yml): main = akaneni/yata's main, untouched;
# lab = main plus this fork's additions, where the work happens; system-stats = old name of lab.
#
#   ./tools/sync-upstream.ps1            Pull lab from the fork (where the daily "Sync upstream" workflow
#                                        merges akaneni/yata's main), rebuild bin\Release and restart Yata
#                                        through its "Yata Notch" scheduled task. Nothing to pull: no rebuild.
#   ./tools/sync-upstream.ps1 -Merge     Also merge akaneni/yata's main here (for when the workflow hit
#                                        conflicts). Stops at a conflict, to be resolved and committed by hand.
#   ./tools/sync-upstream.ps1 -Mine      List lab's own commits that akaneni/yata doesn't have yet.
#   -Force                               Rebuild even when nothing changed.
param([switch]$Merge, [switch]$Mine, [switch]$Force)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$branch = "lab"
$alias = "system-stats"
Set-Location $root

if (-not (git remote | Select-String -Quiet '^upstream$')) {
    git remote add upstream https://github.com/akaneni/yata.git
}
git fetch origin --quiet
git fetch upstream --quiet
# The local main follows the mirror (moved without checking it out; only ever fast-forwards).
if ((git branch --show-current) -ne "main" -and (git rev-parse --verify --quiet main)) {
    git merge-base --is-ancestor main upstream/main
    if ($LASTEXITCODE -eq 0) { git branch -f main upstream/main | Out-Null }
}

if ($Mine) {
    # A fork commit counts as upstream when upstream has a commit with the same title (a merged PR)
    # or the same patch (a cherry-pick).
    $titles = @{}; git log upstream/main --no-merges --format=%s | ForEach-Object { $titles[$_] = $true }
    $patches = @{}
    git log -p upstream/main --no-merges -n 400 | git patch-id --stable |
        ForEach-Object { $patches[$_.Split(' ')[0]] = $true }
    git log "upstream/main..$branch" --no-merges --reverse --format="%H %s" | ForEach-Object {
        $hash, $title = $_ -split ' ', 2
        $id = (git show $hash | git patch-id --stable) -split ' ' | Select-Object -First 1
        if (-not $titles[$title] -and -not $patches[$id]) { "$($hash.Substring(0, 7)) $title" }
    }
    return
}

if ((git branch --show-current) -ne $branch) { throw "Check out $branch first." }
if (git status --porcelain --untracked-files=no) { throw "Uncommitted changes: commit or set them aside first." }

$before = git rev-parse HEAD
git merge --ff-only --quiet "origin/$branch"
if ($LASTEXITCODE -ne 0) { throw "Local $branch has diverged from origin/${branch}: merge it by hand." }

if ($Merge) {
    $new = git log --oneline --no-merges HEAD..upstream/main
    if ($new) {
        Write-Host "New in akaneni/yata main:"; $new | ForEach-Object { Write-Host "  $_" }
        git merge --no-edit -m "Merge upstream main into lab" upstream/main
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Conflicts in:" -ForegroundColor Yellow
            git diff --name-only --diff-filter=U | ForEach-Object { Write-Host "  $_" }
            Write-Host "Resolve them, commit, push, then run this again with -Force."
            exit 1
        }
    } else { Write-Host "Already has everything in akaneni/yata main." }
}

if ((git rev-parse HEAD) -eq $before -and -not $Force) {
    Write-Host "Nothing new; Yata left as it is."
    return
}

Write-Host "Testing..."
dotnet test tests\Yata.Tests -v q --nologo | Select-String -Pattern "Passed!|Failed!| error "
if ($LASTEXITCODE -ne 0) { throw "Tests failed: Yata left as it is." }

Get-Process Yata -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep 1
dotnet build src\Yata\Yata.csproj -c Release -v q --nologo | Select-String -Pattern "Build succeeded| error "
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
# Through the task, so Yata never starts as a child of this shell (or of an app's sandboxed AppData).
Start-ScheduledTask -TaskName "Yata Notch"
if ($Merge -and (git rev-parse HEAD) -ne (git rev-parse "origin/$branch")) {
    git push origin $branch "${branch}:refs/heads/$alias"
}
Write-Host "Yata $((Select-String src\Yata\Yata.csproj -Pattern '<Version>(.*)</Version>').Matches[0].Groups[1].Value) rebuilt and restarted."
