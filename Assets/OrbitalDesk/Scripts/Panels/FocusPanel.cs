using UnityEngine;
using UnityEngine.UI;

namespace OrbitalDesk
{
    /// <summary>Focus / Notes panel: start-pause-reset focus timer plus a scratchpad.</summary>
    public class FocusPanel : MonoBehaviour
    {
        public Text timerText;
        public Text statusText;
        public Text sessionsText;
        public Transform progressFill;
        public OrbitalButton startPause;
        public OrbitalButton reset;
        public OrbitalButton preset15;
        public OrbitalButton preset25;
        public OrbitalButton preset50;
        public OrbitalTextField notesField;
        public OrbitalButton clearNotes;

        DeskState _state;
        OrbitalDeskApp _app;
        bool _initialised;

        float _remaining;
        bool _running;
        int _shownSecond = -1;
        float _shownProgress = -1f;

        public bool Running => _running;
        public int Minutes => _state != null ? _state.Data.focusMinutes : 25;
        public int RemainingSeconds => Mathf.CeilToInt(_remaining);

        public void Init(DeskState state, OrbitalDeskApp app)
        {
            _state = state;
            _app = app;
            if (!_initialised)
            {
                _initialised = true;
                startPause.Clicked += () => { if (_running) Pause(); else StartTimer(); };
                reset.Clicked += ResetTimer;
                preset15.Clicked += () => SetMinutes(15, false);
                preset25.Clicked += () => SetMinutes(25, false);
                preset50.Clicked += () => SetMinutes(50, false);
                clearNotes.Clicked += () =>
                {
                    notesField.SetValue("");
                    _state.SetNotes("", true);
                    _app.Toast("Notes cleared");
                };
                notesField.Changed += v => _state.SetNotes(v);
            }
            notesField.SetValue(_state.Data.notes);
            _remaining = Minutes * 60f;
            _running = false;
            RefreshAll("Ready");
        }

        public void SetMinutes(int minutes, bool autoStart)
        {
            _state.SetFocusMinutes(minutes);
            _remaining = Minutes * 60f;
            _running = false;
            RefreshAll($"{Minutes} min session ready");
            if (autoStart) StartTimer();
        }

        public void StartTimer()
        {
            if (_remaining <= 0.5f) _remaining = Minutes * 60f;
            _running = true;
            RefreshAll("Focusing - stay with one task");
        }

        public void Pause()
        {
            _running = false;
            RefreshAll("Paused");
        }

        public void ResetTimer()
        {
            _running = false;
            _remaining = Minutes * 60f;
            RefreshAll("Ready");
        }

        /// <summary>Called when the agent appends to notes so the field stays in sync.</summary>
        public void SyncNotesFromState()
        {
            notesField.SetValue(_state.Data.notes);
        }

        void Update()
        {
            if (!_running) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                _running = false;
                _state.CompleteSession();
                RefreshAll("Session complete - take a 5 min break");
                _app?.Toast("Focus session complete!");
                return;
            }
            RefreshTime();
        }

        void RefreshAll(string status)
        {
            if (statusText != null && statusText.text != status) statusText.text = status;
            startPause.SetLabel(_running ? "Pause" : (_remaining < Minutes * 60f - 0.5f && _remaining > 0.5f ? "Resume" : "Start"));
            startPause.SetToggled(_running);
            preset15.SetToggled(Minutes == 15);
            preset25.SetToggled(Minutes == 25);
            preset50.SetToggled(Minutes == 50);
            if (sessionsText != null)
            {
                int n = _state.Data.sessionsCompleted;
                string s = n == 1 ? "1 session done" : $"{n} sessions done";
                if (sessionsText.text != s) sessionsText.text = s;
            }
            _shownSecond = -1;
            _shownProgress = -1f;
            RefreshTime();
        }

        void RefreshTime()
        {
            int secs = Mathf.CeilToInt(_remaining);
            if (secs != _shownSecond)
            {
                _shownSecond = secs;
                timerText.text = $"{secs / 60:00}:{secs % 60:00}";
            }
            float total = Mathf.Max(1f, Minutes * 60f);
            float progress = Mathf.Clamp01(1f - _remaining / total);
            // Quantise so the transform only syncs a few hundred times per session.
            progress = Mathf.Round(progress * 200f) / 200f;
            if (!Mathf.Approximately(progress, _shownProgress) && progressFill != null)
            {
                _shownProgress = progress;
                progressFill.localScale = new Vector3(Mathf.Max(0.0001f, progress), 1f, 1f);
            }
        }
    }
}
