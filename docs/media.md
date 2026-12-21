# Media and quick controls

## Playback

TopBar follows the current [Windows media session](https://learn.microsoft.com/uwp/api/windows.media.control.globalsystemmediatransportcontrolssessionmanager). Start a song or a video that appears in the Windows media controls. If several apps publish sessions, select **Switch player** to cycle through them. The selection lasts until that session closes or the overlay is hidden. Apps can publish multiple sessions with the same source label.

Windows decides which sessions TopBar can see. Some browsers, private tabs, protected content and players expose limited information. Previous, play, pause and next follow the capabilities reported by the selected player. The playback bar appears only for a timeline with a positive duration. The position between updates is an estimate based on the reported timestamp and playback rate. A paused player stays at its reported position.

TopBar reads the player-provided thumbnail in memory, with limits on input size and decoded dimensions. It does not search online for cover art. A music glyph replaces missing or unsupported images. Track details and device names stay in memory.

## Devices

- The speaker slider adjusts the Windows default multimedia output. It affects other apps using that output. The speaker button toggles mute separately.
- **Change output** opens [Windows Sound settings](https://learn.microsoft.com/windows/apps/develop/launch/launch-settings). Choose the device there. The volume slider follows the new default through [Core Audio notifications](https://learn.microsoft.com/windows/win32/coreaudio/device-events). Routing a particular app to a different device may override the default.
- **Mute mic** and **Unmute mic** affect the named default communications input across apps. This control does not record audio or open a capture stream. Conferencing apps can have separate mute states or use another microphone.
- The brightness slider targets the first active display exposing Windows [WMI brightness controls](https://learn.microsoft.com/windows/win32/wmicoreprov/wmisetbrightness-method-in-class-wmimonitorbrightnessmethods), typically a laptop panel. It reads the brightness on opening and after adjustments. External displays may need their own controls. Use **Display** for Windows settings.
- **Bluetooth** opens the Windows Bluetooth page. Changing devices can briefly interrupt audio.

Volume, microphone and brightness changes affect Windows immediately and can persist after TopBar closes.

## Implementation and verification

The two panels share a dispatcher-owned `MediaHub`. Player and endpoint events drive updates. The one-second visual progress timer runs only while a visible player has a valid, playing timeline. Display driver calls run off the UI thread and slider changes are coalesced. Hiding the overlay disconnects endpoints and the current player. Exiting releases callbacks.

The timeline tests use explicit timestamps and make no changes to the computer. For live verification use a test desktop with permission to adjust the devices. Record the original volume, microphone mute and brightness first. Restore each value after testing.

1. Start two compatible players. Switch players during track changes and confirm the cover, controls and title remain in sync. Close the selected player.
2. Try a paused track, a live stream without duration and a player that disables skipping. Verify the corresponding timeline and control states.
3. Connect a second output, select it in Windows, adjust the volume from both places and disconnect it. Verify that a missing endpoint never displays a made-up level.
4. Check the named microphone against Windows communications settings. Test endpoint mute outside a live call.
5. Try an internal panel and an external monitor. Confirm unsupported brightness offers settings instead of a disabled or inaccurate slider.
6. Hide and reopen TopBar, then switch between light and dark appearance. Check keyboard focus, accessible button names, long metadata, reduced motion and display scaling.
