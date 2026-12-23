using OrbitalDesk.AI;
using UnityEngine;
using UnityEngine.UI;

namespace OrbitalDesk
{
    /// <summary>
    /// Composition root: owns the workspace state, wires panels, dock and keyboard, and
    /// exposes the workspace operations the AI agent is allowed to perform.
    /// All UI exists in the scene up front (PICO Spatial requires registered objects), so
    /// runtime changes are limited to text, colour, transform and active state.
    /// </summary>
    public class OrbitalDeskApp : MonoBehaviour, IDeskActions
    {
        public const int PanelAI = 0;
        public const int PanelTasks = 1;
        public const int PanelFocus = 2;

        [Header("Panels")]
        public OrbitalLayout layout;
        public AIAssistantPanel ai;
        public TaskOrbitPanel tasks;
        public FocusPanel focus;
        public OrbitalKeyboard keyboard;
        public LlmService llm;

        [Header("Dock")]
        public OrbitalButton orbitLeft;
        public OrbitalButton orbitRight;
        public OrbitalButton toggleAI;
        public OrbitalButton toggleTasks;
        public OrbitalButton toggleFocus;
        public OrbitalButton toggleKeyboard;
        public OrbitalButton resetView;
        public Text dockStatus;

        const string DefaultHint = "Tap a button to interact  |  Orbit rotates the panels  |  Reset View restores the layout";

        DeskState _state;
        OrbitalTextField _focusedField;
        float _statusClearAt;

        public DeskState State => _state;

        void Start()
        {
            _state = new DeskState();
            _state.Load();

            layout.ApplyImmediate();
            tasks.Init(_state, this);
            focus.Init(_state, this);
            ai.Init(_state, this, llm, focus);
            keyboard.Init(this);

            RegisterField(ai.promptField);
            RegisterField(tasks.newTaskField);
            RegisterField(focus.notesField);

            orbitLeft.Clicked += () => { layout.Orbit(-1); Toast("Orbiting left"); };
            orbitRight.Clicked += () => { layout.Orbit(1); Toast("Orbiting right"); };
            toggleAI.Clicked += () => TogglePanel(PanelAI, "AI Assistant");
            toggleTasks.Clicked += () => TogglePanel(PanelTasks, "Task Orbit");
            toggleFocus.Clicked += () => TogglePanel(PanelFocus, "Focus + Notes");
            toggleKeyboard.Clicked += () => SetKeyboardVisible(!keyboard.gameObject.activeSelf);
            resetView.Clicked += ResetView;

            SetKeyboardVisible(false);
            RefreshDock();
            Toast("Welcome to OrbitalDeskXR - try a quick action on the AI panel", 6f);
            Debug.Log("[OrbitalDesk] Workspace ready. State file: " + Application.persistentDataPath);
        }

        void Update()
        {
            _state?.Tick();
            if (_statusClearAt > 0f && Time.unscaledTime > _statusClearAt)
            {
                _statusClearAt = 0f;
                SetDockStatus(DefaultHint);
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) _state?.SaveNow();
        }

        void OnApplicationQuit()
        {
            _state?.SaveNow();
        }

        void RegisterField(OrbitalTextField field)
        {
            if (field == null) return;
            field.Wire();
            field.FocusRequested += OnFieldFocusRequested;
        }

        void OnFieldFocusRequested(OrbitalTextField field)
        {
            if (_focusedField != null && _focusedField != field) _focusedField.SetFocused(false);
            _focusedField = field;
            field.SetFocused(true);
            keyboard.SetTarget(field);
            if (!keyboard.gameObject.activeSelf) keyboard.gameObject.SetActive(true);
            RefreshDock();
        }

        public void SetKeyboardVisible(bool visible)
        {
            if (keyboard.gameObject.activeSelf != visible) keyboard.gameObject.SetActive(visible);
            if (!visible && _focusedField != null)
            {
                _focusedField.SetFocused(false);
                _focusedField = null;
                keyboard.SetTarget(null);
            }
            RefreshDock();
        }

        void TogglePanel(int index, string name)
        {
            bool visible = !layout.IsPanelVisible(index);
            layout.SetPanelVisible(index, visible);
            if (!visible && _focusedField != null && _focusedField.transform.IsChildOf(layout.panels[index]))
            {
                SetKeyboardVisible(false);
            }
            RefreshDock();
            Toast(name + (visible ? " shown" : " hidden"));
        }

        void ResetView()
        {
            layout.ResetView();
            SetKeyboardVisible(false);
            RefreshDock();
            Toast("View reset");
        }

        void RefreshDock()
        {
            toggleAI.SetToggled(layout.IsPanelVisible(PanelAI));
            toggleTasks.SetToggled(layout.IsPanelVisible(PanelTasks));
            toggleFocus.SetToggled(layout.IsPanelVisible(PanelFocus));
            toggleKeyboard.SetToggled(keyboard.gameObject.activeSelf);
        }

        public void Toast(string message, float seconds = 4f)
        {
            SetDockStatus(message);
            _statusClearAt = Time.unscaledTime + seconds;
        }

        void SetDockStatus(string s)
        {
            if (dockStatus != null && dockStatus.text != s) dockStatus.text = s;
        }

        // ---- IDeskActions: what the agent may do -------------------------------------

        public string AddTask(string text)
        {
            var item = _state.AddTask(text);
            if (item == null) return null;
            layout.SetPanelVisible(PanelTasks, true);
            RefreshDock();
            return "+ task \"" + Short(item.text, 28) + "\"";
        }

        public string CompleteTask(string query)
        {
            var item = _state.CompleteMatching(query);
            return item == null ? null : "done \"" + Short(item.text, 28) + "\"";
        }

        public string StartFocus(int minutes)
        {
            layout.SetPanelVisible(PanelFocus, true);
            RefreshDock();
            focus.SetMinutes(minutes, true);
            return "timer " + minutes + " min started";
        }

        public string AppendNote(string note)
        {
            _state.AppendNote(note);
            focus.SyncNotesFromState();
            return "note saved";
        }

        static string Short(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 3) + "...";
    }
}
