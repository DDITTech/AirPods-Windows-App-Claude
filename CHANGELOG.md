# Changelog

All notable changes to this application will be documented in this file.

This changelog format is based on [Keep a Changelog v1.1.0](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning v2.0.0](https://semver.org/spec/v2.0.0.html). All dates and time follow the standard [ISO 8601](https://www.iso.org/iso-8601-date-and-time-format.html) (YYYY-MM-DD).


## [0.1.8] - 2027-01-01
Documentation only. The app code is the same as 0.1.1.

### Changed
- Modified various text files for formatting improvements


## [0.1.7] - 2027-01-01
Documentation only. The app code is the same as 0.1.1.

### Added
- USERGUIDE.md: illustration of the tray icon and pop-up panel.

### Restored
- PLAN.md: design mock-up, first-draft design ideas, and the mini widget and Widgets board ideas.


## [0.1.6] - 2027-01-01
Documentation only. The app code is the same as 0.1.1.

### Added
- USERGUIDE.md: features and how to use them, moved from PLAN.md.

### Changed
- PLAN.md: now contains planning information only.
- README.md: added a link to the user guide.


## [0.1.5] - 2027-01-01
Documentation only. The app code is the same as 0.1.1.

### Changed
- Replaced README.txt with README.md, rewritten for GitHub.


## [0.1.4] - 2027-01-01
Documentation only. The app code is the same as 0.1.1.

### Changed
- PLAN.md: added Planning and Design as level 2 headings with divider lines around them, and moved the other headings down one level.


## [0.1.3] - 2027-01-01
Documentation only. The app code is the same as 0.1.1.

### Changed
- PLAN.md: replaced the design section with a detailed guide to the app as built, moved to the end. Planning sections are unchanged.
- README.txt: corrected what the diagnostic log can contain.


## [0.1.2] - 2027-01-01
Documentation only. The app code is the same as 0.1.1.

### Added
- PLAN.md: the latest plan and design document in Markdown.


## [0.1.1] - 2027-01-01
Build fix. Not yet confirmed to compile on Windows.

### Fixed
- Build error CS0012/CS1929: removed the dependency on System.Runtime.WindowsRuntime.dll, which needed a Windows SDK file.

### Changed
- Added a small built-in helper to wait for Windows Bluetooth queries.
- build.cmd now also references Windows.Networking.winmd.
- Updated the version number in the source and README.


## [0.1.0] - 2027-01-01
First version of the app. Failed to build (fixed in 0.1.1).

### Added
- Tray icon with three bars (left, right, case); hover for percentages.
- Pop-up panel with model name, model numbers, connection status, levels and charging state.
- Greyed-out last values when a reading is old or AirPods are disconnected.
- Single-bar view for AirPods Max.
- Light and dark theme following Windows.
- Optional diagnostic log.
- Last reading saved to a local file.
- build.cmd and README.txt.


## [0.0.0] - 2027-01-01
Planning and design only, no code.

### Added
- Plan and design document.
- Requirements: local only, small single program, nothing to install, all AirPods types, information only (no notifications, no start with Windows).
