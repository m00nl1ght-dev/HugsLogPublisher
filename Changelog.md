
v2.2.3

- Redact GPU device ids from the log (PR #3)

v2.2.2

Platform information is now included by default, because it's critical for the
developers and troubleshooters to know this information when debugging various issues.

v2.2.1

- Fixed OnGUI hook breaking some custom UI components of other mods in 1.7

v2.2.0

- Added support for RimWorld 1.7
- Adapted platform information redaction to new log format
- Added experimental option that compacts log message stacktraces

v2.1.8

- Added option to share the previous log file (useful after crash to desktop)
- Fixed log file path not found in some Linux environments

v2.1.7

- Support for RimWorld 1.6

v2.1.6

- Updated gists token from upstream

v2.1.5

- Added support for alternative sharing platform (paste.gg)

v2.1.4

- Restore support for version info from Manifest.xml files
- Add support for mod meta version from About.xml (RW 1.5 only)

v2.1.3

- Repeated lines in the log are now consolidated before uploading
- Useless debug binding lines are now trimmed from the log before uploading
- Added SA prefix to error messages in the UI to indicate the standalone publisher

v2.1.2

- Added log upload button to the vanilla log window
- Fixed an issue with BetterLoading that occured when other mods throw startup errors

v2.1.1

- Fixed potential conflicts with old versions of some mods

v2.1.0

- Initial 1.5 support
