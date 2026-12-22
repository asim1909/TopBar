# TopBar roadmap

The [public preview](README.md) includes eight panels, customizable placement, a tray menu and compact controls. The remaining release work centers on Windows compatibility, performance and distribution.

## Before the first signed release

- Verify switching and pinning with Spotify, YouTube Music in a browser and a second desktop player. Check missing artwork, a closed tab, paused playback and changes during a focus session.
- Test the [audio and display controls](docs/media.md#devices) on physical devices. Check sleep, wake, headphones, microphone mute and supported laptop brightness.
- Check Narrator, keyboard navigation, reduced motion and contrast themes. Test fullscreen apps and moving between displays at 100%, 125%, 150% and 200% scaling.
- Measure startup and idle usage across repeated launches on physical laptops. Trace memory over long sessions and repeated show, hide and player changes. Investigate working set above the 100 MB target.
- Sign the portable app and installer with a trusted code-signing identity. Test launch under Smart App Control, then verify installation, upgrade and removal on clean Windows 11 systems.

## Performance baseline

The [Windows run for 9e00ec3](https://github.com/asim1909/TopBar/actions/runs/50988334101) recorded a first clickable bar at 1.026 seconds. Over 15.01 seconds at idle, TopBar used 31.25 ms of CPU time (0.208% of one core). The working set was 114.54 MiB and private bytes were 33.43 MiB.

This short sample predates automatic media source selection. It met the startup and CPU targets on that runner. The working set exceeded the memory target. Private bytes measure a different quantity. Repeat the measurements on real hardware before making release claims.

See the [contribution guide](CONTRIBUTING.md) to help with an item.
