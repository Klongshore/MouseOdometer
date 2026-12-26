# Mouse Odometer

A small Windows tray app that counts how far your mouse cursor travels, in miles (or kilometres),
keeps a total for every day, and ranks your best days and weeks against yourself. It also counts how many
pages you scroll and draws a heatmap of where on screen your cursor spends its time.

## Run it on Windows

This repo holds the source only, not ready-made exe files. Build one first (see [Build from source](#build-from-source)). There are two kinds:

| Build | Size | Needs |
| --- | --- | --- |
| Standalone | ~50 MB | Nothing. Just run it. |
| Small | ~300 KB | The free **.NET 10 Desktop Runtime (x64)** from Microsoft. Windows offers to download it the first time if it's missing. |

1. Copy the exe somewhere permanent, e.g. `C:\Tools\MouseOdometer\`.
2. Double-click it. Windows SmartScreen may say "Windows protected your PC" because the exe isn't
   code-signed; choose **More info → Run anyway**.
3. A speedometer icon appears in the system tray (click the `^` by the clock if it's hidden; you can
   drag it onto the taskbar to keep it visible).

### Using it

- **Hover** the tray icon: today's and this week's distance.
- **Left-click** the icon: the stats window (today, this week, best day, all time, a 14-day bar
  chart, and *Top days* / *Top weeks* leaderboards). Closing the window keeps the app running.
- **Right-click** the icon: quick totals including pages scrolled today, **Units** (miles / kilometres), **Pause tracking**,
  **Start with Windows**, **About** (shows each monitor's detected pixels-per-inch and where your data
  lives), and **Exit**.

### Scrolling

The stats window's **Scrolling** tab shows how many pages you've scrolled: today, this week, your best day,
all time, and a chart of the last 14 days. A page is **54 lines**, like a printed letter-size page (9 inches
of text at 6 lines to the inch). At Windows' usual 3 lines per wheel notch, that's 18 notches. Scrolling up
and scrolling down both count; sideways scrolling doesn't.

### Heatmap

The **Heatmap** tab shows your monitors, laid out as they are in Windows, shaded by how long your cursor has
spent in each part: the darker, the longer. Point at a spot to see its time. A cursor that sits still counts
for up to 10 seconds at a time, so a mouse parked while you type or step away doesn't drown out everything
else; scrolling shows you're still there and keeps the time going.

Each monitor's map belongs to its position and resolution. Change either and that monitor starts a new map;
change back and the old one returns.

### Road trip

Your cursor miles also move you along a real route, stop by stop. You start on the **Las Vegas Strip**
(about 4.7 mi); the stats window's **Road trip** tab shows a drawn map with where you are, every stop and
the day you reached it, and when you'll arrive at your recent pace. A tray pop-up tells you each time
you reach a stop. Change route from the tab or the tray menu's **Road trip route** (it asks before
throwing away a trip in progress):

| Route | About |
| --- | --- |
| Las Vegas Strip | 4.7 mi |
| Manhattan on foot | 7.4 mi |
| San Francisco sights | 16.7 mi |
| Road to Hana, Maui | 52 mi |
| Pacific Coast Highway | 460 mi |
| Route 66 | 2,448 mi |

The routes are built into the app, so nothing is downloaded. Stop positions are real; distances
between stops are close estimates rather than turn-by-turn road measurements.

Your totals are saved every minute, and when you exit, sleep or sign out, to
`%LOCALAPPDATA%\MouseOdometer\odometer.json`, and the heatmap to `heatmap.json` beside it. Exit the app and
delete a file to start that part over. Nothing leaves your PC. **Pause tracking** pauses all of it.

## How the distance is measured

- A low-level mouse hook gets every cursor move. Each step is converted from pixels to inches using
  the monitor's **real pixels per inch** (Windows' "raw DPI", which comes from the size the monitor
  reports about itself), so the miles are real on-screen miles, not a guess. Monitors that report
  nothing sensible (some TVs, projectors and virtual machines) fall back to 96 pixels per inch.
- Pushing the mouse against the edge of the screen doesn't count; the cursor isn't moving.
- Moves from a touch screen or pen, and moves made by software (remote-control and mouse-sharing
  tools, automation), are not counted.
- After sleep, the lock screen, a monitor change, or a gap where Windows hid the mouse from the app
  (for example while an "administrator" window is in front), it starts fresh from where the cursor
  is, instead of drawing one long straight line.
- Days follow your PC's local date. Weeks start on the first day of the week for your Windows region
  setting (Sunday for US English).
- Scrolling uses your Windows "lines to scroll" setting to turn the wheel's movement into lines. If the
  wheel is set to scroll one screen at a time, each notch counts as a page. Apps can scroll by their own
  amounts, so pages are a fair estimate rather than a measurement. Scrolling made by software isn't counted.

## What was and wasn't tested

The app was built on Linux, where the MSTest and Moq tests of its core logic run. It has also been run on a
Windows PC, and it works. The automated tests cover only the core logic, not the windows, tray icon,
mouse hook or monitor size lookup.

The Scrolling and Heatmap tabs, added in version 1.1, haven't been run on Windows yet.

## Build from source

Requires the .NET 10 SDK. It builds on Windows, macOS or Linux (it uses `EnableWindowsTargeting`),
but only runs on Windows.

```
dotnet test
dotnet publish src/MouseOdometer.App -c Release -r win-x64 -p:SelfContained=false -p:PublishSingleFile=true -o publish
```

For the standalone build, add `-p:SelfContained=true -p:EnableCompressionInSingleFile=true`.

### Layout

- `src/MouseOdometer.Core` - plain .NET, no Windows calls: the odometer maths (`Odometer`), daily
  totals, records and leaderboards (`OdometerLog`), scrolled pages (`ScrollOdometer`), time per spot
  (`CursorHeatmap`), one switch for pausing them all (`MouseTracker`), road trips (`RoadTrip`, `Routes`), formatting,
  and the JSON files (`JsonOdometerStore`, `JsonHeatmapStore`).
- `src/MouseOdometer.App` - the Windows part: tray icon and menu, stats window, route map, heatmap, mouse hook, monitor
  DPI lookup, "start with Windows".
- `tests/MouseOdometer.Core.Tests` - MSTest + Moq tests for the core.
