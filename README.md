# ScreenCorners

macOS-style rounded screen corners for Windows.

![Tray menu with Enabled, Corner radius, Start with Windows, and Exit](docs/tray-menu.png)

ScreenCorners draws four tiny, click-through, anti-aliased black overlays at the corners of each monitor, so the display looks slightly rounded, like macOS. The overlays stay on top of the desktop and taskbar, and they hide themselves on a monitor when a fullscreen window is in front.

## Features

- Rounded black corners on every connected monitor
- Click-through overlays, so they never steal mouse input
- Anti-aliased drawing
- Stays on top, including over the taskbar
- Hides on a monitor when a fullscreen window is in the foreground (checks every 400 ms)
- Rebuilds automatically when you change display settings
- DPI-aware
- Single-instance: launching it again does nothing if it is already running
- No dependencies beyond the .NET Framework 4.x that ships with Windows 10 and 11

## Install

1. Download `ScreenCorners.exe` from the [latest release](https://github.com/crustei/ScreenCorners/releases/latest).
2. Run the file.

Windows may show a SmartScreen warning because the executable is not signed. Choose **More info**, then **Run anyway**.

The app lives in the notification area (system tray). If you do not see the icon, open the overflow chevron next to the clock.

## Build from source

You only need the C# compiler that ships with the .NET Framework on Windows. From a command prompt in this folder:

```
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:ScreenCorners.exe ScreenCorners.cs
```

Then run `ScreenCorners.exe`.

## Usage

Right-click the tray icon:

- **Enabled**: turn the corners on or off without quitting.
- **Corner radius**: 8, 10, 12, 14, 16, 20, 24, or 32 pixels. The default is 14 px.
- **Start with Windows**: add or remove a startup entry so the app launches when you sign in.
- **Exit**: quit the app and remove the corners.

## Settings

Settings are stored in the registry under `HKEY_CURRENT_USER\Software\ScreenCorners`:

- `Radius`: corner radius in pixels
- `Enabled`: 1 when the corners are on, 0 when they are off

Start with Windows uses the standard Run key: `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, value name `ScreenCorners`.

## Uninstall

1. Right-click the tray icon and untick **Start with Windows**, if it is checked.
2. Choose **Exit**.
3. Delete `ScreenCorners.exe`.

To remove saved settings as well, delete the registry key `HKEY_CURRENT_USER\Software\ScreenCorners`.

## Requirements

Windows 10 or Windows 11.
