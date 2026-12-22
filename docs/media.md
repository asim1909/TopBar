# Media and quick controls

## Playback

Start a song in Spotify, YouTube Music or another compatible player. TopBar listens for [Windows media sessions](https://learn.microsoft.com/uwp/api/windows.media.control.globalsystemmediatransportcontrolssessionmanager). It needs no streaming service login, browser extension or direct access to open tabs.

- **Auto · Follow playback** prefers the current Windows session when it is playing. If it is paused, TopBar keeps the previous player if it is playing, then looks for another active session. When all players are paused, the Media panel can still show a player.
- **Pinned** keeps a selected session even while it is paused. Open the source menu to return to Auto. Closing that session, hiding TopBar or disabling Media also clears the pin. Players with the same name are numbered in the menu.
- **Compact controls** show previous, play or pause, and next. Pausing here briefly keeps a resume button available when the same session stays selected. With a focus timer running, click the track to expand Media or use the separate music button. Without a timer, a soundscape and a playing app share priority. Put Media ahead of Soundscapes in Settings to prefer the app.

### Missing a song?

Check that Windows shows the player in its own media controls, then open **Media** and check for a pinned source. YouTube Music and other web players can appear under Chrome, Edge, Firefox or Brave. A browser name alone cannot identify a site. If the player publishes no session, use the controls in that player.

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

The routing tests cover source labels, playing and paused players, pinning and missing sessions. Timeline tests use explicit timestamps. These tests make no changes to the computer. For live verification use a test desktop with permission to adjust the devices. Record the original volume, microphone mute and brightness first. Restore each value after testing.

1. Start two compatible players. Switch players during track changes and confirm the cover, controls and title remain in sync. Close the selected player.
2. Try a paused track, a live stream without duration and a player that disables skipping. Verify the corresponding timeline and control states.
3. Connect a second output, select it in Windows, adjust the volume from both places and disconnect it. Verify that a missing endpoint never displays a made-up level.
4. Check the named microphone against Windows communications settings. Test endpoint mute outside a live call.
5. Try an internal panel and an external monitor. Confirm unsupported brightness offers settings instead of a disabled or inaccurate slider.
6. Hide and reopen TopBar, then switch between light and dark appearance. Check keyboard focus, accessible button names, long metadata, reduced motion and display scaling.
