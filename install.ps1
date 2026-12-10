<#
  Yata Notch (fork) - one-paste installer and updater for Windows 10/11 x64.

  Paste into PowerShell (no admin needed):
    irm https://raw.githubusercontent.com/flickzman/yata/system-stats/install.ps1 | iex

  Latest code instead of the latest release (installs the .NET SDK and Git, then builds):
    & ([scriptblock]::Create((irm https://raw.githubusercontent.com/flickzman/yata/system-stats/install.ps1))) -FromSource

  Run it again any time to update. Your settings and data in %LOCALAPPDATA%\Yata are kept.
#>
param(
    [switch]$FromSource,   # build the system-stats branch instead of downloading the release
    [switch]$NoLaunch,     # don't start Yata at the end
    [switch]$NoLogonTask   # don't create the "Yata Notch" sign-in task
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'   # Invoke-WebRequest is much faster without the progress bar
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$Repo    = 'flickzman/yata'
$Branch  = 'system-stats'
$Root    = Join-Path $env:LOCALAPPDATA 'YataFork'
$AppDir  = Join-Path $Root 'app'
$SrcDir  = Join-Path $Root 'src'
$DataDir = Join-Path $env:LOCALAPPDATA 'Yata'
$Exe     = Join-Path $AppDir 'Yata.exe'

function Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Ok($msg)   { Write-Host "    $msg" -ForegroundColor Green }
function Note($msg) { Write-Host "    $msg" -ForegroundColor Yellow }

function Update-SessionPath {
    $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' +
                [Environment]::GetEnvironmentVariable('Path', 'User')
}

function Install-WithWinget($id, $what) {
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
        throw "$what is missing and winget isn't available. Install 'App Installer' from the Microsoft Store, then run this again."
    }
    Note "Installing $what with winget (Windows may ask for permission)..."
    winget install --id $id -e --accept-source-agreements --accept-package-agreements --disable-interactivity
    if ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne -1978335189) {   # -1978335189 = already installed
        throw "winget couldn't install $what (exit code $LASTEXITCODE)."
    }
    Update-SessionPath
}

function Test-DotnetShared($framework, $major) {
    $dirs = @("$env:ProgramFiles\dotnet\shared\$framework", "$env:LOCALAPPDATA\Microsoft\dotnet\shared\$framework")
    foreach ($d in $dirs) {
        if (Get-ChildItem $d -Directory -Filter "$major.*" -ErrorAction SilentlyContinue) { return $true }
    }
    return $false
}

function Stop-Yata {
    $p = Get-Process Yata -ErrorAction SilentlyContinue
    if (-not $p) { return }
    Note 'Closing the running Yata...'
    try { $p | Stop-Process -Force -ErrorAction Stop } catch {
        throw 'Couldn''t close Yata. Quit it from its tray icon (right-click -> Quit), then run this again.'
    }
    Start-Sleep -Seconds 2
}

# --- 0. Checks -------------------------------------------------------------------------------
Write-Host 'Yata Notch (fork) installer' -ForegroundColor Magenta
if (-not [Environment]::Is64BitOperatingSystem) { throw 'Yata needs 64-bit Windows.' }
if ([Environment]::OSVersion.Version.Build -lt 19041) { throw 'Yata needs Windows 10 version 2004 (build 19041) or newer.' }
if ($env:LOCALAPPDATA -like '*\Packages\*' -or (Get-Process -Id $PID).Path -like '*\WindowsApps\*') {
    Note 'This shell looks sandboxed (an app-packaged terminal). If Yata later loses its files, run this from a normal PowerShell window.'
}
New-Item -ItemType Directory -Force $Root | Out-Null

if ($FromSource) {
    # --- 1a. Build from source -------------------------------------------------------------------
    Step 'Checking the .NET 10 SDK'
    Update-SessionPath
    $hasSdk = (Get-Command dotnet -ErrorAction SilentlyContinue) -and (dotnet --list-sdks 2>$null | Select-String '^10\.')
    if (-not $hasSdk) { Install-WithWinget 'Microsoft.DotNet.SDK.10' '.NET 10 SDK' }
    Ok 'OK'

    Step 'Checking Git'
    if (-not (Get-Command git -ErrorAction SilentlyContinue)) { Install-WithWinget 'Git.Git' 'Git' }
    Ok 'OK'

    Step "Getting the source ($Branch)"
    if (Test-Path (Join-Path $SrcDir '.git')) {
        git -C $SrcDir fetch -q origin $Branch
        git -C $SrcDir checkout -q $Branch
        git -C $SrcDir pull -q --ff-only origin $Branch
    } else {
        git clone -q -b $Branch "https://github.com/$Repo.git" $SrcDir
    }
    if ($LASTEXITCODE -ne 0) { throw 'git failed; see the message above.' }
    Ok (git -C $SrcDir log -1 --format='%h %s')

    Step 'Building (takes a minute the first time)'
    Stop-Yata
    dotnet publish (Join-Path $SrcDir 'src\Yata\Yata.csproj') -c Release -o $AppDir --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw 'The build failed; see the errors above.' }
    Ok "Built into $AppDir"
}
else {
    # --- 1b. Download the latest release ---------------------------------------------------------
    Step 'Checking the .NET 10 Desktop Runtime'
    if (-not (Test-DotnetShared 'Microsoft.WindowsDesktop.App' 10)) {
        Install-WithWinget 'Microsoft.DotNet.DesktopRuntime.10' '.NET 10 Desktop Runtime'
    }
    Ok 'OK'

    Step 'Finding the latest release'
    $rel = Invoke-RestMethod "https://api.github.com/repos/$Repo/releases/latest" -Headers @{ 'User-Agent' = 'yata-fork-installer' }
    $zipAsset = $rel.assets | Where-Object name -like '*win-x64.zip' | Select-Object -First 1
    $sumAsset = $rel.assets | Where-Object name -eq 'SHA256SUMS.txt' | Select-Object -First 1
    if (-not $zipAsset) { throw "Release $($rel.tag_name) has no win-x64 zip. Try again with -FromSource." }
    # No checksum, no install: a download that can't be checked isn't run.
    if (-not $sumAsset) { throw "Release $($rel.tag_name) has no SHA256SUMS.txt, so the download can't be checked. Not installing; try again with -FromSource." }
    Ok "$($rel.tag_name): $($zipAsset.name)"

    Step 'Downloading and checking'
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ("yata-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force $tmp | Out-Null
    try {
        $zip = Join-Path $tmp $zipAsset.name
        Invoke-WebRequest $zipAsset.browser_download_url -OutFile $zip -UseBasicParsing
        $raw = (Invoke-WebRequest $sumAsset.browser_download_url -UseBasicParsing).Content
        $sums = if ($raw -is [byte[]]) { [Text.Encoding]::UTF8.GetString($raw) } else { [string]$raw }
        $line = $sums -split "`r?`n" | Where-Object { $_ -match [regex]::Escape($zipAsset.name) } | Select-Object -First 1
        $expected = ($line -split '\s+')[0]
        $actual = (Get-FileHash $zip -Algorithm SHA256).Hash
        if (-not $expected -or $expected -ne $actual) { throw "Checksum mismatch for $($zipAsset.name). Not installing." }
        Ok 'SHA-256 matches'

        $unz = Join-Path $tmp 'unzipped'
        Expand-Archive $zip $unz -Force
        Stop-Yata
        New-Item -ItemType Directory -Force $AppDir | Out-Null
        Copy-Item (Join-Path $unz '*') $AppDir -Recurse -Force
        Get-ChildItem $AppDir -Recurse -File | Unblock-File
        Ok "Installed into $AppDir"
    } finally {
        Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
    }
}

if (-not (Test-Path $Exe)) { throw "Yata.exe wasn't found in $AppDir." }

# --- 2. Start Menu shortcut ----------------------------------------------------------------------
Step 'Start Menu shortcut'
$lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'Yata.lnk'
$s = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
$s.TargetPath = $Exe
$s.WorkingDirectory = $AppDir
$s.Description = 'Yata Notch (fork)'
$s.Save()
Ok $lnk

# --- 3. Start at sign-in ---------------------------------------------------------------------------
# A Task Scheduler logon task starts Yata before the Run-key startup apps, so the notch is the
# first thing up. Yata is single-instance, so this is harmless next to "Start with Windows".
$TaskName = 'Yata Notch'
$hasTask = $false
if (-not $NoLogonTask) {
    Step 'Start at sign-in (Task Scheduler)'
    try {
        $user = "$env:USERDOMAIN\$env:USERNAME"
        $action = New-ScheduledTaskAction -Execute $Exe -Argument '--autostart' -WorkingDirectory $AppDir
        $trigger = New-ScheduledTaskTrigger -AtLogOn -User $user
        $settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew `
            -Priority 4 -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable
        $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
        Register-ScheduledTask -TaskName $TaskName -Description 'Starts Yata Notch (fork) at sign-in, before other startup apps.' `
            -Action $action -Trigger $trigger -Settings $settings -Principal $principal -Force | Out-Null
        $hasTask = $true
        Ok "Task '$TaskName' starts Yata every time you sign in."
    } catch {
        Note "Couldn't create the sign-in task ($($_.Exception.Message))."
        Note 'Use Settings -> "Start with Windows" in Yata instead.'
    }
}

# --- 4. Google key (optional) ------------------------------------------------------------------
Step 'Google Calendar / Tasks key'
$keyDest = Join-Path $DataDir 'google-client.json'
if (Test-Path $keyDest) {
    Ok 'Already set up.'
} else {
    $downloads = Join-Path $env:USERPROFILE 'Downloads'
    $candidates = @(Get-ChildItem $downloads -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -eq 'google-client.json' -or $_.Name -like 'client_secret_*.json' } |
        Sort-Object LastWriteTime -Descending)
    $key = $null
    foreach ($c in $candidates) {
        try { if ((Get-Content $c.FullName -Raw | ConvertFrom-Json).installed) { $key = $c; break } } catch { }
    }
    if ($key) {
        New-Item -ItemType Directory -Force $DataDir | Out-Null
        Copy-Item $key.FullName $keyDest
        Ok "Copied $($key.Name) from Downloads."
    } else {
        Note 'None found. Calendar/Tasks need a google-client.json (ask whoever shared Yata with you,'
        Note 'or make your own: docs/GOOGLE-CALENDAR-SETUP.md). Put it in Downloads and run this again,'
        Note "or copy it to $keyDest and restart Yata."
    }
}

# --- 5. Launch -----------------------------------------------------------------------------------
if (-not $NoLaunch) {
    Step 'Starting Yata'
    Stop-Yata
    # Through the task when there is one: it runs outside any sandboxed terminal (e.g. an app-packaged one).
    if ($hasTask) { Start-ScheduledTask -TaskName $TaskName } else { Start-Process $Exe }
    Ok 'Running. Look at the top of your screen.'
}

$startStep = if ($hasTask) { 'Yata now starts by itself at sign-in (task "Yata Notch"); no need for "Start with Windows".' }
             else { 'Tray icon (double-click) -> Settings -> turn on "Start with Windows".' }
Write-Host @"

Done. Next steps:
  1. $startStep
  2. Settings -> Updates: keep "New version notice" OFF (it would replace this fork with the official app).
  3. Google: Settings -> Google -> Connect with Google. On "Google hasn't verified this app"
     click Advanced -> Go to Yata (unsafe) -> Allow. Then pick calendars and a task list.

To update later, paste the same line again.
"@ -ForegroundColor Magenta
