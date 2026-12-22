# TopBar · Stay in flow.

## A clock at the edge of a workspace

TopBar is a small Windows 11 utility that sits at the top centre of the desktop. The first design study uses local time and date to explore a practical question. Can a glanceable control earn a place above a maximised window without getting in the way of the person using it?

**Scope** — These notes preserve the initial clock study and evaluation plan. See the [current preview](../README.md) for the full set of panels. No interview, observation, competitor comparison or usability result has been collected for this study. Build checks and performance measurements answer separate engineering questions.

## Who might benefit

The initial audience is people who write, study or develop software on a Windows laptop, often in a maximised window. A person who hides the taskbar might value a persistent clock. Someone working across many browser tabs might find the same clock obstructive. Recruit both. Include people who rely on keyboard navigation, display scaling or reduced motion.

The existing Windows clock gives this study a demanding baseline. If checking the date already takes little effort, a persistent overlay needs to demonstrate a benefit that outweighs its cost in screen space.

## Design hypotheses

| Hypothesis | Observation that would change the design |
| --- | --- |
| A time-only pill gives enough context for most glances. | People repeatedly open the panel just to see the day. Try a short weekday in the resting view. |
| A brief dwell distinguishes intentional previews from crossings. | People trigger the preview during tab changes or abandon it before it appears. Revisit timing and placement independently. |
| A stable top edge helps people follow expansion and reverse it. | People lose the target, wait for movement to stop or overshoot the collapse control. Try a shorter transition or a fixed control position. |
| The tray is a discoverable place to quit a persistent utility. | People close the panel and assume the process has exited. Clarify the difference between collapse and exit. |

## A possible journey

Imagine drafting a message that needs today's date. The writer looks up for the time, pauses over the pill to see the date, then moves away to keep typing. Later they click the pill for a longer look and dismiss it before returning to the message. When they want the screen clear for a presentation, they quit from the notification area.

The crucial moment is the first keystroke after the preview. It should land in the draft, at the original insertion point. A successful date lookup with a lost caret would still fail this task.

## Information architecture and interaction

| Surface | Question it answers | Deliberate action |
| --- | --- | --- |
| Idle | What time is it? | Pause for more detail or click directly. |
| Compact | What day is it? | Move away to dismiss or click to keep the details visible. |
| Expanded | Can I take a closer look? | Inspect local time and date, use an available control or collapse. |
| System tray | How do I stop the utility? | Choose Exit. |

The diagram describes the intended review paths. Exit is available independently of the pill's current size.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Compact : Pointer dwells
    Compact --> Idle : Pointer leaves
    Idle --> Expanded : Click
    Compact --> Expanded : Click
    Expanded --> Idle : Collapse or click outside
```

**Priorities** — First protect the underlying workspace, including focus, click targets and a reliable way to exit. Then assess legibility and whether compact and expanded views each justify their footprint. Refine timing and decorative details after those paths work. This initial study covers the clock and overlay. Review the later media and productivity panels separately.

## Visual and accessibility criteria

These are starting points from the brief. Judge the rendered result at actual laptop size.

| Element | Design intent | Check |
| --- | --- | --- |
| Silhouette | A matte pill grows down from a stable horizontal centre. Start near 140 × 32, 220 × 40 and 420 × 180 DIPs. | Compare the visible edge with the area that intercepts clicks. Test around the rounded corners. |
| Type | Segoe UI Variable, clear numerals and quieter secondary text. Use an 8 DIP spacing rhythm. | Look for movement at minute changes, clipped long dates and ambiguous 12-hour labels. |
| Contrast | Use a restrained accent and readable foregrounds. Keep meaning in text and shape. | Review on light and dark backgrounds and in Windows contrast themes. |
| Motion | Allow about 280 ms to open and 220 ms to close. Let the next action interrupt a transition. | Reverse direction halfway through. With animation effects off, verify the same information and controls remain reachable. |
| Input | Give each action a descriptive accessible name and a visible focus indicator. | Inspect with Narrator. Try keyboard-only entry, traversal, Escape and exit. Record unreachable actions as gaps. |

The outer desktop window and the visible pill have different jobs. Expansion needs room to draw, but spare transparent space must pass clicks to the window below. Display scaling changes the relationship between layout units and screen pixels. Check alignment at 100%, 125%, 150% and 200% and repeat after a scale change. A visible pill can still obscure a tab even when every transparent pixel behaves correctly.

## Research plan

### Compare approaches

Use the same laptop, application layout, taskbar settings and tasks for each option. Start with the built-in Windows clock and calendar, then evaluate one pinned desktop clock, one expandable desktop utility and TopBar. Record product name, version, test date and any setup changes. Leave an unavailable or untested feature marked as such.

For each option, trace the steps to read the date and return to a draft. Count deliberate actions, unintended activations and obscured tab targets. Check keyboard access, reduced motion, exit discoverability and requested permissions. Document trade-offs for each workflow instead of combining them into one score.

### Interview before showing the design

1. Tell me about the last time you checked the date while working. What did you do next?
2. Which windows usually fill your screen? What controls do you use along their top edges?
3. How do you arrange or hide your taskbar, and why?
4. When has a floating utility interrupted you? How did you deal with it?
5. Which display or input preferences matter most to you during a long session?
6. What would make you keep or remove an always-visible desktop control?

### Run a first usability round

Plan six individual 25-minute sessions. Use a sample document and browser tabs containing no personal information. Ask permission to take anonymised notes. Do not record the screen, capture keystrokes or collect clipboard contents. Let participants stop at any time.

Alternate which clock each participant tries first. Use equivalent prompts and record the order because seeing the date once can make the second lookup easier. Stay silent through the first attempt, then ask the participant to explain what they expected.

| Prompt | Observe |
| --- | --- |
| “Add today's date to this draft, then finish the sentence.” | First action, time to correct entry, caret position and recovery steps. |
| “Switch among the marked tabs and return to the first one.” | Count accidental previews and blocked clicks over ten crossings near the top centre. |
| “Keep the date visible while you move the pointer elsewhere. Now put the screen back the way it was.” | Discovery of click-to-expand, persistence and dismissal. |
| “Stop TopBar completely. How can you tell it stopped?” | Route taken, help required and whether the process actually exited. |

Repeat critical paths with the participant's preferred input and motion settings. Afterward ask what felt intrusive, what was hard to read and whether they would keep the utility visible during normal work.

## How to decide

The following thresholds are proposed review criteria. A small formative round can identify problems but cannot establish population-wide success.

- **Discoverability** — Aim for at least five of six participants to expand, collapse and quit without hints. Report each task separately with its denominator.
- **Workspace integrity** — Investigate every case of focus loss on hover, text entered in the wrong place or a click blocked by transparent space. Treat a reproducible case as a release blocker.
- **Interference** — Report unintended previews per ten crossings for each person. Revisit dwell or placement if the same person encounters two or more.
- **Value** — Compare each person's time to resume typing and number of recovery steps against their Windows baseline. Record whether trial order or taskbar visibility changes the pattern. If the pill creates extra work, reconsider its resting footprint before adding features.

For the portfolio, keep a dated record of the build, device, scaling, task, observed behaviour, interpretation and proposed change. Preserve contradictory observations and retest changes against the same tasks. Obtain the owner's design approval separately from the study results.
