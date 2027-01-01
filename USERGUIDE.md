# 🎧 AirPods Utility App for Windows 11: User Guide

## Installing and starting

1. Unblock and extract the zip, then double-click `build.cmd` to create `AirPodsUtilityApp.exe`. It needs 64-bit Windows 11 and nothing else installed.
2. Double-click the program. Only one copy runs at a time, and it does not automatically start with Windows.
3. To move it to another PC, copy the `.exe`.

## Tray icon

Right-click the icon and choose **Tray icon style**. Your choice is remembered.

| Style | What it shows |
| --- | --- |
| Bars | Left, right and case as three bars (one for AirPods Max) |
| Percentage | The lower of the two earbud levels as a number |
| AirPods shape | Two earbuds, each coloured by its level (headphones for AirPods Max) |

Green means above 20%, orange-red 20% or below, and grey out of date. A red dot means something is low and not charging. Hover to see all percentages.

## Pop-up panel

Left-click the icon to open the panel, and click elsewhere to close it. It has two tabs.

- **Battery:** a graphic, level bar and percentage for each earbud and the case. The label reads Charging, Low battery, Seen just now, Last seen (time) ago or Not seen yet. A red battery icon marks 20% or below.
- **History:** a chart of the last 24 hours for the current model. Gaps mean no readings. Up to 7 days are saved in `airpods-history.csv` beside the program; delete that file while the app is closed to clear it.

There are no Windows notifications.

## Right-click menu

- **Open** shows the panel.
- **Tray icon style** changes the icon.
- **Write diagnostic log** turns logging on or off. It is off each time the app starts. The log, `airpods-log.txt`, is saved beside the program and stops growing at about 1 MB.
- **Exit** closes the app.

## Getting a reading

1. Connect your AirPods to the PC for audio.
2. Put them in the case and open the lid near the PC.
3. Wait about 15 seconds. The case level may only appear while an earbud is in the case.

## How readings behave

- The app checks the connection every 5 seconds and accepts broadcasts only while AirPods are connected.
- AirPods are recognised by Apple’s device ID together with a model code the app knows, or by “AirPods” in their name.
- Levels come in 10% steps.
- A value turns grey 2 minutes after it was last received. If one part stops reporting, its last value stays.
- Very weak signals are ignored. When the model is known, other models are ignored, and stronger signals are preferred. A nearby pair of the same model could still be mistaken for yours.
- Switching to a different AirPods model clears the old readings.
- The last levels and their times are saved in `airpods-state.txt` beside the program, so they survive a restart.

## Privacy and limits

The app has no network code. The app has no warnings, notifications, settings screen or audio controls. The diagnostic log can include the names of connected Bluetooth devices and data from nearby Apple audio devices.
