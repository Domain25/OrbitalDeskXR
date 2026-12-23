using System.Collections;
using System.Collections.Generic;
using System.Text;
using OrbitalDesk.AI;
using UnityEngine;
using UnityEngine.UI;

namespace OrbitalDesk
{
    /// <summary>
    /// AI Assistant panel: prompt box, quick actions, paged response, agent action report.
    /// Live mode calls Claude; Mock mode (default without a key) answers locally. Network
    /// or API failures fall back to the mock so the demo never dead-ends.
    /// </summary>
    public class AIAssistantPanel : MonoBehaviour
    {
        public OrbitalTextField promptField;
        public OrbitalButton sendButton;
        public OrbitalButton clearButton;
        public OrbitalButton summarizeButton;
        public OrbitalButton planButton;
        public OrbitalButton draftButton;
        public OrbitalButton modeButton;
        public OrbitalButton prevPage;
        public OrbitalButton nextPage;
        public Text responseText;
        public Text statusText;
        public Text actionsText;
        public Text pageLabel;

        const int LinesPerPage = 12;
        const int CharsPerLine = 50;

        DeskState _state;
        OrbitalDeskApp _app;
        LlmService _llm;
        FocusPanel _focus;
        AssistantMode _mode = AssistantMode.Mock;
        bool _busy;
        bool _initialised;
        readonly List<string> _pages = new List<string>();
        int _page;
        Coroutine _dots;

        public void Init(DeskState state, OrbitalDeskApp app, LlmService llm, FocusPanel focus)
        {
            _state = state;
            _app = app;
            _llm = llm;
            _focus = focus;
            if (!_initialised)
            {
                _initialised = true;
                sendButton.Clicked += () => Run(AssistantIntent.Freeform);
                promptField.Submitted += _ => Run(AssistantIntent.Freeform);
                clearButton.Clicked += () => { promptField.SetValue(""); ShowResponse(Welcome()); SetActions(""); };
                summarizeButton.Clicked += () => Run(AssistantIntent.SummarizeTasks);
                planButton.Clicked += () => Run(AssistantIntent.PlanFocus);
                draftButton.Clicked += () => Run(AssistantIntent.DraftReply);
                modeButton.Clicked += ToggleMode;
                prevPage.Clicked += () => ShowPage(_page - 1);
                nextPage.Clicked += () => ShowPage(_page + 1);
            }

            var cfg = _llm.Config;
            _mode = cfg.HasKey && !cfg.ForceMock ? AssistantMode.Live : AssistantMode.Mock;
            RefreshMode();
            SetStatus(ReadyStatus());
            ShowResponse(Welcome());
            SetActions("");
        }

        void ToggleMode()
        {
            if (_busy) return;
            if (_mode == AssistantMode.Mock)
            {
                _llm.ReloadConfig();
                if (!_llm.Config.HasKey)
                {
                    SetStatus("No API key found - see README (orbitaldesk.env). Staying in mock mode.");
                    _app.Toast("Live mode needs ANTHROPIC_API_KEY in orbitaldesk.env");
                    return;
                }
                _mode = AssistantMode.Live;
            }
            else
            {
                _mode = AssistantMode.Mock;
            }
            RefreshMode();
            SetStatus(ReadyStatus());
            _app.Toast(_mode == AssistantMode.Live ? "Assistant: live (" + _llm.Config.ModelDisplayName + ")" : "Assistant: mock mode (offline)");
        }

        void RefreshMode()
        {
            modeButton.SetLabel(_mode == AssistantMode.Live ? "LIVE: CLAUDE" : "MODE: MOCK");
            modeButton.SetToggled(_mode == AssistantMode.Live);
        }

        string ReadyStatus()
        {
            return _mode == AssistantMode.Live
                ? "Ready - " + _llm.Config.ModelDisplayName + " (effort " + _llm.Config.Effort + ")"
                : "Ready - offline mock assistant, no API key needed";
        }

        static string Welcome()
        {
            return "Hi! I'm your orbital copilot.\n\n" +
                   "- Summarize Tasks: a quick status of your orbit\n" +
                   "- Plan Focus: I pick a task, add steps and start the timer\n" +
                   "- Draft Reply: I answer the message in your notes\n\n" +
                   "Or tap the prompt box above and type with the keyboard.";
        }

        public void Run(AssistantIntent intent)
        {
            if (_busy)
            {
                _app.Toast("Still thinking...");
                return;
            }
            string free = promptField.Value.Trim();
            if (intent == AssistantIntent.Freeform && free.Length == 0)
            {
                _app.Toast("Type a prompt first, or use a quick action");
                return;
            }
            StartCoroutine(RunRoutine(intent, free));
        }

