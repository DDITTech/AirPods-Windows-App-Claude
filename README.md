# 🎧 AirPods Utility App for Windows 11

A small system tray app that shows the battery level of Apple AirPods connected to your PC. It runs entirely on the computer, with no network code and no third-party libraries.

<br>

## 🌟 Features

- Tray icon in three styles: bars, percentage or AirPods shape
- AirPods and case graphics, charging and "last seen" labels, and a low battery icon
- History tab with a 24-hour chart
- Pop-up panel with model name, model numbers, connection status, levels, and charging state
- Greyed-out values when a reading is old or the AirPods are disconnected
- Follows the Windows light or dark theme
- Optional diagnostic log

<br>

## 📝 Requirements

- 64-bit Windows 11
- Nothing else to install: it builds with the C# 5 compiler included in Windows

<br>

## 🏗️ Build and run

1. Download the repository (**Code > Download ZIP**).
2. Right-click the ZIP, choose **Properties**, tick **Unblock** if shown, then extract it.
3. Double-click `build.cmd`. It creates `AirPodsUtilityApp.exe` in the same directory.
4. Run `AirPodsUtilityApp.exe` and look for the bars near the clock. If they are hidden, click the **^** arrow and drag the icon onto the taskbar.
5. With the AirPods connected, put them in the case, open the lid and wait about 15 seconds.

To use it on another PC, copy `AirPodsUtilityApp.exe`.

<br>

## 💻 Usage

- **Hover** over the icon to see the percentages.
- **Left-click** to open the panel. Click elsewhere to close it.
- **Right-click** for Open, Tray icon style, Write diagnostic log and Exit.

Bars are green above 20%, orange-red at 20% or below, and grey when out of date.

<br>

## 🔖 Limitations

- Levels are shown in 10% steps.
- Another pair of the same model nearby could be mistaken for yours.
- The broadcast format is not published by Apple, so a firmware update could stop readings.
- Model names and numbers are built into the app and may be incomplete.
- There are no Windows notifications, and it does not automatically start with Windows.

<br>

## 🔧 Troubleshooting

If no reading appears, right-click the icon, select **Write diagnostic log**, open the case and wait 30 seconds. The log is saved as `airpods-log.txt` beside the program in the same directory.

> **Privacy:** the log can include the names of all connected Bluetooth devices and data from nearby Apple audio devices.

<br>

## 📢 More Information

See the [user guide](USERGUIDE.md) for more details on each feature and [changelog](CHANGELOG.md) for version history. Released under the [MIT License](LICENCE.md).

<br>

## ⚠️ Disclaimer

> [!WARNING]
> This application and project were developed with AI assistance. The software is provided "as is" without any warranty. DDITTech is not responsible for any errors, damages, or misuse resulting from the use of this application.

*This project is not affiliated with or endorsed by Apple.*
