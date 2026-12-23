# OrbitalDeskXR: YouTube demo script (target 2:40, hard cap 3:00)

**Setup before recording**
* PICO Emulator 6.3.1 running, app already installed.
* Fresh state: `pico-cli app uninstall com.orbitaldesk.xr --yes`, then reinstall, so the 3 starter tasks show.
* Notes empty.
* Record the emulator window at 1080p with system audio and microphone. Keep the cursor visible.
* Optional: push `orbitaldesk.env` for the live-Claude segment, or record that segment in mock
  mode and show the live mode switch.

| Time | On screen | Voice-over |
|---|---|---|
| **0:00-0:08** | Cold open: the app is **already running** on the PICO Emulator, three panels curved around the desk. The cursor taps **Orbit >** and the panels swing around. | "This is OrbitalDeskXR, an AI workspace that orbits your desk on PICO OS 6." |
| **0:08-0:15** | Title card in the corner: *OrbitalDeskXR · Unity 6.3 · PICO Spatial · Claude Opus 5.5*. Tap **Reset View**. | "Three panels: an AI copilot, a task orbit and a focus timer, all hands-free spatial UI." |
| **0:15-0:40** | AI panel: tap **Summarize Tasks**, and the status and next step appear. | "The assistant reads my live workspace. It knows my tasks, notes and timer, and tells me what to do next." |
| **0:40-1:10** | Tap **Plan Focus**. Zoom on the green *Agent:* line, then pan to the Task panel (new tasks) and the Focus panel (timer running, plan in notes). | "It doesn't just talk, it acts. One tap: it picks my top task, adds follow-up steps, writes a plan to my notes and starts a 25-minute focus timer. That's the agentic loop, structured actions the app runs safely." |
| **1:10-1:35** | Task panel: complete a task (it turns green), remove one, tap the new-task box, type `ship demo` on the spatial keyboard, then **Enter**. | "Tasks persist on the device. Tap to complete, X to remove, and a built-in spatial keyboard for quick capture." |
| **1:35-1:55** | Focus panel: **Pause**, **Resume**, preset **15 min**. Type into notes: `Can we ship the demo friday?` | "Focus mode with presets, and a scratchpad, for example a message I need to answer." |
| **1:55-2:15** | AI panel: tap **Draft Reply**, and the reply appears and is saved to notes. Point at the mode badge **LIVE: CLAUDE** (or toggle it). | "Draft Reply answers that note. Live mode runs on Claude Opus 5.5 through the Messages API. With no key, a built-in mock speaks the same action protocol, so judges can test instantly." |
| **2:15-2:30** | Dock: hide and show panels, **< Orbit**, **Reset View**. Relaunch the app quickly to show that tasks persist. | "Toggle panels, orbit them, reset the view, and everything is still here after a restart." |
| **2:30-2:40** | End card: `github.com/Domain25/OrbitalDeskXR`, *MIT licensed*, *Install: `pico-cli app install OrbitalDeskXR.apk`*, track names. | "OrbitalDeskXR: Unity on PICO Spatial, an agentic workflow, a frontier model. Install the APK and try it on the emulator in a minute." |

**Recording tips**
* Show the app **live inside the first 10 seconds**; no slides before it.
* For live mode, keep prompts short, because effort `low` returns in a few seconds. Cut any wait
  longer than 2 s.
* Captions on. Keep the voice-over under 330 words.
* Don't show any API key, the `.env` file or terminal history on screen.
