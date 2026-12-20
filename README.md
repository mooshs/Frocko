# Frocko 0.19.0 preview | Windows x64

**[Download stable Frocko 0.18.0 for Windows x64](https://github.com/mooshs/Frocko/releases/download/v0.18.0/Frocko-Setup-0.18.0-x64.exe)** · [Release notes and checksums](https://github.com/mooshs/Frocko/releases/tag/v0.18.0)

Independent native build. [Website](https://mooshs.github.io/Frocko/) · Optional verified installer downloads require setup confirmation. Windows may show an unknown publisher warning.

![Moonlit Pond in Modern Dark, Windows 98, Windows XP and Classic IE](docs/gallery/themes.gif)

| Moonlit Pond | Retro themes | Frocko Settings |
| --- | --- | --- |
| [![Pond wallpaper](docs/gallery/moonlit-pond.png)](docs/gallery/moonlit-pond.png) | [![Windows XP toolbar](docs/gallery/windows-xp.png)](docs/gallery/windows-xp.png) | [![Tabs and playback](docs/gallery/settings.png)](docs/gallery/settings.png) |

[Windows 98](docs/gallery/windows-98.png) · [Classic IE](docs/gallery/classic-ie.png) · [Choose an engine](#choose-an-engine)


Frocko began as Froggo Gecko, a Windows browser project built around a separate copy of **Mozilla Firefox**. The Frocko project customizes that copy with its own launcher, profile, policies, themes and local tools. The upstream engine comes from Mozilla. This repository contains the customization layer. The separate local Gecko fork is based on Mozilla’s [Firefox 162.0.1 source](https://github.com/mozilla-firefox/firefox/tree/FIREFOX_162_0_1_RELEASE). The original project folder name preserves profile paths.

**Credits**

**mooshs** created Frocko, directed its design and tested it on Windows. **ChatGPT (OpenAI Codex)** contributed implementation, debugging, automated tests and documentation. Thanks to Mozilla and the Firefox contributors for the browser underneath, and to the independent extension developers. Frocko is an independent project.

Double-click **Frocko.exe**. Keep the executable, frog.ico, assets, configuration and private runtime together. The executable is unsigned. Keep SmartScreen enabled.

## 0.19.0 — Information Update (local preview)

- Privacy dashboard shows seven days of local Gecko protection events by category. Counts include repeat events and exclude extension counters. Choose Refresh totals to update the chart without losing pending edits.
- Press Ctrl+K in a normal native window to translate a page or text, toggle picture-in-picture, or add an HTTPS search engine using %s for your query. Choose Tab resource usage to sort visible tabs by process memory. Tabs can share a PID. Count each PID only once. CPU time is cumulative.
- Desk lists up to ten completed downloads for optional SHA-256 lookup. Confirm before sharing a hash. Check download opens the download manager and accepts local files up to 256 MiB for SHA-256 lookup. Opening a report shares the hash with VirusTotal. Files stay local.
- New tab settings include Rainy forest and Snowy pond, with independent sprout, witch hat and winter hat choices. Theme files now remember the accessory.

## 0.18.0 — Everyday Update

- The upgrade helper now recognizes older native engine folders so a verified Frocko installer can deliver a newer Gecko version. Automatic downloads stay enabled across upgrades when selected. Opt-in update checks continue across UTC days in long-running sessions. Native engine fixes still require a reviewed Frocko rebuild and user-confirmed installer. Windows Default apps opens on request. The installer registers HTTP and HTTPS.
- In Desk, collapse other groups, expand groups, reopen a closed tab or split two selected tabs. Enable split view first. Sleeping and workspace changes skip split tabs.
- Recovery skips empty and oversized session files. Browser tools can cover regions of a saved screenshot and save a flattened PNG. New shortcut destinations include Browser tools, tab settings and import settings.
- Changing weather adds a seasonal frog accessory. Extreme mode can react to a saved workspace launch with the new-tab reaction enabled.
- Import uses the native wizard. Desk can request a dark color scheme per site and container in normal windows. Sites must support dark colors. Optional Dark Reader can restyle other sites.

## 0.17.0 — Polish Update

- Native builds can check GitHub after the first window appears, download newer installers and verify their signatures. Enable this under Updates. Setup opens after exit for confirmation. Keep SmartScreen enabled. Updates require a newer release with a valid Frocko update signature. Mozilla editions retain their separate updater.
- The per-user installer preserves the prior installation and profile in a sibling Frocko.previous-* directory. To roll back, close the new browser and launch the previous folder’s Frocko.exe. Its profile is a snapshot. Changes after the upgrade stay with the newer copy.
- Browser tools manages named local profiles and per-profile reaction triggers. Switch on restart. Archive retains files under runtime. These profiles share an engine and Windows account. Browser preferences open inside Frocko.
- Welcome offers theme, privacy and extension choices. Appearance imports older palettes and exchanges local JSON theme packs with layout, colors and weather. No hosted marketplace is used.

## 0.16.0 — Productivity Update

**Engine source and licenses.** This independent build uses [Mozilla source at ce6adfe](https://github.com/mozilla-firefox/firefox/tree/ce6adfe35a9021167733ceda961c17a59df8928b) with [Frocko changes](frocko-gecko.patch), [tab code](frocko-tabs.js) and [Desk](frocko-desk.js). Mozilla-covered source and its modifications are available under the [Mozilla Public License 2.0](https://www.mozilla.org/MPL/2.0/). See about:license in the browser for third-party notices.


Open **Desk** or press **Ctrl+K** in a normal native window. Search commands for screenshots, bookmarks, history, downloads, workspaces, site notes, session snapshots and media controls. Escape dismisses the sidebar.

Workspaces hide tabs in this window. They share cookies and are separate from containers. Pinned or grouped tabs can remain visible. Show all tabs reveals Desk-hidden tabs. Notes are keyed by origin and container. The timeline holds up to ten manually saved sets of visible, non-container web URLs. Restoring opens new tabs. Notes and snapshots use Gecko profile encryption.

Browser tools lists the last ten local startup timings. Appearance imports and exports two-color JSON palettes. Save changes and restart to apply.

## Choose an engine

**0.15.1** adds optional Mozilla Firefox Release and ESR editions. The original native Frocko build remains available. The gallery shows the native 0.15.0 interface.

Start with the compiled Frocko launcher and its assets. You can build the launcher without compiling Gecko. Run one of these commands from the launcher folder in PowerShell with 7-Zip installed.

~~~powershell
.\New-MozillaEdition.ps1 -Channel release
.\New-MozillaEdition.ps1 -Channel esr
~~~

For a different 7-Zip location, add **-SevenZip 'C:\path\to\7z.exe'**. To use a local signed full Windows x64 installer instead of fetching the current English build from Mozilla, add **-Installer 'C:\path\to\Firefox Setup.exe'**. Setup verifies the Mozilla publisher on the installer, browser and updater, checks the update channel, and refuses to replace an existing edition.

Launch **editions\release\Frocko.exe** or **editions\esr\Frocko.exe**. Each edition owns its engine, policies, profile and settings. Existing Firefox installations and data are never needed. Configure extensions, workspaces and sound packs separately. Start with Frocko.exe each time so the settings and soundboard services run.

Mozilla editions request automatic updates through [Mozilla’s AppAutoUpdate policy](https://firefox-admin-docs.mozilla.org/reference/policies/appautoupdate/). Check Help → About Firefox within the edition to confirm update status. Allow restarts to finish updates. System policies, permissions or network restrictions can prevent updates. Frocko’s version notifications are separate. Launcher updates remain manual.

Firefox controls engine branding and may change toolbar styling across versions. Timed sleeping and duplicate review require native Frocko. Mozilla editions retain the engine's built-in memory controls.

## 0.15.0 - Intelligence Update

Launch the staged native Frocko build below. Save settings and restart to apply changes.

- **Tabs & playback** adds optional timed sleeping, separate from low-memory unloading. Every minute each non-private native window can unload one eligible HTTP or HTTPS tab. Selecting the tab reloads it. Avoid enabling this for unsaved work. Gecko’s unload checks and detected form data cannot cover all web apps.
- **Review duplicate and idle tabs** in the tab context menu lists matching URLs in the same container and tabs idle for a day. Pick a tab to inspect it before manually closing it.
- **Battery saver** pauses the pond animation and reduces launcher polling. **Browser tools** lists accessible engine PIDs, private memory and cumulative CPU seconds on demand.
- **Privacy** compares local Gecko protection events across two seven-day windows. **Engine update manager** can check Mozilla separately and compare the upstream version. Rebuilding and installing a new engine remain manual.
- **New tab** adds simulated weather and a ten-minute lighting cycle. Enable pond motion, turn off Battery saver and use the built-in wallpaper.

Staging appends frocko-tabs.js and frocko-desk.js only to the native copy of browser-init.js. Run node test_tabs.js for tab policy tests. test_native_tabs.py creates an instrumented disposable lab in preview/desk019c. Launch that lab once and inspect runtime/profile/frocko-result.txt and desk-result.txt for PASS. Never distribute that lab.

## 0.14.0 - Performance Update

The launcher skips repeated accessibility queries for known browser windows while scientist reactions are disabled or no clips are installed. Enabling reactions establishes a fresh tab count before playback resumes.

### Optimized Windows build

Run these commands from the launcher directory with the isolated toolchain described below. The optimized build uses gecko-obj-opt and its own completion marker. Staging refuses to overwrite existing copies.

```powershell
.\Build-Gecko.ps1 build -Optimized -Jobs 10
..\Froggo\.venv\Scripts\python.exe stage_gecko.py --optimized
.\Test-Gecko.ps1 -Optimized
```

Launch C:\Froggo\Frocko-0.19.0-opt\Frocko.exe to use this development build. It is unsigned and requires manual engine updates.

- **Tabs & playback** can defer background pinned tabs during session restore. Save changes and restart. This can delay pinned apps until selected.
- **Browser tools** measures private memory for accessible processes with this exact engine path. The launcher is excluded.
- Startup reuses unchanged profile files and creates audio players on demand.

For comparison, stage with --benchmark on the original build or --optimized --benchmark on the optimized build. Run Test-Gecko.ps1 with -Baseline or -Optimized -Saver respectively. Add -Repeat only for untouched, closed test copies. The test times the welcome title and samples private memory ten seconds after opening Settings.

## 0.13.0 - Identity Update

The first Windows source build is staged at C:\Froggo\Frocko-0.13.0-dev\Frocko.exe. Use this top-level launcher to try the fork. Its About window explicitly credits Mozilla and Firefox contributors. The native build is unsigned, unoptimized and for development use only. The original project launcher still uses the prior private engine.

Open **Frocko Settings → About Frocko → Open About & Updates**, search Commands for About and updates, or run `Frocko.exe --about`. The native Windows window shows the launcher version and reads the version of the newest prepared Frocko engine without starting a browser. Check now contacts Mozilla and the GitHub public release API. This private project has no public installer feed.

The first-run extension chooser and settings use the Frocko icon. New installer builds include an About Frocko shortcut and frog uninstaller icon. Run Test-Identity.ps1 after building to verify the native window. Firefox remains identified in Mozilla notices, security prompts, engine processes and its updater.

### Local Windows Gecko fork

The separate C:\Froggo\gecko-src checkout starts from FIREFOX_162_0_1_RELEASE (ce6adfe35a9021167733ceda961c17a59df8928b). The local frocko-0.13.0 branch has its own English branding, frog artwork, vendor name, executable name and remoting name. Mozilla’s application compatibility ID remains for extension compatibility. The engine version and launcher version are independent.

To reproduce the engine changes, start with a clean checkout of the exact Mozilla commit above in the sibling gecko-src directory. From the Frocko source directory run these commands before building.

```powershell
$patch = (Resolve-Path ./frocko-gecko.patch).Path
git -C ../gecko-src apply --check $patch
if ($LASTEXITCODE -eq 0) { git -C ../gecko-src apply $patch }
```

The build uses the existing private MozillaBuild tool directory at C:\Froggo\gecko-tools\MB. From PowerShell in the launcher project run [Build-Gecko.ps1](Build-Gecko.ps1) with bootstrap, then build. Bootstrap requests no system changes. Use the project's Python environment to run stage_gecko.py --check for configuration checks and stage_gecko.py after a successful full build. Staging creates a new Frocko-0.13.0-dev folder with a separate engine, startup policies and profile. Existing copies are never overwritten.

Launch the development directory's top-level Frocko.exe only. Its private engine is runtime/engine-162.0.1/frocko.exe. The normal launcher and installer continue using their previous engine until the fork is qualified. A custom Gecko build requires manual security patch tracking, rebuilding and testing. Mozilla's stable version check alone cannot establish patch status. Do not distribute this development build.

Connection failures get a Frocko mark. Certificate and phishing interstitials retain the engine's warnings and actions.

## 0.12.0 - Power User Update

Open **Frocko Settings → Power tools**. Use **Save power tools** for these options. They are stored in runtime/power.bin using Windows current-account encryption and are separate from recovery snapshots.

- **Workspaces** open saved HTTP and HTTPS addresses together in new tabs, leaving current tabs open. Save up to 12 sets of 16 addresses. These are link lists, without tab history, container identity or login state.
- **Shortcuts** assign actions to Ctrl+Shift+1 through 4 on the top row. They are off by default. The helper checks the configured chords while a recognized Frocko browser window is focused. Other keyboard bindings can also respond.
- **Gestures** are opt-in. Hold Ctrl+Shift, move at least 100 pixels left, right, up or down and release for back, forward, reload or home. Diagonals are ignored.
- **Site audio** sets autoplay permissions for HTTP and HTTPS origins after restart. Enter one origin per line without a page path. The main YouTube origins use Tabs & playback. Use tab mute to silence media you started manually.

### Tab and command controls

- Open **Commands** on the bookmarks toolbar or press Alt+K inside Settings. Type to filter, use the arrow keys and press Enter. Escape returns to the previous settings section.
- **Tabs & playback** controls the native split view menu and automatic unloading under memory pressure. Choose a minimum idle time of 5, 10, 30 or 60 minutes. Save and restart Frocko to apply. Unloading a tab can discard unsaved page changes.
- Open the process manager or tab unload order from Commands. These tools target Frocko’s dedicated engine and profile.

## 0.11.0 - Security and reliability

Frocko disables engine launch at Windows sign-in for every extension configuration, including test copies. Start it with Frocko.exe to use the dedicated profile.

Open **Frocko Settings → Security**. The daily engine check and daily snapshot are enabled by default and can be turned off separately.

- **Check download** on the bookmarks toolbar lets you select or drop one file up to 128 MiB. SHA-256 is calculated locally. Only **Share hash and open VirusTotal** sends the hash to look for an existing report. [VirusTotal warns](https://docs.virustotal.com/docs/searching) that queried indicators can become public. Avoid sensitive files. Frocko never automatically uploads files. A missing or clean report does not establish safety.
- **Updates** checks [Mozilla stable](https://product-details.mozilla.org/1.0/firefox_versions.json) at startup and caches successful checks for the UTC day. See Help → About Firefox for engine updates. Check now also checks the public GitHub release API without credentials. This private source-only project has no public package feed. Future releases need a vX.Y.Z tag, Frocko-Setup-X.Y.Z-x64.exe and matching .exe.sig. Downloads stay under runtime/update-* and require signature, version and Internet-zone checks before promotion. Run verified installers manually. Ignore incomplete .part files.
- **Profile recovery** saves up to seven rotating snapshots under runtime/recovery, protected by Windows DPAPI for the current account. Snapshots include available appearance, sound and add-on preferences, the newest saved session and latest Firefox bookmark backup. Each snapshot is limited to 32 MiB. This excludes the passwords and cookies databases, history database, extensions and audio files. Session files can contain sensitive browsing data. Other processes running as you can potentially decrypt backups. Keep independent backups.
- Close Frocko and run **Recover Frocko.bat** or the Start menu recovery shortcut. Choose a snapshot and items. Settings and tabs get a safety snapshot before replacement. Exported bookmark backups are unencrypted. Import them through Library → Import and Backup → Restore after reviewing the replacement prompt. Turning off automatic backups retains earlier snapshots.
- **Extensions** reads Frocko's saved add-on inventory. Manage permissions and installed extensions in the native manager. **Import browser data** opens Frocko's General preferences. Use Import Data and choose your source and categories before confirming. **Troubleshooting** shows a local summary and opens detailed engine information on request.
- Crash recovery stays enabled. Up to 50 closed tabs and five closed windows can be reopened subject to engine rules. Frocko enables built-in phishing, malware and download protections.

Run python test_reliability.py in the project environment with Node.js available for the file checker test. Tests use disposable profiles and test-only keys.

## 0.10.0 - Customization

Open **Frocko Settings → Layout** from the bookmarks toolbar. Save changes and restart through Frocko.exe. Older appearance settings migrate automatically.

- Choose vertical tabs with a collapsible sidebar that expands on hover. Move the Frocko menu to either side. Right-click a blank area on the toolbar and select **Customize Toolbar** to drag native buttons into place.
- Choose toolbar and accent colors with a live preview. Text and faint accents automatically adjust for contrast. Picking a preset restores its full palette.
- Add shortcuts, world clocks and recent bookmarks to new tabs. Shortcuts may include frequently visited sites. Recent Activity is configured to show bookmarks only.
- Set Moonlit Pond to clear skies, rain or snow. Choose moonlight, daylight, sunset or automatic light based on local time at launch. This uses no location or weather service. Your own wallpaper takes precedence.
- From **Scientist Sounds**, import a selection of WAVs. Each import creates a separate local pack. Switch back with **Use original pack** and restart. Use scream01.wav through scream25.wav for randomized tab-close sounds. Other names appear on the soundboard. Matching filenames such as hello.wav also supply browser reactions.
- Find **About Frocko** in Settings for version and update instructions. Standard window titles now use Frocko. Firefox remains visible in Mozilla notices, process names, some dialogs and the engine updater.

## 0.9.0 - Distribution

The installer installs for the current account, adds Start menu shortcuts and offers a desktop shortcut. Choose Frocko for HTTP and HTTPS in Windows Default apps if desired. Existing defaults stay unchanged. External links target the dedicated profile, including when the browser is open.

The new installation has its own profile. It excludes personal files and sound packs. Close Frocko before uninstalling through Installed apps. Uninstall retains local browsing data and preferences under %LOCALAPPDATA%\Programs\Frocko\runtime. Uninstall before reinstalling in that location.

For manual verification put the original setup filename and matching .exe.sig together. Choose Verify Frocko update in Start and select the installer. The launcher checks the filename, version and file digest against the embedded public key. This does not install anything, authenticate the initial launcher or provide Windows Authenticode signing.

### Local build and checks

Use Windows x64 with .NET Framework 4.8, PowerShell 7 and a project Python environment with PySide6. Run python make_icon.py if frog.ico is missing, then Build Frocko.bat. Build optimized Gecko using the commands above. Packaging stages a clean native runtime directly from gecko-obj-opt and writes payload.sha256 for the installer test. The legacy engine.sha256 is for the earlier runtime only. Run python test_frocko.py.

Use --lab-only after the compiler path to build only the test installer. Run python build_setup.py with the path to NSIS 3.13 makensis.exe. It expects a fresh sibling review-0.19.0/final output directory. Test-Setup.ps1 runs the isolated lab build with redirected shortcuts and no registry writes. Run it only on your own build. Sign-Frocko.ps1 requires the original developer account and external private key. Run python test_distribution.py after signing. Never commit installers, profiles, clips or key material other than the public XML.

## 0.8.0 - Privacy

Open Frocko Settings and select Privacy. The dashboard reads seven UTC days of aggregate protection events from the local Frocko profile. These totals exclude uBlock Origin's own statistics. Reload to refresh. No report is uploaded.

Tracking content protection, recognized tracking parameter removal and Global Privacy Control default to on. Right-click + for containers. The optional picker also works on left-click. Use about:preferences#containers to manage containers. WebRTC starts in standard mode for call compatibility. Save and restart after changing the controls. Privacy settings in this panel are reapplied on launch.

Consent-O-Matic is an optional separate download from Mozilla Add-ons. Review its access and configure your choices after installation. Firefox update download notifications are enabled. Check for updates through Help > About Firefox. This is not a separate security advisory service.

Developers can run test_frocko.py on Windows using the local project virtual environment.

## 0.7.1 - YouTube autoplay and readable themes

Frocko allows YouTube autoplay with sound by default. Use Frocko Settings to change the permission, save and restart. This does not control YouTube’s own next-video switch. Light themes now use dark text and dark themes use softer text, including tab labels and address bar suggestions.

## 0.7.0 - Appearance and pond

Open Frocko Settings on the bookmarks toolbar. Name the frog, feed it or click it to jump. Choose one of nine toolbar themes, compact spacing and pond animation. Select Save settings to keep the name, fly count and preferences. Restart Frocko for toolbar and wallpaper changes. Custom wallpapers still use the pencil on New Tab. Interactive controls live in Settings. The retro themes recreate colors and control shapes only.

## 0.6.0 - Windows app

Frocko.exe hosts the sound helper and sets a dedicated taskbar identity and frog icon on its browser windows. Pin Frocko.exe directly. Mozilla engine processes, dialogs and titles may still say Firefox. Close older prototype windows first. Build Frocko.bat rebuilds the launcher using the Windows .NET Framework compiler.

The launcher runs a private copy of Firefox with an explicit runtime/profile folder. It copies the theme and user.js on launch. Edit the source files here with the prototype closed. Personal browsing data in runtime and temporary tests in preview are ignored by Git. Never distribute either folder. Leave Sync disconnected to keep this profile separate.

This is a Firefox theme prototype. The menu, navigation, permissions, search, and new tabs are native Firefox. Firefox updates can change CSS selectors. Froggo's Python code and adblocker are separate from this prototype. The launcher does not make Firefox portable or isolate it from Windows services.
## 0.2 - Moonlit Pond

Close just the Frocko window and reopen it with the launcher to load stylesheet changes. Use the pencil on New Tab to choose or upload a wallpaper. Removing the selection restores the built-in pond. The compact layout hides the sidebar, Firefox View, tab list and VPN toolbar buttons, flexible spaces and the new-tab privacy card. These are visual changes only.


## 0.3 - First launch extensions

New profiles get a one-time local Firefox setup tab. Check the extensions you want, save and restart Frocko to install them. Existing choices are respected. uBlock Origin is included automatically. These extensions can access website data. Firefox downloads selected extensions directly from Mozilla Add-ons and checks their signatures. Allow time for installation before browsing. Check or disable extensions with Ctrl+Shift+A. Managed extensions can be reinstalled after removal.

The launcher saves the two answers in runtime/addon-choice.txt. To repeat setup, close Frocko and use Choose Extensions.bat. Declining a previously installed extension does not uninstall it. Use the add-ons manager for that.

Frocko runs the newest prepared runtime/engine-VERSION with .ready and firefox.exe. Check engine updates in Frocko separately. Regular Firefox updates no longer refresh this copy.

## 0.5 - Scientist Sounds

Open **Frocko Settings** on the bookmarks toolbar and click **Scientist Sounds** for the searchable soundboard, volume, frequency, and Off/Normal/Extreme modes. Normal includes a chance of a greeting and randomized tab-close screams. Extreme adds new-tab lines. The 25 screams skip the reaction cooldown and avoid immediate repeats. Choose Off to stop automatic reactions. Stop sounds interrupts current playback. Settings save automatically. The helper has no tray icon.

Keep runtime/scientist private. Do not redistribute the clips. Windows UI Automation samples the visible Frocko tab strip every 300 ms. Closing a whole window, closing its final tab, grouped tabs or rapid simultaneous opens and closes can yield missed or extra reactions. No site scripts or page text are needed. The soundboard uses a local-only address while Frocko is running. The first-run page uses a temporary loopback listener with a random URL, closed on save or helper exit.

