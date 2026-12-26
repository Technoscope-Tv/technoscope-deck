# Technoscope Deck · User manual {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Main window](../ekran/deck-en-koyu.png)

## What it does {#ne}

Controls vMix, applications, audio and windows with on-screen buttons; no Stream Deck hardware needed. There are two windows: the **main window**, where you set up the buttons, and the **button window**, which you use during production.

## Quick start {#hizli}

1. Unzip and run the exe. If Windows warns about an unknown publisher: **More info → Run anyway**.
2. For vMix, **Settings → Web Controller** must be on in vMix. If vMix runs on another computer, enter its address in **vMix address** at the bottom of the vMix page (default `127.0.0.1:8088`).
3. Click a button in the grid, then choose the **Button type** and its settings on the right.
4. Click **Button window on / off**; the same button closes the window.

On first start the buttons are taken from the control panel of Technoscope vMix Panel, if it has one on this computer.

## Setting up buttons {#tuslar}

- Click an empty or used button to see its settings on the right.
- Drag a button to an empty place to move it, or onto another button to swap them.
- Select several buttons: **Ctrl + click** one by one, **Shift + click** selects the block from the selected button to the clicked one. **Ctrl+C** copies, **Ctrl+X** cuts, **Ctrl+V** pastes (also in the right-click menu). Switch to another page and press **Ctrl+V** to paste at the same positions, or click a button first to paste starting there. **Del** deletes the selection.
- **Delete** removes the selected button.
- **Name on button** gives the button your own label.

### Button types on the vMix page {#vmix}

Page 1 is the vMix page: it cannot be moved or deleted.

| Type | What it does |
|---|---|
| Preview / Program | Puts the chosen input into Preview or on air. Thumbnails appear only if vMix runs on this computer. |
| Function | Key, transitions (Cut, Fade, Stinger, Merge…), recording, streaming, fullscreen, video play / restart / loop, PTZ camera, microphone audio on / off, sound effect (choose the file, output device and volume). |
| Panel | Buttons of Technoscope vMix Panel (question card, ticker, LIVE badge, name tag, presets…). The Panel must be running. |
| Voicemeeter | Presses a button from your Voicemeeter button file. |
| Live Subtitles | Controls Technoscope Live Subtitles (start, language, recording, subtitle bar…). That program must be installed. |
| Page | Goes to another button page or shows the page number. |
| Logo | A picture that cannot be pressed. |

### Button types on other pages {#diger}

| Type | What it does |
|---|---|
| Audio device | Changes the Windows microphone or speaker / headphones. Hold for 1 second to mute the device (the key shows MUTE); hold again to unmute. |
| Page | Goes to another button page. |
| System | Opens a program, file, folder or website; sends a keyboard shortcut; types a text; media keys. Start typing a name in the Application box to pick an installed app. You can also drag a program, file, folder or shortcut from the desktop onto a button. |
| Window placement | Puts the front window into a half, a third, full screen or a saved position; the screen can be chosen. |
| Logo | A picture that cannot be pressed. |

To save a custom position, click **Take (in 3 s)** and click the window within 3 seconds.

With **Hide unused keys** on, rows without any button take no space; the button window gets shorter or taller on each page. The same goes for empty columns on the right: the window narrows as far as the tabs allow.

## Pages {#sayfalar}

- **+** adds a page (20 at most), **Delete page** removes the open one.
- Drag the page tabs to reorder them.
- **Page settings** names a page and can link it to a program. If that program is closed, a warning appears on the page; click it to start the program.

## Logos {#logolar}

The logo button of a key opens the logo window.

![Logo window](../ekran/logo-ara-tr.png)

- Type in the search box in English, German or Turkish (**camera**, **headphones**). Filter with **Color**.
- Pick a category on the left. Thousands of icons are built in.
- **My own picture…**: add your picture and give it a name; it stays under "My logos". Right-click to rename.
- **Add icons…**: add an icon folder (subfolders become categories) or a Stream Deck icon pack. Icons you later put into the folder appear by themselves. The same menu removes a folder from the list; your files are not deleted.
- **Remove logo** restores the default look.

