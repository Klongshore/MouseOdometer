# Mouse Odometer

A small Windows tray app that counts how far your mouse cursor travels, in miles (or kilometres),
keeps a total for every day, and ranks your best days and weeks against yourself.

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
- **Right-click** the icon: quick totals, **Units** (miles / kilometres), **Pause tracking**,
  **Start with Windows**, **About** (shows each monitor's detected pixels-per-inch and where your data
  lives), and **Exit**.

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
`%LOCALAPPDATA%\MouseOdometer\odometer.json`. Delete that file to start over.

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

## What was and wasn't tested

The app was built on Linux, where the MSTest and Moq tests of its core logic run. **It hasn't been run on
Windows yet**, so the windows, tray icon, mouse hook and monitor size lookup
haven't been tried on a real PC. Please treat the first session as a trial.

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
  totals, records and leaderboards (`OdometerLog`), road trips (`RoadTrip`, `Routes`), formatting,
  and the JSON file (`JsonOdometerStore`).
- `src/MouseOdometer.App` - the Windows part: tray icon and menu, stats window, route map, mouse hook, monitor
  DPI lookup, "start with Windows".
- `tests/MouseOdometer.Core.Tests` - MSTest + Moq tests for the core.
