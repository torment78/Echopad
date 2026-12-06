# Unsigned Dev Release

Version: **1.1.0-dev.20261206.2** · Windows x64 · Prerelease

## Changes

- Separate **Trim IN** and **Trim OUT** MIDI controls in **Settings → Shortcuts**. Each control uses an absolute CC knob and needs no keyboard binding or endpoint-selection button.
- One continuous **0–127 (00–7F)** range across the full clip. The midpoint is an ordinary position; movement does not change direction there. Repeated values stay at the same position.
- Simplified **Learn** captures the MIDI channel and CC number on the first message, including zero, and displays live decimal/hex values. **Reverse direction** mirrors the range. Existing saved rotary assignments are retained.
- Positions round to **10 ms**, with exact clip boundaries preserved. A 15-second clip has about 118 ms between CC positions; the existing **±10 ms nudge** shortcuts provide fine adjustment.
- Trim stops at the clip boundaries, and IN/OUT cannot cross. The minimum retained clip is 1 ms.
- In Edit mode, pressing a MIDI pad selects it and previews it through the monitor. A persistent **cyan-white outer outline** keeps the selected pad visible after playback stops. Both trim knobs follow that selection; mouse and keyboard pad activation select it too.
- Leaving Edit mode hides the outline and disables rotary trimming. Changing profiles clears the old selection. Trim changes save to the pad and active profile; the control assignments remain global.
- Updated illustrated guides cover the new shortcut cards, Learn dialog and pad selection.

The existing startup/tray controls, dark branded installer, local/VBAN routing, 15-second rolling capture, profile switching, PNG pad artwork and installer updater remain included. This is the normal EchoPad application; VST endpoints are separate future work.

## Validation

**187 Windows Release regression checks pass**, including every absolute CC position, both sweep directions, midpoint behavior, reversed ranges, repeated-value stability, short clips, exact endpoints, 10 ms nudges, saved-binding compatibility, native MIDI Learn callbacks, channel isolation, profile persistence, modal input blocking, monitor-preview dispatch and persistent selection after playback-ended callbacks.

The suite also covers rolling capture, WAV export, waveform loading, copy gestures, hotkeys and MIDI thresholds, profile linking, startup/tray lifecycle, data migration, PNG rendering, installer downloads and WPF settings layout. Audio and MIDI are simulated in automated tests; the requested absolute CC behavior was separately confirmed in a manual controller test before packaging. A real installation over personal saved data and every possible hardware configuration are not covered by these checks.

## Downloads and signing

- **Unsigned Setup EXE:** self-contained Windows x64 installer with the dark EchoPad waveform artwork. Default installation folder: `C:\Program Files\ElkaSoft\EchoPad`.
- **Windows x64 unsigned ZIP:** extract the complete ZIP before running `Echopad.App.exe`. Includes the runtime, illustrated guides and promotional graphics.
- **Graphics ZIP:** portrait and landscape artwork, horizontal preview and reference icon.
- **SHA256SUMS.txt:** checksums for all three downloadable packages.

This is an **unsigned development prerelease**. Signing is planned for a future release. Settings, profiles, imported PNGs and captures use `%LOCALAPPDATA%\ElkaSoft\EchoPad`. Older saves are migrated with originals retained. ZIP and installed builds share this user-data folder.

Development builds can find this version through **Settings → Updates → Check for updates**. Supported versions offer a verified installer download, save settings, close EchoPad and launch Setup. Stable builds continue to check the stable release channel.

See the [illustrated setup guide](SETUP.md), [MIDI trim guide](ROTARY-TRIM.md) and [backup/data locations](SETUP.md#saved-data-and-backups).