## Button window {#pencere}

The window has a dark background; the page names are in the top area and each page has its own color. You can pick another background color in **Window settings**. **Restore default colors** undoes it.

The button window does not appear on the taskbar; it lives in the icon next to the clock. **–** sends it there; click the icon to bring it back.

![Button window](../ekran/tus-penceresi-tr.png)

Clicking this window does not take the keyboard away from the program you are working in.

- Press and drag to move it, drag an edge to resize it.
- Switch pages with the names at the top; they take two rows at most. Minimize, full screen and close are at the top right.
- **Hold** the **Record, Stream and load preset** buttons for about 1 second. Releasing early does nothing.
- The mouse wheel over a transition button changes its duration by 100 ms.
- Right-click: window settings, set up buttons, **Always on top** (on / off), close window. The same menu has tick items for frame, window buttons, background, turn off page names, show at cursor, hide unused keys, hide on leave and hide on use; they are also in the right-click menu of the icon next to the clock. Choose which ones appear with the two ticks in front of each row in the window settings: **Window** is for the button window's menu, **Icon** for the menu of the icon next to the clock.

### Window settings {#ayarlar}

Columns × rows, key size, always on top, show at cursor, hide unused keys, hide on leave, hide on use.

- **Frame:** the gray title bar and the border line (color and thickness can be chosen).
- **Window buttons:** minimize, full screen and close. If hidden, close the window from the right-click menu.
- **Background:** the top area, the logo and the surface behind the keys (color can be chosen).
- **Background opacity:** slider from 10 to 100% in steps of 5; makes only the background see-through. **Window opacity** affects the whole window (slider, 20–100%).
- **Turn off page names:** the top area (logo and page names) is closed completely and the keys stay where they are, so the window can be moved into a corner of the screen. Untick it (or press Alt+4) to bring it back.
- **Moving:** press on any key, empty or not, or a gap, and drag. A key acts when you release the mouse; it does not act if you drag.
- **Hotkeys:** each sits next to its setting and switches it on / off. Preset: Alt+1 frame, Alt+2 window buttons, Alt+3 background, Alt+4 turn off page names, Alt+5 always on top, Alt+6 window settings, Alt+7 show / hide the button window, Alt+8 show at cursor, Alt+9 hide unused keys, Alt+0 hide on leave, Alt+Shift+1 hide on use. To change one, click the box and press the keys (with Ctrl or Alt, or an F key); ✕ clears it. While Deck is running, these keys do not reach other programs.

## Audio faders {#ses}

- **vMix page:** tick Master and Bus A–G in the main window; add input audio with **Choose inputs…**.
- **Other pages:** add the computer's devices with **Choose inputs / outputs…**.
- Drag the bar or turn the wheel: volume. **Ctrl + wheel:** gain (vMix). Click the name: mute / unmute.

## Importing from Stream Deck {#streamdeck}

**From Stream Deck** reads a Stream Deck backup (`.streamDeckProfilesBackup` or `.streamDeckProfile`). Supported buttons are imported, such as those of the Kamil vMix Panel plugin, sound effects, headphone buttons, DaVinci Resolve and AutoCAD buttons; the number of buttons not imported is shown at the bottom. DaVinci and AutoCAD buttons become those programs' default shortcuts and work while the program is in front. The settings of the official vMix plugin are not in the backup.

## Home Assistant {#evotomasyonu}

Home Assistant has its own page: the **Home Assistant** tab. Home Assistant buttons and cameras live only there, and no other button types go on it (except page arrows and logo). If you delete the tab, open **Page settings** on any page and choose **Application: Home Assistant**.

On that tab, click an empty button and choose **Button type: Home Assistant**.