        IEnumerator RunRoutine(AssistantIntent intent, string free)
        {
            _busy = true;
            SetActions("");
            string request = AssistantAgent.IntentPrompt(intent, free);
            var snapshot = new FocusSnapshot { Minutes = _focus.Minutes, Running = _focus.Running, RemainingSeconds = _focus.RemainingSeconds };

            string reply = null;
            string servedBy;
            string note = null;

            if (_mode == AssistantMode.Live)
            {
                _dots = StartCoroutine(Dots("Asking " + _llm.Config.ModelDisplayName));
                LlmResult result = null;
                string user = AssistantAgent.BuildUserMessage(request, _state.Data, snapshot);
                yield return _llm.Ask(AssistantAgent.SystemPrompt, user, r => result = r);
                StopDots();
                if (result != null && result.Ok)
                {
                    reply = result.Text;
                    servedBy = DisplayModel(result.ServedBy);
                }
                else
                {
                    note = (result?.Error ?? "Unknown error") + " - answered offline instead.";
                    reply = MockAssistant.Respond(intent, free, _state.Data, snapshot);
                    servedBy = "mock fallback";
                }
            }
            else
            {
                _dots = StartCoroutine(Dots("Thinking"));
                yield return new WaitForSecondsRealtime(0.6f);
                StopDots();
                reply = MockAssistant.Respond(intent, free, _state.Data, snapshot);
                servedBy = "mock";
            }

            var agent = AssistantAgent.ParseAndExecute(reply, _app);
            ShowResponse(string.IsNullOrWhiteSpace(agent.Prose) ? "(done)" : agent.Prose);
            if (agent.ActionSummaries.Count > 0)
            {
                SetActions("Agent: " + string.Join("  |  ", agent.ActionSummaries));
                _app.Toast("Agent updated your workspace: " + agent.ActionSummaries.Count + " action" + (agent.ActionSummaries.Count == 1 ? "" : "s"));
            }
            else
            {
                SetActions("");
            }

            if (intent == AssistantIntent.Freeform) promptField.SetValue("");
            SetStatus(note ?? ("Answered by " + servedBy));
            _busy = false;
        }

        string DisplayModel(string model)
        {
            if (string.IsNullOrEmpty(model)) return _llm.Config.ModelDisplayName;
            return model == "claude-opus-5-5" ? "Claude Opus 5.5" : model;
        }

        IEnumerator Dots(string label)
        {
            int n = 0;
            while (true)
            {
                SetStatus(label + new string('.', n % 4));
                n++;
                yield return new WaitForSecondsRealtime(0.4f);
            }
        }

        void StopDots()
        {
            if (_dots != null) StopCoroutine(_dots);
            _dots = null;
        }

        void ShowResponse(string text)
        {
            _pages.Clear();
            _pages.AddRange(Paginate(text));
            ShowPage(0);
        }

        void ShowPage(int page)
        {
            if (_pages.Count == 0) _pages.Add("");
            _page = Mathf.Clamp(page, 0, _pages.Count - 1);
            if (responseText.text != _pages[_page]) responseText.text = _pages[_page];
            string label = $"{_page + 1} / {_pages.Count}";
            if (pageLabel.text != label) pageLabel.text = label;
        }

        void SetStatus(string s)
        {
            if (statusText != null && statusText.text != s) statusText.text = s;
        }

        /// <summary>Shown when the agent has taken no actions. Never leave a synced Text empty:
        /// the PICO Spatial exporter emits no text mesh for empty Text, and later runtime text renders garbled.</summary>
        public const string ActionsHint = "Agent actions appear here";

        void SetActions(string s)
        {
            if (string.IsNullOrEmpty(s)) s = ActionsHint;
            if (actionsText != null && actionsText.text != s) actionsText.text = s;
        }

        /// <summary>Splits text into pages that fit the response box (word-wrapped estimate).</summary>
        static List<string> Paginate(string text)
        {
            var pages = new List<string>();
            var current = new StringBuilder();
            int lines = 0;
            foreach (var paragraph in (text ?? "").Replace("\r", "").Split('\n'))
            {
                var words = paragraph.Split(' ');
                var line = new StringBuilder();
                var wrapped = new List<string>();
                foreach (var w in words)
                {
                    string word = w;
                    while (word.Length > CharsPerLine)
                    {
                        if (line.Length > 0) { wrapped.Add(line.ToString()); line.Clear(); }
                        wrapped.Add(word.Substring(0, CharsPerLine));
                        word = word.Substring(CharsPerLine);
                    }
                    if (line.Length + word.Length + (line.Length > 0 ? 1 : 0) > CharsPerLine)
                    {
                        wrapped.Add(line.ToString());
                        line.Clear();
                    }
                    if (line.Length > 0) line.Append(' ');
                    line.Append(word);
                }
                wrapped.Add(line.ToString());

                foreach (var l in wrapped)
                {
                    if (lines >= LinesPerPage)
                    {
                        pages.Add(current.ToString().TrimEnd());
                        current.Clear();
                        lines = 0;
                        if (l.Length == 0) continue;
                    }
                    current.Append(l).Append('\n');
                    lines++;
                }
            }
            if (current.Length > 0 || pages.Count == 0) pages.Add(current.ToString().TrimEnd());
            return pages;
        }
    }
}
