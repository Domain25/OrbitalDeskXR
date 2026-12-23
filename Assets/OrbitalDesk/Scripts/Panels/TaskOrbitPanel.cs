using System;
using UnityEngine;
using UnityEngine.UI;

namespace OrbitalDesk
{
    [Serializable]
    public class TaskRowView
    {
        public GameObject root;
        public OrbitalButton check;
        public Text text;
        public OrbitalButton remove;
        [NonSerialized] public string taskId;
    }

    /// <summary>Task Orbit panel: add, complete and remove tasks with JSON persistence.</summary>
    public class TaskOrbitPanel : MonoBehaviour
    {
        public OrbitalTextField newTaskField;
        public OrbitalButton addButton;
        public TaskRowView[] rows;
        public OrbitalButton prevPage;
        public OrbitalButton nextPage;
        public OrbitalButton clearDone;
        public Text counter;
        public Text pageLabel;
        public Text emptyLabel;

        DeskState _state;
        OrbitalDeskApp _app;
        int _page;
        bool _initialised;

        public void Init(DeskState state, OrbitalDeskApp app)
        {
            _state = state;
            _app = app;
            if (!_initialised)
            {
                _initialised = true;
                addButton.Clicked += AddFromField;
                newTaskField.Submitted += _ => AddFromField();
                prevPage.Clicked += () => { _page--; Refresh(); };
                nextPage.Clicked += () => { _page++; Refresh(); };
                clearDone.Clicked += () =>
                {
                    int n = _state.ClearDone();
                    _app.Toast(n > 0 ? $"Cleared {n} completed task{(n == 1 ? "" : "s")}" : "No completed tasks to clear");
                };
                foreach (var row in rows)
                {
                    var r = row;
                    r.check.Clicked += () =>
                    {
                        if (r.taskId == null) return;
                        _state.ToggleTask(r.taskId);
                    };
                    r.remove.Clicked += () =>
                    {
                        if (r.taskId == null) return;
                        _state.RemoveTask(r.taskId);
                        _app.Toast("Task removed");
                    };
                }
                _state.Changed += Refresh;
            }
            Refresh();
        }

        void AddFromField()
        {
            var item = _state.AddTask(newTaskField.Value);
            if (item == null)
            {
                _app.Toast("Type a task first (tap the box, then use the keyboard)");
                return;
            }
            newTaskField.SetValue("");
            _page = 0;
            Refresh();
            _app.Toast("Task added: " + item.text);
        }

        public void Refresh()
        {
            if (_state == null) return;
            var list = _state.SortedTasks();
            int open = 0;
            foreach (var t in list) if (!t.done) open++;
            int done = list.Count - open;

            int perPage = rows.Length;
            int pages = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)perPage));
            _page = Mathf.Clamp(_page, 0, pages - 1);

            for (int i = 0; i < rows.Length; i++)
            {
                int index = _page * perPage + i;
                var row = rows[i];
                if (index < list.Count)
                {
                    var t = list[index];
                    row.taskId = t.id;
                    if (!row.root.activeSelf) row.root.SetActive(true);
                    if (row.text.text != t.text) row.text.text = t.text;
                    var c = t.done ? OrbitalTheme.TextSecondary : OrbitalTheme.TextPrimary;
                    if (row.text.color != c) row.text.color = c;
                    row.check.SetToggled(t.done);
                    row.check.SetLabel(t.done ? "OK" : "");
                }
                else
                {
                    row.taskId = null;
                    if (row.root.activeSelf) row.root.SetActive(false);
                }
            }

            SetText(counter, $"{open} open  |  {done} done");
            SetText(pageLabel, $"{_page + 1} / {pages}");
            bool empty = list.Count == 0;
            if (emptyLabel != null && emptyLabel.gameObject.activeSelf != empty) emptyLabel.gameObject.SetActive(empty);
        }

        static void SetText(Text t, string s)
        {
            if (t != null && t.text != s) t.text = s;
        }
    }
}
