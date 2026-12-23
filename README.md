# OrbitalDeskXR

[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
![Unity 6.3 LTS](https://img.shields.io/badge/Unity-6000.3.31f1-black)
![PICO OS 6](https://img.shields.io/badge/PICO-OS%206%20Spatial-1f6feb)

**[Download the APK (v0.1.0)](https://github.com/Domain25/OrbitalDeskXR/releases/download/v0.1.0/OrbitalDeskXR.apk)** · [Release notes](https://github.com/Domain25/OrbitalDeskXR/releases/tag/v0.1.0) · **[Demo video (YouTube)](https://youtu.be/P_T3beUpPGs)**

**An AI-powered spatial workspace for PICO OS 6.** Three floating panels orbit your desk:
an AI assistant that can *act* on your workspace, a persistent task orbit, and a focus timer with
a scratchpad. Built with Unity 6.3 LTS in **PICO Spatial** mode for **PICO Space Pro**, and fully
testable on the **PICO Emulator**, with no API key needed.

> Tracks: Best Unity Track Submission · Best Use of Agentic Workflow · Best Use of Frontier Models

---

## What it does

| Panel | Features |
|---|---|
| **AI Assistant** | Prompt box, paged response view, quick actions **Summarize Tasks**, **Plan Focus**, **Draft Reply**. Live mode uses **Claude Opus 5.5** (`claude-opus-5-5`); offline **Mock mode** works out of the box. |
| **Task Orbit** | Add, complete and remove tasks, page through them, clear completed. Saved as JSON on the device. |
| **Focus + Notes** | Focus timer with Start/Pause/Resume, Reset and 15/25/50-minute presets, plus a progress bar. Auto-saving notes scratchpad. |
| **Dock** | `< Orbit` / `Orbit >` rotate the panels around you, **AI / Tasks / Focus** show or hide panels, **Keyboard** toggles the spatial keyboard, **Reset View** restores the layout. |

### Agentic workflow
The assistant is more than a chat box. It reads the live workspace state (tasks, notes, timer) and
returns structured **actions** that the app runs right away:

```
ACTION: ADD_TASK | Draft the demo storyboard
ACTION: COMPLETE_TASK | Email the team
ACTION: START_FOCUS | 25
ACTION: APPEND_NOTE | Reply draft: Hi! Tomorrow at 10:00 works...
```

*Plan Focus*, for example, picks your top task, adds follow-up steps as tasks, writes the plan to
your notes and starts the timer. The panel lists what the agent changed (for example
`Agent: + task "Review progress..." | note saved | timer 25 min started`). The parser accepts only
these four verbs and at most four actions per reply, so a reply can never do anything else.
**Mock mode emits the same action lines**, so judges see the full agent loop working offline.

### Frontier model integration
`Assets/OrbitalDesk/Scripts/AI/LlmService.cs` calls the Claude Messages API directly
(`POST https://api.anthropic.com/v1/messages`, `anthropic-version: 2026-10-21`) with
`UnityWebRequest`, which works under IL2CPP on Android:

* model `claude-opus-5-5`, `output_config.effort` = `low` by default, chosen for snappy replies on a
  floating panel (configurable)
* server-side refusal fallback on (`fallbacks: "default"`, beta `server-side-fallback-2026-07-01`)
* handles `refusal` and `max_tokens` stop reasons, 401/429/529 and network errors, and **falls back
  to the mock assistant** so the demo never dead-ends

---

## Requirements

* Windows 10/11 with hardware virtualisation (Hyper-V / WHPX) for the PICO Emulator
* **Unity 6000.3.31f1** (Unity 6.3 LTS) with **Android Build Support** (OpenJDK, SDK & NDK Tools).
  PICO SDK 6.3.x does not compile on Unity 6.5+.
* **PICO Emulator 6.3.1**, plus `pico-cli` (optional but recommended)
* Packages, already pinned in `Packages/manifest.json`:
  * `com.bytedance.pico.xr` 6.3.2 and `com.bytedance.pico.spatialadapter` 6.3.0
    (PICO-Unity-SDK commit `a4010e79840d27b66e1dc564784217f7a1ea6654`)
  * `com.bytedance.pico.mcp-extensions` (commit `7c473b1f66052d17d3c0aaf11553de6189e953dd`)
* Git on PATH (Unity fetches the PICO packages from GitHub)

---

## Judge quick start: run the prebuilt APK on the PICO Emulator

1. **Start the emulator** (PICO Emulator 6.3.1):
   ```powershell
   pico-cli emulator start --avd Pico_Emulator_6_3 --watch
   pico-cli emulator status          # wait for "ADB online: yes"
   ```
   *Or* launch it from the PICO Emulator app.
2. **Download and install the APK** from the
   [v0.1.0 release](https://github.com/Domain25/OrbitalDeskXR/releases/tag/v0.1.0)
   (or use `builds/OrbitalDeskXR/OrbitalDeskXR.apk` after building it yourself):
   ```powershell
   Invoke-WebRequest https://github.com/Domain25/OrbitalDeskXR/releases/download/v0.1.0/OrbitalDeskXR.apk -OutFile OrbitalDeskXR.apk
   Get-FileHash OrbitalDeskXR.apk    # SHA-256 3938BDEEDB033238C74526FD6D82976C53877DC29BC7C0519A60CFDDEF9CABCE
   pico-cli app install OrbitalDeskXR.apk --replace
   ```
   Alternatives: `adb install -r OrbitalDeskXR.apk`, or drag the APK onto the emulator window.
3. **Launch it**:
   ```powershell
   pico-cli app launch com.orbitaldesk.xr
   ```
   You can also open **OrbitalDeskXR** from the emulator's app library.
4. **Interact with the mouse.** In the emulator the mouse pointer acts as the gaze/pinch pointer;
   a left click is a tap.

### 60-second test script
1. On the **AI Assistant** panel, tap **Summarize Tasks**. You get a status of the 3 starter tasks.
2. Tap **Plan Focus**. The agent adds tasks, saves a plan to Notes and **starts the timer**. Watch
   the Task Orbit and Focus panels update, and read the green *Agent:* line.
3. On the **Task Orbit** panel, tap the box left of a task to complete it (it turns green, **OK**),
   tap **X** to remove one, then tap the *new task* box and type with the on-screen keyboard, then
   tap **Enter** or **Add**.
4. On the **Focus** panel, try **Pause / Resume / Reset** and the **15 / 25 / 50 min** presets.
   Tap the notes box and type a message such as `Can we ship the demo friday?`.
5. Back on **AI**, tap **Draft Reply**. A reply to your note is drafted and saved to Notes.
6. Type in the prompt box: `add buy coffee beans`, `focus 15` or `note call Sam`, then tap **Send to AI**.
7. Dock: **Orbit >**, **< Orbit**, hide/show panels, **Reset View**.
8. Close and relaunch the app. Tasks and notes persist.

### Optional: live Claude mode
The APK never contains a key. To try live mode, put your own key in a file on the emulator or
device:

```powershell
copy .env.example orbitaldesk.env        # then edit: ANTHROPIC_API_KEY=sk-ant-...
pico-cli files push orbitaldesk.env /sdcard/Android/data/com.orbitaldesk.xr/files/orbitaldesk.env
pico-cli app stop com.orbitaldesk.xr; pico-cli app launch com.orbitaldesk.xr
```
(The app's files folder exists after the first launch. `adb push` works the same way.)
The mode button on the AI panel shows **LIVE: CLAUDE**; tap it to switch between live and mock.
Delete the file afterwards: `pico-cli shell "rm /sdcard/Android/data/com.orbitaldesk.xr/files/orbitaldesk.env"`.

---

## Build from source

```powershell
git clone <this repo> OrbitalDeskXR
# Open once in Unity 6000.3.31f1 (Android platform) so packages import, or run in batch:
unity run OrbitalDeskXR -- -buildTarget Android -executeMethod OrbitalDesk.EditorTools.OrbitalDeskBuilder.Setup
unity run OrbitalDeskXR -- -buildTarget Android -executeMethod OrbitalDesk.EditorTools.OrbitalDeskBuilder.BuildApk -orbitalOut builds/OrbitalDeskXR.apk
```
In the Editor the same actions are under the menu **OrbitalDesk > Rebuild Scene and Settings** and
**OrbitalDesk > Build Android APK**. (`unity` is the Unity CLI; the Unity Hub's
`Unity.exe -batchmode -quit -projectPath ... -executeMethod ...` works too.)

`Setup` is reproducible. It generates `Assets/OrbitalDesk/Scenes/OrbitalDesk.unity`, the
rounded-panel sprite and the Spatial camera volume, and sets the app identity
(`com.orbitaldesk.xr`), the Internet permission and the SpatialAdapter auto UI hover effect.

For the Editor, put your key in `<project>/.env` (git-ignored) or the `ANTHROPIC_API_KEY`
environment variable.

---

## Architecture

```
Assets/OrbitalDesk/
  Scripts/
    OrbitalDeskApp.cs          composition root, dock, keyboard focus, IDeskActions for the agent
    Core/OrbitalLayout.cs      arc/orbit layout + orbit and reset animations
    Core/OrbitalButton.cs      tap/hover/press feedback, debounced (EventSystem + spatial touch)
    Core/SpatialInputRouter.cs EnhancedTouch + SpatialInputSupport.GetInputState -> buttons
    Core/OrbitalKeyboard.cs    in-app spatial keyboard   Core/OrbitalTextField.cs  text box
    Core/DeskState.cs          tasks / notes / focus state, JSON persistence
    Panels/                    AIAssistantPanel, TaskOrbitPanel, FocusPanel
    AI/LlmService.cs           Claude Messages API client     AI/LlmConfig.cs  key loading
    AI/AssistantAgent.cs       prompt building + ACTION parsing/execution
    AI/MockAssistant.cs        offline assistant (same action protocol)
  Editor/OrbitalDeskBuilder.cs scene + settings generator, APK build
```

**PICO Spatial notes.**
* The app is a *Constrained* volume (1.6 × 1.1 × 0.8 m Shared Space window), so it runs next to
  other apps in PICO OS 6.
* World-space canvases only. Every button has a BoxCollider, uGUI transitions are off, and hover
  feedback comes from SpatialAdapter's auto UI hover effect.
* UI text uses a static ASCII font (Inter, SIL OFL 1.1), because the Spatial exporter rejects
  dynamic fonts. Model output is normalised to ASCII (smart quotes, dashes and so on) before display.
* Every `Text` that changes at runtime starts with non-empty content in the scene. The exporter emits
  no text mesh for an empty `Text`, and text assigned to it later renders as scattered fragments.
* No masks, and no runtime instantiation: all UI is built ahead of time and only text, colour,
  transform and active state change at runtime, as PICO Spatial requires.

---

## Security and secrets
* No API key is stored in the repository, the scene or the APK.
* Keys are read at runtime from `orbitaldesk.env` on the device, `.env` in the Editor, or
  environment variables. `.env`, `*.env` and `orbitaldesk.env` are git-ignored; only
  `.env.example` (empty) is committed.
* The key is sent only as the `x-api-key` header to `api.anthropic.com` and is never logged.

## License
MIT. See [LICENSE](LICENSE). Third-party SDKs and packages keep their own licenses. The Inter font
is © The Inter Project Authors under the SIL Open Font License 1.1
(`Assets/OrbitalDesk/Fonts/Inter-OFL-LICENSE.txt`).
