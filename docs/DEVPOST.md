# OrbitalDeskXR: Devpost project story (paste-ready)

**Tagline:** An AI copilot, a task orbit and a focus timer that float around your desk on PICO OS 6, and the AI doesn't just talk, it acts.

**Categories:** Best Unity Track Submission · Best Use of Agentic Workflow · Best Use of Frontier Models

**Built with:** Unity 6.3 LTS (6000.3.31f1), C#, PICO Spatial (SpatialAdapter 6.3), PICO OS 6, PICO Emulator 6.3.1, pico-cli, Claude Messages API (Claude Opus 5.5), Claude Code

---

## Inspiration
Productivity apps in XR usually copy a flat desktop into a headset: one big window and a lot of
reaching. We wanted the opposite: a few small, glanceable panels that *orbit* you, and an assistant
that can change your workspace directly instead of only giving advice you then act on yourself.

## What it does
OrbitalDeskXR puts three panels on a curved ring in front of you:

* **AI Assistant:** a prompt box plus one-tap quick actions: **Summarize Tasks**, **Plan Focus**
  and **Draft Reply**. The assistant reads your live workspace (tasks, notes, timer) and replies
  with prose **and structured actions** (`ADD_TASK`, `COMPLETE_TASK`, `START_FOCUS`,
  `APPEND_NOTE`) that the app executes immediately and reports back
  (`Agent: + task ... | note saved | timer 25 min started`).
* **Task Orbit:** add, complete and remove tasks, page through them, clear completed ones.
  Everything is saved on the device.
* **Focus + Notes:** a focus timer with presets and pause/resume, and an auto-saving scratchpad.
  Draft Reply answers whatever message you paste there.

A dock lets you rotate the orbit, hide or show panels, open a spatial keyboard and reset the view.
**No API key is needed to judge it:** a built-in mock assistant speaks the same action protocol, so
the full agent loop works offline on the PICO Emulator. Add a key and the same panel runs on
**Claude Opus 5.5**.

## How we built it
* **Unity + PICO Spatial.** The app runs in PICO Spatial mode as a bounded volume in the shared
  space. All UI is world-space uGUI with colliders on every button, routed through
  `EnhancedTouch` + `SpatialInputSupport.GetInputState`, so the same code handles emulator
  pointer taps and on-device gaze-and-pinch.
* **Generated scene.** A single editor builder (`OrbitalDeskBuilder`) creates the whole scene,
  settings, sprites and volume config from code. The build is reproducible from a clean checkout
  with one command, with no hand-edited scene diffs.
* **Frontier model.** `LlmService` calls the Claude Messages API directly with `UnityWebRequest`
  (IL2CPP-safe, no extra SDK), using Claude Opus 5.5 at low effort for fast spatial
  responses, server-side refusal fallback, and clear handling of 401/429/529/network errors. Any
  failure falls back to the mock, so the UI never gets stuck.
* **Agentic workflow, both in the app and in how we built it.** Inside the app, the model drives a
  small, whitelisted action API: at most four actions per reply and nothing outside the four
  verbs. Outside the app, the whole project was built with **Claude Code** as an agent operating
  the real toolchain: writing the C#, running Unity batch builds through the Unity CLI,
  installing and launching on the PICO Emulator with `pico-cli`, reading `logcat` and crash
  buffers, injecting emulator taps and inspecting screenshots to verify each milestone.
* **Secrets stay out of the repo.** The key loads from an `orbitaldesk.env` file pushed to the
  app's data folder, or from an environment variable. Only `.env.example` is committed.

## Challenges we ran into
* **Exporter limits in PICO Spatial.** Dynamic fonts are rejected by the Spatial exporter, so we
  ship a static ASCII font atlas and normalise all model output to ASCII (smart quotes, dashes,
  bullets).
* **Garbled runtime text.** Text fields that started empty rendered as scattered glyph fragments
  once the AI filled them. Inspecting the exported glTF showed that the exporter emits no text
  mesh for an empty `Text`. Every runtime text now ships with initial content.
* **Blocked native builds.** IL2CPP compiles failed with "Access is denied" because the endpoint
  security software blocked the build backend from launching the compiler. Diagnosing it from the
  build logs, then adding targeted exclusions, made builds reliable.
* **Emulator-friendly interaction.** No hover transitions, no masks and no runtime prefab
  instantiation are allowed, so press feedback, pagination and the keyboard are all built from
  pre-made, synced UI elements.

## Accomplishments that we're proud of
* An assistant that **acts on** your workspace, not only chats about it, with a safe, auditable
  action protocol.
* Judges can install the APK and test the full agent loop in under a minute without a key.
* A fully code-generated, reproducible Unity scene for PICO Spatial.

## What we learned
* PICO Spatial's synced-UI model rewards building everything up front and only toggling and
  updating it at runtime.
* A tiny, strict action vocabulary makes a frontier model far more reliable as an agent than
  free-form tool sprawl.
* Agentic coding works best when the agent can see real evidence: build logs, logcat and emulator
  screenshots.

## What's next for OrbitalDeskXR
* Voice input and hand-tracked pinch-to-drag panels on PICO Space Pro.
* Calendar and email connectors, so Draft Reply can send and Plan Focus can block time.
* Multi-turn memory and streaming responses with progress shown in the panel.
* More panels in the orbit: a reading/summary panel and a meeting-notes panel.

---

**Links (fill in before submitting):**
* GitHub repo: https://github.com/Domain25/OrbitalDeskXR
* APK download (GitHub Release): https://github.com/Domain25/OrbitalDeskXR/releases/tag/v0.1.0
* Demo video (YouTube, public): https://youtu.be/P_T3beUpPGs
