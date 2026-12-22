# Focus sessions and sounds

## Timer

Select **Focus** for 25 minutes. Start, pause or resume from the same button. The thin bar tracks elapsed time. Reset returns to the full duration and unlocks the mode chooser. **Custom** allows 1–180 whole minutes. Hold either adjustment button for faster changes.

With **Break reminders** enabled, completing a Focus session queues a five-minute break, or a fifteen-minute break after every fourth session. Choose Start when ready. Completing either break queues the next Focus session. Each interval ends with a notification request to the host. Disabling break reminders retains the completion request and leaves the finished timer at zero, ready to restart. Custom countdowns never increase the session count. The count and current interval last only until TopBar exits.

When the bar is compact, use the centre button to pause or resume. The square stops and resets a focus timer. During a break, the arrow returns to Focus. If music is playing, the button on the right controls audio separately.

The timer uses elapsed time from a monotonic clock. A delayed dispatcher callback recalculates the remaining duration instead of subtracting one second per callback. It does not wake a sleeping computer. Notifications due during sleep can be delivered only after Windows resumes and the dispatcher runs again.

## Sound scenes

Choose a scene, press **Play** and adjust the slider. Change scenes while playing or choose **Stop**. Playback and the timer are independent. A timer ending, pausing or resetting leaves your audio alone.

| Scene | Local synthesis |
| --- | --- |
| Study | Eight bars at 68 BPM with soft attacks, overlapping notes, stereo panning and cross-fed delays. |
| Rain | Band-limited stereo noise with brief pitched droplet accents. |
| Calm | Low-frequency filtered noise with slowly varying swells. |
| Jazz | An original eight-bar swing at 90 BPM with electric piano, walking bass and soft brush accents. |

The synthesizer renders 48 kHz stereo samples on demand. The slider changes the gain of these samples alone. No audio files, network stream, microphone, account or external player are required. Playback uses the Windows default output via [NAudio WASAPI](https://www.nuget.org/packages/NAudio.Wasapi/2.2.1) in shared mode. If a device disappears or playback is interrupted, check the Windows output and start the scene again.

## Verification

The focus tests advance a controllable clock through pauses, delayed ticks, four-session cycles and duration limits. They also inspect generated samples for finite output, stereo variation, array boundaries and mute behavior. No physical output device is opened by these tests.

Before shipping, listen through speakers and headphones at a low starting volume. Check long playback and scene changes for clicks, default-device replacement and unplugging. Verify timer notifications after sleep, Windows notification suppression, and keyboard navigation through the mode selector, adjustment buttons, playback button and volume slider.