1. **Connection…**: enter your Home Assistant address and access token. Token: in Home Assistant click your name at the bottom left → **Security** → **Long-lived access tokens** → **Create token**. Check it with **Test**.
2. Pick a light, switch, scene, script, cover, lock and so on from the **Device** list. Its name is put on the button; you can change it. Empty the name box and the button shows no text. The devices' own setting switches (such as auto update) are not listed. Vacuum cleaners are not listed either.

The button is **green** when the device is on and **red** when it is off, and shows the state on top. Locks and covers / garage doors must be **held**, so they are not opened by accident. If you pick a **camera**, pressing the button shows its picture to the right in the button window (refreshed every second). Click the picture to open it in a larger window; close it with the ✕ on the picture or by pressing the button again. It is a series of stills, not smooth video.

The token is stored encrypted on this computer and is not part of backups; enter it again on another computer.

## Backup {#yedek}

**Back up** puts all pages, pictures, sound effects and opened documents into one file. Programs and folders are not included; you are told which ones. **Restore** replaces the pages here with those in the backup.

## Shortcut, updates, language {#program}

- **Create shortcut:** after an update the shortcut opens the new version.
- **Start with Windows:** when ticked, Deck opens with the computer; after an update the new version opens.
- **Close button keeps it running next to the clock:** the checkbox at the bottom of the main window. When ticked, the close button only hides the main window; the button window and the hotkey keep working. Click the icon next to the clock to bring the program back; right-click it and choose **Exit** to quit.
- **Check for updates:** top right. A new version is downloaded only if you agree; your settings are kept.
- Choose the language (Türkçe, English, Deutsch) and light / dark theme at the top right.
- Settings are stored in `%APPDATA%\Technoscope\Deck.txt`.
- **?** or **F1** opens this manual.

## Troubleshooting {#sorun}

| Problem | Solution |
|---|---|
| "vMix is running but Web Controller is off" | Turn on Settings → Web Controller in vMix. |
| vMix cannot be reached | Check the vMix address at the bottom. |
| No thumbnails | Thumbnails work only if vMix runs on this computer. |
| Panel buttons dimmed / not working | Start Technoscope vMix Panel. |
| Show / hide hotkey does not work | Another program may use the same hotkey; choose another. |
| New version cannot be downloaded | Move the exe to a writable folder or download the zip from the release page. |

**Logo and icon size:** use **−** and **+** next to the logo button to make the logo or icon on the button smaller or larger (30–150%).

**Updated programs:** if the exe name has a version number (e.g. `_v1.2`), a program button opens the newest version in the same folder, so you need not add it again after an update.

## Sensor button

**Button type: Sensor** shows values of the computer. **View: Single value** shows one value large; **List** shows the chosen values one below the other (width and height are given in buttons; it covers only empty places). Each value can have its own color (the name uses it too): the **Color** box for a single value; in a list select the row and press **Color** (select several rows with Ctrl or Shift). Rename a row of a list with the **Name** button. Network adapters appear under their connection names in Windows.

Date, time, up time, CPU load, RAM, disk usage, motherboard and BIOS name, and the IP address and speed of every network adapter work right away; no other program is needed. **Internet download / upload** follow the adapter connected to the internet by themselves. **WAN IP** is found by asking api.ipify.org, only if you have chosen it.

**Large clock:** choose the view **Single value, no name (large)** to hide the name and fill the button with the value. **Time (no seconds)** is also available. Deleting the name in **Single value** view or in the list shows no name.

**Temperature colors:** from 50 °C **yellow**, 60–75 °C **orange**, above 75 °C **red**.

For **temperatures** press **Turn on temperatures**. Windows asks for permission once; the PawnIO driver and a small reader are installed. The reader runs only when needed. Which values appear depends on your motherboard. To remove: Windows Settings → Apps → **Technoscope Deck Sensor** (and **PawnIO** if you like). 64-bit Windows 10 or 11 is required.
