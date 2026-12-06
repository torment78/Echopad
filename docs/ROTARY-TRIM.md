# MIDI rotary trim

Version **1.1.0-dev.20261206.2** · Windows x64 · Unsigned development release.

## Assign the controls

Select your MIDI input in **Settings → MIDI & colors**, then open **Shortcuts** and scroll to **Trim IN · MIDI rotary** and **Trim OUT · MIDI rotary**. Each needs a different absolute MIDI CC control; neither has a keyboard binding.

![MIDI rotary controls in Shortcuts](images/current/settings-Rotary.png)

Click **Learn** and move the knob. EchoPad captures the first MIDI channel and CC number, even if the first value is zero. The dialog shows the current value in decimal and hex. Choose **Use control** to save it, **Start again** to capture another control, or **Cancel** to keep the previous assignment. **Reverse direction** mirrors the range.

![Learn an absolute CC knob](images/current/rotary-Learn.png)

The control uses one continuous **0–127 (00–7F)** range across the full clip. The first message sets the position immediately. The midpoint has no special meaning and never changes the direction. Repeated values keep the same trim position. There is no encoder-mode detection or signed/relative decoder selection. Existing saved CC assignments and Reverse settings carry over from the previous local test build.

| CC position | Position within a 15-second clip |
| --- | --- |
| 0 / 00 | Beginning |
| 32 / 20 | 3.78 seconds |
| 63 / 3F | 7.44 seconds |
| 64 / 40 | 7.56 seconds |
| 96 / 60 | 11.34 seconds |
| 127 / 7F | End |

Positions are rounded to **10 ms**, with exact clip boundaries preserved. With 128 CC positions across 15 seconds, adjacent positions are about 118 ms apart; the existing **±10 ms nudge** shortcuts provide fine adjustment. The other trim endpoint can restrict the available position, as described below.

## Select and trim a pad

![Selected stopped pad with a cyan-white outline](images/current/main-Rotary-selection.png)

1. Enable **Edit mode** using the on-screen button or your MIDI shortcut.
2. Press a loaded pad on your MIDI device. It becomes selected and previews through the monitor output.
3. The selected pad has a cyan-white outer outline. The outline stays visible when playback ends or is stopped.
4. Turn the IN knob to position the start, and the OUT knob to position the end. The existing Select IN/OUT buttons are not required.
5. Press another pad to transfer the selection and both rotary controls to it. Mouse and keyboard pad activation select the target too. The next CC message sets that pad's trim position.

IN stops at zero and before OUT; OUT stops after IN and at the clip duration. The minimum retained clip is 1 ms. Repeated values at a boundary do not accumulate movement or wrap around. When the other endpoint restricts a knob, trim stays at the boundary until the knob's absolute position comes back into the allowed range.

Trim changes save to the current pad and active profile. Control assignments are global. Leaving Edit mode hides the selection outline and disables rotary trimming; switching profiles clears the old selection until you press a pad in the new profile. An empty pad has no audio to trim. Other pad actions, including capture on an armed empty pad and playback toggling, keep their existing behavior.

## Test checklist

- Keep your saved assignments, or Learn two different absolute CC knobs, then close Settings.
- Enable Edit, press a loaded MIDI pad, and confirm its outline remains after playback ends.
- Sweep IN from 00 through the midpoint to 7F and back. It should move continuously across the clip, stopping before OUT.
- Sweep OUT through the full range and back. It should stop after IN and at the clip end.
- Check the ±10 ms nudge controls for finer adjustment.
- Press another MIDI pad and confirm only that pad changes.
- Leave Edit mode and verify the knobs no longer change trim.
- Reopen Settings and verify the bindings and Reverse settings are retained.

The automated checks exercise all 128 positions, both sweep directions, reversal, repeated values, short clips, endpoint clamping, saved bindings, selection, monitor-preview dispatch and playback-ended callbacks. They use isolated settings and a fake audio engine; the absolute CC behavior was also confirmed in a manual MIDI controller test before release. Other controller and audio setups remain dependent on their configuration.
