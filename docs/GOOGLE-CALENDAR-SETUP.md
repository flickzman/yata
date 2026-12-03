# Google Calendar and Tasks: setup guide (fork)

Yata reads your Google calendars, adds events you type in the notch, and can sync a Google Tasks list. The official installers ship with Yata's own Google key. Source builds, including this fork, need **your own key**, called an *OAuth client*. It's free, needs no billing, and takes about 10 minutes, once. Friends can then share the same key (step 6).

> Google renames console menus from time to time. If a name below doesn't match, use the search box at the top of the console.

**Contents**: [1 Project](#1-create-a-project) · [2 APIs](#2-enable-the-apis) · [3 Consent screen](#3-set-up-the-consent-screen) · [4 Publish](#4-publish-the-app) · [5 Client file](#5-create-the-desktop-client) · [6 Put it in Yata](#6-give-the-file-to-yata) · [7 Connect](#7-connect-in-yata) · [Troubleshooting](#troubleshooting) · [Privacy](#what-yata-can-access) · [For AI agents](#for-ai-agents)

---

## 1. Create a project

1. Go to <https://console.cloud.google.com> and sign in with the Google account that will *own* the key. It doesn't have to be the account whose calendar you'll show.
2. Accept the terms the first time. **No billing is needed.**
3. Use the project picker (top left) → **New project**, name it `Yata` → **Create**, then select it in the picker. Every step below applies to the selected project.

## 2. Enable the APIs

1. Go to ☰ → **APIs & Services → Library**.
2. Search **Google Calendar API**, open it and click **Enable**.
3. Back in the Library, search **Google Tasks API**, open it and click **Enable**. This is only needed for Tasks sync, but costs nothing.

If you skip this, Yata connects but says the Calendar (or Tasks) API isn't enabled in the project.

## 3. Set up the consent screen

1. Go to ☰ → **Google Auth Platform** → **Get started**.
2. **App information**: app name `Yata`, and your email as the support email.
3. **Audience**: **External**. ("Internal" exists only for Google Workspace organisations.)
4. **Contact information**: your email.
5. Agree to the *Google API Services: User Data Policy* → **Continue** → **Create**.

You don't need to fill in a logo, domains or privacy-policy links for personal use. Uploading a logo actually triggers a brand review, so leave it empty.

*Optional*: **Data Access → Add or remove scopes**, then add `calendar.calendarlist.readonly`, `calendar.events.readonly`, `calendar.events` and `tasks`. Yata asks for them at sign-in anyway, so this only makes the list visible in the console.

## 4. Publish the app

Go to **Audience** → **Publish app** → **Confirm**.

This step matters:

- While the app is in **Testing**, only accounts listed under *Test users* can sign in. Everyone else gets **"Access blocked: Yata has not completed the Google verification process" (Error 403: access_denied)**.
- Testing-mode sign-ins also **expire every 7 days**.

Publishing does **not** make anything public or start a Google review for an app this small. Users just see an "unverified app" warning (step 7). If you'd rather stay in Testing, add each Google account under **Audience → Test users** instead.

## 5. Create the desktop client

1. Go to **Clients** → **Create client**.
2. Set **Application type** to **Desktop app** and name it `Yata desktop`.
3. Click **Create**, then **Download JSON** in the dialog. You can also download it later from the client's row (⬇ icon).

The file is named something like `client_secret_1234-abc.apps.googleusercontent.com.json`.

> **Keep this file private.** Don't post it, commit it to Git or paste it into chats. If it leaks, delete the client in the console and create a new one.

## 6. Give the file to Yata

Rename the downloaded file to **`google-client.json`** and put it here:

```
%LOCALAPPDATA%\Yata\google-client.json
```

You can do it from PowerShell (adjust the download name):

```powershell
New-Item -ItemType Directory -Force "$env:LOCALAPPDATA\Yata" | Out-Null
Copy-Item "$env:USERPROFILE\Downloads\client_secret_*.json" "$env:LOCALAPPDATA\Yata\google-client.json"
```

Then **restart Yata** (tray icon → Quit, then open it from the Start Menu). This is a fork feature: no rebuild is needed. Yata reads this file before any key built into the exe.

**Sharing with friends**: once the app is published (step 4), friends can put the same `google-client.json` in their own `%LOCALAPPDATA%\Yata`. Each person still signs in with their own Google account, and nobody sees anyone else's data.

## 7. Connect in Yata

1. Open Settings (double-click the tray icon) → **Google** → **Connect with Google**.
2. Your browser opens. Pick your account.
3. Google warns **"Google hasn't verified this app"**. That's expected, because it's your own key. Click **Advanced → Go to Yata (unsafe)**.
4. Tick the permissions and click **Continue / Allow**. The browser then says you can close the tab.
5. Back in Settings, choose **which calendars** to show and, if you like, a **task list** to sync.

The first time you add an event from the notch (Calendar tab → the box under the day's events), Google asks once more, for permission to **add events** (`calendar.events`). Until then, Yata only reads.

---

## Troubleshooting

| Message or symptom | Cause and fix |
|---|---|
| *"This build was compiled without Google credentials"* | `google-client.json` isn't at `%LOCALAPPDATA%\Yata\google-client.json` (check the name: Windows may hide a doubled `.json.json`). Restart Yata after placing it. |
| It worked, then after a reboot says "no credentials" | The file was written into a sandboxed copy of AppData (this happens when an AI agent in an MSIX app such as the Claude desktop app copied it). Copy it again yourself in Explorer or a normal PowerShell window. See [MANUAL §3.3](MANUAL.md#33-pitfalls). |
| **Access blocked … Error 403: access_denied** | The app is in Testing. Publish it (step 4) or add the account as a test user. |
| **Error 400: redirect_uri_mismatch** or "invalid client" | The client isn't a **Desktop app**. Create a new Desktop client (step 5) and replace the file. |
| "Calendar API has not been used in project … / is disabled" | Enable the API (step 2). Wait a minute and retry. |
| Signed out every week | The app is still in Testing. Publish it. |
| Events from some calendars missing | Settings → Google: tick those calendars. Declined invitations are hidden on purpose. |
| *"Google didn't accept the event"* | You didn't grant the add-events permission. Add an event again and click **Allow** in the browser, or disconnect and reconnect. |
| *"Couldn't open the browser"* | Set a default browser in Windows (Settings → Apps → Default apps) and retry. |

To start over: Settings → Google → **Disconnect**. This revokes Yata's access at Google and deletes `google.dat`. You can also remove access from <https://myaccount.google.com/permissions>.

## What Yata can access

| Permission | Why |
|---|---|
| `openid`, `email` | Shows which account is connected |
| `calendar.calendarlist.readonly` | Lists your calendars so you can choose |
| `calendar.events.readonly` | Reads events: this month, next month, and any month you open in the grid |
| `calendar.events` (fork, asked on the first event you add) | Adds the events you type to your **primary** calendar |
| `tasks` (only if you turn on Tasks sync) | Two-way sync of one task list |

Sign-in uses Google's recommended flow for desktop apps: the system browser, a loopback redirect to `127.0.0.1`, PKCE and `state`. There's **no Yata server in between**; your PC talks straight to Google. Only the refresh token, your email and the granted scopes are stored, encrypted with Windows DPAPI in `%LOCALAPPDATA%\Yata\google.dat`. Events are kept in memory only.

The full upstream walkthrough (in Portuguese, including verification for public distribution) is in [google-calendar.md](google-calendar.md).

---

## For AI agents

- The user must do steps 1–5 and 7 themselves, because they involve their Google account, consent screens and the Allow button. Guide them; don't sign in or click Allow for them.
- Step 6 is yours: copy the downloaded JSON to `%LOCALAPPDATA%\Yata\google-client.json`, then restart Yata.
  - **If your shell runs inside an MSIX package** (for example the Claude desktop app), AppData writes may be redirected to `%LOCALAPPDATA%\Packages\<package>\LocalCache\Local\Yata`, and the real folder never gets the file. Write it through a temporary scheduled task, or ask the user to copy it, then start Yata via its scheduled task or the Start Menu rather than from your shell.
- Never print, log or commit the JSON's contents (`client_secret`) or `google.dat`.
- Check the result by asking the user. Settings → Google shows "Connected as …" once it worked.
