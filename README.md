# 🎧 AirPods Utility App for Windows 11

A small system tray app that shows the battery level of Apple AirPods connected to your PC. It runs entirely on the computer, with no network code and no third-party libraries.

## 🌟 Features

- Tray icon with three bars for left, right, and case (one for AirPods Max)
- Pop-up panel with model name, model numbers, connection status, levels, and charging state
- Greyed-out values when a reading is old or the AirPods are disconnected
- Follows the Windows light or dark theme
- Optional diagnostic log

## 📝 Requirements

- 64-bit Windows 11
- Nothing else to install: it builds with the C# 5 compiler included in Windows

## 🏗️ Build and run

1. Download the repository (**Code > Download ZIP**).
2. Right-click the ZIP, choose **Properties**, tick **Unblock** if shown, then extract it.
3. Double-click `build.cmd`. It creates `AirPodsBattery.exe` in the same directory.
4. Run `AirPodsBattery.exe` and look for the bars near the clock. If they are hidden, click the **^** arrow and drag the icon onto the taskbar.
5. With the AirPods connected, put them in the case, open the lid and wait about 15 seconds.

To use it on another PC, copy `AirPodsBattery.exe`.

## 💻 Usage

- **Hover** over the icon to see the percentages.
- **Left-click** to open the panel. Click elsewhere to close it.
- **Right-click** for Open, Write diagnostic log and Exit.

Bars are green above 20%, orange-red at 20% or below, and grey when out of date.

## 🔖 Limitations

- Levels are shown in 10% steps.
- Another pair of the same model nearby could be mistaken for yours.
- The broadcast format is not published by Apple, so a firmware update could stop readings.
- Model names and numbers are built into the app and may be incomplete.
- There are no notifications or history, and it does not automatically start with Windows.

## 🔧 Troubleshooting

If no reading appears, right-click the icon, select **Write diagnostic log**, open the case and wait 30 seconds. The log is saved as `airpods-log.txt` beside the program in the same directory.

> **Privacy:** the log can include the names of all connected Bluetooth devices and data from nearby Apple audio devices. Check it and remove personal details before attaching it to an issue.

## 📢 More

See the [user guide](USERGUIDE.md) for more details on each feature and [CHANGELOG.md](CHANGELOG.md) for version history.


## ⚠️ Disclaimer

> [!WARNING]
> This application and project was developed with AI assistance. The software is provided "as is" without any warranty. DDITTech is not responsible for any errors, damages, or misuse resulting from the use of this application.

*This project is not affiliated with or endorsed by Apple.*
