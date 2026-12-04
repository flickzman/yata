# Yata Notch (fork): user manual

This manual covers the [flickzman/yata](https://github.com/flickzman/yata) fork, branch `system-stats`. It has three parts. Read the one that fits you:

| Part | For | What's in it |
|---|---|---|
| [1. Basic](#1-basic-user) | Everyone | Install, the notch, the tabs, everyday use |
| [2. Advanced](#2-advanced-user) | Power users | Every setting, hiding rules, files, updating, troubleshooting |
| [3. AI agents](#3-for-ai-agents) | Claude Code, Codex, Cursor and similar | Exact install/update steps, paths, checks, pitfalls |

Google Calendar and Tasks have their own guide: **[GOOGLE-CALENDAR-SETUP.md](GOOGLE-CALENDAR-SETUP.md)**.

---

## 1. Basic user

### 1.1 What Yata is

A black pill at the top centre of your screen, right under the camera. When closed, it shows the time, the weather, and your CPU and RAM use. Hover over it and it opens into a small panel: music player, calendar, focus timer, water, tasks and a file shelf. When a song starts, the closed pill shows the song for 5 seconds and then goes back to the clock.

```
 ☀ 18°        10:02        CPU 18%  RAM 44%      ← closed, nothing playing
 [cover]  Song title or lyric line  ▂▅▃        ← the first 5 s of a song
```

### 1.2 Install (the easy way)

You need Windows 10 (version 2004 or newer) or Windows 11, 64-bit. You don't need administrator rights.

**Quickest: one paste.** Open PowerShell (Win+R → `powershell` → Enter) and paste:

```powershell
irm https://raw.githubusercontent.com/flickzman/yata/system-stats/install.ps1 | iex
```

It installs everything it needs, adds Yata to the Start Menu, sets it to start first when you sign in (a Task Scheduler task, see §2.5) and starts it. If you received a Google key file, put it in your Downloads folder first and it's picked up automatically. Paste the same line again to update. Add `-FromSource` to build the latest code instead (see the [README](../README.md#install-this-fork) for that form).

**If you have Claude Code** (or another AI coding agent), paste this one line into it:

```text
Install my friend's Yata Notch fork on this Windows PC: if `dotnet --list-sdks` shows no 10.x SDK, install it with `winget install --id Microsoft.DotNet.SDK.10 -e --accept-source-agreements --accept-package-agreements`; then clone https://github.com/flickzman/yata.git (branch system-stats) into %LOCALAPPDATA%\YataFork\src (or git pull if it already exists), stop any running Yata.exe, run `dotnet publish src\Yata\Yata.csproj -c Release -o %LOCALAPPDATA%\YataFork\app` from the clone, create a Start Menu shortcut named "Yata" pointing to %LOCALAPPDATA%\YataFork\app\Yata.exe, launch it, and tell me to turn on "Start with Windows" in Yata's Settings (tray icon).
```

**Without an agent**, open PowerShell and run these four lines one at a time:

```powershell
winget install --id Microsoft.DotNet.SDK.10 -e
git clone -b system-stats https://github.com/flickzman/yata.git "$env:LOCALAPPDATA\YataFork\src"
dotnet publish "$env:LOCALAPPDATA\YataFork\src\src\Yata\Yata.csproj" -c Release -o "$env:LOCALAPPDATA\YataFork\app"
& "$env:LOCALAPPDATA\YataFork\app\Yata.exe"
```

If `git` isn't found, install it first with `winget install --id Git.Git -e`, then open a new PowerShell window.

### 1.3 First steps

1. Find the Yata icon (a small raven) in the tray, at the bottom right next to the clock. You may need to click **^** to see it.
2. Double-click it to open **Settings**.
3. Turn on **Start with Windows** (in General).
4. Optional: in **Weather**, type your city and pick it from the list.
5. Optional: connect Google Calendar. See [GOOGLE-CALENDAR-SETUP.md](GOOGLE-CALENDAR-SETUP.md).

### 1.4 Using the notch

- **Open it**: move the mouse to the top of the screen, onto the pill. Or press **Ctrl+Alt+Y** from anywhere.
- **Close it**: move the mouse away, or press Ctrl+Alt+Y again.
- **Tabs** along the open notch:

| Tab | What you do there |
|---|---|
| Media | See the song, skip, pause, seek. Lyrics scroll underneath; click a line to jump to it. Works with Spotify, YouTube in a browser and any app that shows in Windows' media controls. |
| Calendar | A month grid. Today is filled white, and days with events have a dot. Click a day to see its events. ▲▼ or the mouse wheel changes month; click the month name to come back to today. **Join** opens Meet, Zoom or Teams calls. |
| Focus | A Pomodoro timer: 25 minutes of work, then a 5-minute break. **Start**, **Pause**, **Stop**. |
| Water | Click **+250 ml** each time you drink. |
| Tasks | Type a task and press Enter. Put a time at the end ("Call Ana 15:30") to get a reminder. |
| Shelf | Drag files onto the notch to keep them handy, and drag them back out into any app. |

### 1.5 Adding a calendar event

In the Calendar tab, click the day you want, type in the box under its events and press **Enter**:

| You type | You get |
|---|---|
| `18:30 Gym` | 18:30–19:30 (one hour by default) |
| `18h Gym` or `9.15 Dentist` | Other ways to write the time |
| `9-11 Class` | 9:00–11:00 |
| `22-1 Party` | Ends at 1:00 the next day |
| `Mum's birthday` | All day |

The first time, Google asks in your browser whether Yata may add events. Click **Allow**.

### 1.6 Everyday behaviour you'll notice

- **The notch hides over maximised windows** (a full-size browser, an editor) so it doesn't cover tabs. It comes back when you restore or minimise that window. It also hides in full screen (videos, games).
- **It isn't captured** in screen shares, recordings or screenshots, so others never see your meetings or tasks.
- **Notices** (volume, Caps Lock, battery, charger, headphones) appear in the closed pill for a moment.
- **Yata the raven** perches in the notch when you're away, naps after 10 minutes, and brings a summary when you're back.
- **Hide Yata** (tray menu) takes the notch off screen until you click it again, which is handy for presentations.
- **Quit**: right-click the tray icon → **Quit**.

---

## 2. Advanced user

### 2.1 Settings reference

Open Settings with the gear in the notch, the tray menu or a double-click on the tray icon. Changes apply immediately.

| Section | Setting | Notes |
|---|---|---|
| General | Language | Follows Windows by default (Portuguese or English). |
| | Start with Windows | Adds Yata to your user's startup apps. |
| | Display | Which monitor the notch sits on. |
| | Hotkey / Mic hotkey | Ctrl+Alt+Y to toggle the notch. Ctrl+Alt+M (off by default) mutes the microphone system-wide. Ctrl+Alt+J (off by default) jumps to the activity that needs you. |
| | Hide in full screen | Videos, games, presentations. |
| | **Hide when an app is maximized** (fork) | On by default. |
| | **Show over these apps** (fork) | Exceptions: the notch stays visible over these programs even when they're maximised or full screen. Type `code`, `spotify.exe` or a full path (all forms work), or click one under *Seen maximized*. |
| | Hide from screen capture | On by default. |
| | Open on hover after | Hover delay. The fork's default is 60 ms. |
| | Calm motion | Gentler springs. With Windows animations off, the notch snaps instantly anyway. |
| | Accent | Album-art colour, or black and white. |
| Updates | New version notice | **Keep it off in this fork.** It checks the *official* releases, and *Update and restart* would replace the fork with the official app. |
| Media | Lyrics | Lookup on LRCLIB, sending only artist, title and length. |
| Google | Connect with Google | See [GOOGLE-CALENDAR-SETUP.md](GOOGLE-CALENDAR-SETUP.md). After connecting, choose which calendars to show and which task list to sync. |
| Calendar | Remind before / next event in compact | Meeting notices and the "Standup in 8 min" line. |
| Tasks | Task list, Sync now | Google Tasks two-way sync. |
| **System** (fork) | Show system stats | CPU/RAM in the closed pill; open with nothing playing for `CPU · GPU · RAM · Standby`. |
| Weather | Show weather, city, rain alerts | Open-Meteo, with no key and no account. |
| Notices | Sounds, quiet during calls, each notice type | |
| Focus | Lengths, sessions per cycle, daily goal, pause when away | |
| Water | Goal, cup size, reminders | |
| Yata | Companion behaviour | Ambient mode, nap and "while you were away". |
| Activities / AI agents | Activities from other programs; Claude Code / Cursor / Codex hooks | See §2.6. |

### 2.2 What the closed pill shows, by priority

1. A **notice** (volume, battery…), shown briefly.
2. **Media**, for **5 s** when a song starts (play, resume or track change), then it gives way.
3. An **upcoming event** in the 15 minutes before it ("Standup in 8 min").
4. The **focus countdown** while a Pomodoro runs.
5. Otherwise: **weather (left) · clock · CPU/RAM (right)**. With stats off, it shows the clock and weather; with weather off, the clock and stats.

The open notch always shows the full player while something is playing.

A **bubble** (a second small pill beside the notch) carries what doesn't fit, such as the meeting or focus countdown during the music peek, or activities from other programs.

### 2.3 Files and folders

| Path | What |
|---|---|
| `%LOCALAPPDATA%\YataFork\src` | Source clone (branch `system-stats`) |
| `%LOCALAPPDATA%\YataFork\app\Yata.exe` | The app (and `yata-cli.exe`) |
| `%LOCALAPPDATA%\Yata\data.json` | Tasks, water, focus history, shelf, all settings |
| `%LOCALAPPDATA%\Yata\google-client.json` | Your Google OAuth client (fork feature: no rebuild needed) |
| `%LOCALAPPDATA%\Yata\google.dat` | Google access, encrypted with Windows DPAPI (only your user can read it) |
| `%LOCALAPPDATA%\Yata\lyrics\` | Lyrics cache |
| `%LOCALAPPDATA%\Yata\logs\` | Diagnostic log, kept 7 days (no songs, tasks, events or accounts) |

The data folder is shared with the official app, so switching between the two keeps everything.

### 2.4 Updating

```powershell
git -C "$env:LOCALAPPDATA\YataFork\src" pull
Stop-Process -Name Yata -ErrorAction SilentlyContinue
dotnet publish "$env:LOCALAPPDATA\YataFork\src\src\Yata\Yata.csproj" -c Release -o "$env:LOCALAPPDATA\YataFork\app"
& "$env:LOCALAPPDATA\YataFork\app\Yata.exe"
```

Or paste the one-line install into your agent again; it pulls when the clone already exists.

### 2.5 Launch first at logon (optional)

**Start with Windows** is enough for most people. To have Yata start before other startup apps, use a Task Scheduler task instead (then turn **Start with Windows** off, so it doesn't start twice):

```powershell
$exe = "$env:LOCALAPPDATA\YataFork\app\Yata.exe"
$action = New-ScheduledTaskAction -Execute $exe -Argument "--autostart"
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME
$settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit 0 -MultipleInstances IgnoreNew -Priority 4 -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
Register-ScheduledTask -TaskName "Yata Notch" -Action $action -Trigger $trigger -Settings $settings -RunLevel Limited
```

You can start it any time with `Start-ScheduledTask -TaskName "Yata Notch"`.

### 2.6 Activities and AI agents

Any script can put a progress pill beside the notch:

```powershell
yata-cli activity set build --title "Build" --text "compiling" --progress 40% --icon code
yata-cli activity done build --title "Build" --text "ok"
```

`yata-cli.exe` is in `%LOCALAPPDATA%\YataFork\app`; add that folder to PATH to call it from anywhere. **Settings → AI agents** adds hooks so Claude Code, Cursor and Codex show *working / waiting for you / done*. The README has the [full reference](../README.md#activities).

### 2.7 Command-line options

| Option | Effect |
|---|---|
| `--autostart` | Used by startup entries |
| `--demo` | Plays every state in about 30 s |
| `--show <tab> <seconds>` | Opens the notch on `focus`, `water`, `tasks`, `shelf`, `calendar` or `media` (for previews and screenshots) |

### 2.8 Troubleshooting

| Symptom | Fix |
|---|---|
| Notch not visible | A maximised or full-screen window is in front (by design). Restore it, or add the app under **Show over these apps**. Check that **Hide Yata** isn't active in the tray menu. |
| The clock looks cut off or half the pill is empty | You're on an old build; update (§2.4). |
| "This build was compiled without Google credentials" | `google-client.json` is missing from `%LOCALAPPDATA%\Yata`. See the Google guide. |
| "Access blocked … 403" when connecting Google | The Google Cloud app is in *Testing*. Publish it, or add your account as a test user. |
| No song shown | The player must use Windows media controls. Check that it shows in the volume flyout. |
| No weather | Settings → Weather: turn it on and pick a city from the list (typing the name isn't enough). |
| Build fails: "file is being used by another process" | Quit Yata from the tray first. |
| No GPU in the stats line | That GPU's driver doesn't expose the "GPU Engine" performance counters, so Yata leaves GPU out. |

---

## 3. For AI agents

Instructions for an AI coding agent installing or maintaining this fork for a user. Run commands on the user's Windows PC in PowerShell.

### 3.1 Install (idempotent)

```powershell
# 1. .NET 10 SDK
if (-not (dotnet --list-sdks 2>$null | Select-String '^10\.')) {
  winget install --id Microsoft.DotNet.SDK.10 -e --accept-source-agreements --accept-package-agreements
}
# 2. Source
$src = "$env:LOCALAPPDATA\YataFork\src"
if (Test-Path "$src\.git") { git -C $src pull --ff-only } else { git clone -b system-stats https://github.com/flickzman/yata.git $src }
# 3. Build (stop the running app first, or the copy fails)
Stop-Process -Name Yata -ErrorAction SilentlyContinue
dotnet publish "$src\src\Yata\Yata.csproj" -c Release -o "$env:LOCALAPPDATA\YataFork\app"
# 4. Start Menu shortcut
$lnk = "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Yata.lnk"
$s = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk); $s.TargetPath = "$env:LOCALAPPDATA\YataFork\app\Yata.exe"; $s.Save()
```

Then launch Yata (see §3.3 for the right way) and tell the user to turn on **Start with Windows** in Settings (tray icon), or create the logon task from §2.5.

### 3.2 Verify

- `Get-Process Yata` returns one process.
- `%LOCALAPPDATA%\Yata\logs\` gets a new log file for today.
- Ask the user to look at the top of the screen. The notch hides while a maximised window is in front, so a screenshot from a script may not show it.

### 3.3 Pitfalls

- **Sandboxed agent shells (MSIX apps, such as the Claude desktop app on Windows).** Processes launched from the agent's shell may have `%LOCALAPPDATA%` writes redirected into the agent's package folder (`%LOCALAPPDATA%\Packages\<agent>\LocalCache\Local\Yata`). The shell then sees a merged view, so the real folder *looks* right when it isn't. Symptoms: Google works when you launch Yata, then shows *"compiled without Google credentials"* after a reboot.
  - Launch Yata through a scheduled task (`Start-ScheduledTask -TaskName "Yata Notch"`, §2.5) or ask the user to start it from the Start Menu, not with `Start-Process` from your shell.
  - To write `google-client.json` into the real folder, do it from a temporary scheduled task, or have the user copy the file.
- **Never print or commit** the contents of `google-client.json` (it holds the OAuth client secret) or `google.dat`.
- **Don't sign in or click Allow for the user.** Google sign-in and consent screens are theirs to complete.
- **Keep "New version notice" off.** It would install the official app over the fork.
- **Don't run `dotnet run` for the user's daily install.** Use `publish` to `%LOCALAPPDATA%\YataFork\app`.
- The data folder `%LOCALAPPDATA%\Yata` is shared with the official app. Don't delete it when reinstalling.

### 3.4 Google Calendar for the user

Follow [GOOGLE-CALENDAR-SETUP.md](GOOGLE-CALENDAR-SETUP.md). The user does the Google Cloud Console clicks. Your part is placing the JSON file at `%LOCALAPPDATA%\Yata\google-client.json` (mind §3.3) and restarting Yata. The user then clicks **Settings → Google → Connect with Google**.

### 3.5 Developing on the fork

```powershell
dotnet build -c Release -warnaserror   # CI's build; warnings fail it
dotnet test -c Release                 # xUnit, no network
./tools/make-shots.ps1 -Languages en -OutDir out\shots -SiteDir out\site   # renders every state to PNG in a throwaway profile
```

- Interface text goes in **both** `src/Yata/Strings.resx` and `Strings.pt-BR.resx`; a test enforces key parity.
- Quit the running Yata before building, because the exe is locked while it runs.
- The closed-pill layout lives in `MainWindow.xaml.cs` (`UpdateTargets`, `BalanceCompact`). The 5 s music peek is `MediaInCompact` in `MainWindow.Media.cs`.
