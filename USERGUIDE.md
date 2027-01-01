# 🎧 AirPods Utility App for Windows 11: User Guide

## Installing and starting

1. Unblock and extract the zip, then double-click `build.cmd` to create `AirPodsUtilityApp.exe`. It needs 64-bit Windows 11 and nothing else installed.
2. Double-click the program. Only one copy runs at a time, and it does not automatically start with Windows.
3. To move it to another PC, copy the `.exe`.

## What it looks like

An illustration of the layout with example values.

```
Tray icon (left, right, case)     █ █ ▄

Pop-up panel
┌──────────────────────────────────────┐
│ AirPods 4                            │
│ ● Connected · A3050 / A3053 / A3054  │
│                                      │
│ Left     ████████░░   80%            │
│ Right    ███████░░░   70%            │
│ Case     █████░░░░░   50% ⚡          │
│                                      │
│ Last update 01/01/2027 14:05         │
└──────────────────────────────────────┘
```

## Tray icon

- Three upright bars show left, right and case, in that order. Bar height is the battery level. AirPods Max has one bar.
- Green means above 20%, orange-red means 20% or below, and grey means the reading is old or the AirPods are not connected.
- Hover to see the percentages. If disconnected, the text ends with “(not connected)”.
- If you cannot see it, click the **^** arrow near the clock and drag the icon onto the taskbar.

## Pop-up panel

Left-click the icon to open the panel at the bottom right of the screen. Click anywhere else to close it.

| Panel item | What it shows |
| --- | --- |
| Title | Model name, or “Unknown model” with its code; “AirPods” before the first detection |
| Status line | Connected or Not connected, and the possible model numbers for that model |
| Left, Right, Case | Level bar and percentage; `--` if never received |
| Lightning symbol | That item was charging at its latest fresh reading |
| Bottom line | Time of the latest reading, or a prompt to open the case |

The panel follows the Windows light or dark app theme.

## Right-click menu

- **Open** shows the panel.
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

The app has no network code. The app has no warnings, notifications, settings screen, history or audio controls. The diagnostic log can include the names of connected Bluetooth devices and data from nearby Apple audio devices.
