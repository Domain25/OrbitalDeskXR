using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OrbitalDesk
{
    [Serializable]
    public class TaskItem
    {
        public string id;
        public string text;
        public bool done;
        public long created;
    }

    [Serializable]
    public class DeskData
    {
        public List<TaskItem> tasks = new List<TaskItem>();
        public string notes = "";
        public int focusMinutes = 25;
        public int sessionsCompleted;
    }

    /// <summary>
    /// Workspace state persisted as JSON in Application.persistentDataPath
    /// (on device: /sdcard/Android/data/&lt;package&gt;/files/orbitaldesk_state.json).
    /// </summary>
    public class DeskState
    {
        public const int MaxTaskChars = 60;
        public const int MaxNoteChars = 1200;

        public DeskData Data { get; private set; } = new DeskData();
        public event Action Changed;

        readonly string _path;
        float _saveAt = -1f;

        public DeskState()
        {
            _path = Path.Combine(Application.persistentDataPath, "orbitaldesk_state.json");
        }

        public void Load()
        {
            try
            {
                if (File.Exists(_path))
                {
                    var loaded = JsonUtility.FromJson<DeskData>(File.ReadAllText(_path));
                    if (loaded != null)
                    {
                        loaded.tasks ??= new List<TaskItem>();
                        loaded.notes ??= "";
                        if (loaded.focusMinutes <= 0) loaded.focusMinutes = 25;
                        Data = loaded;
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[OrbitalDesk] Could not read saved state, starting fresh: " + e.Message);
            }

            Data = new DeskData();
            AddTaskInternal("Tap the box on the left to complete a task");
            AddTaskInternal("Ask the AI to plan a focus session");
            AddTaskInternal("Try Orbit > in the dock below");
            SaveNow();
        }

        public void SaveNow()
        {
            try
            {
                File.WriteAllText(_path, JsonUtility.ToJson(Data, true));
                _saveAt = -1f;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[OrbitalDesk] Could not save state: " + e.Message);
            }
        }

        /// <summary>Call from Update: writes debounced saves (e.g. while typing notes).</summary>
        public void Tick()
        {
            if (_saveAt > 0f && Time.unscaledTime >= _saveAt) SaveNow();
        }

        void Touch(bool immediate)
        {
            if (immediate) SaveNow();
            else _saveAt = Time.unscaledTime + 1.0f;
            Changed?.Invoke();
        }

        TaskItem AddTaskInternal(string text)
        {
            var item = new TaskItem
            {
                id = Guid.NewGuid().ToString("N"),
                text = text,
                done = false,
                created = DateTime.UtcNow.Ticks
            };
            Data.tasks.Add(item);
            return item;
        }

        public static string CleanTaskText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = TextSanitizer.ToAscii(text).Replace("\n", " ").Replace("\r", " ").Trim();
            while (text.Contains("  ")) text = text.Replace("  ", " ");
            if (text.Length > MaxTaskChars) text = text.Substring(0, MaxTaskChars - 3).TrimEnd() + "...";
            return text.Length == 0 ? null : text;
        }

        public TaskItem AddTask(string text)
        {
            text = CleanTaskText(text);
            if (text == null) return null;
            var item = AddTaskInternal(text);
            Touch(true);
            return item;
        }

        public void ToggleTask(string id)
        {
            var t = Data.tasks.Find(x => x.id == id);
            if (t == null) return;
            t.done = !t.done;
            Touch(true);
        }

        public void RemoveTask(string id)
        {
            if (Data.tasks.RemoveAll(x => x.id == id) > 0) Touch(true);
        }

        public int ClearDone()
        {
            int n = Data.tasks.RemoveAll(x => x.done);
            if (n > 0) Touch(true);
            return n;
        }

        /// <summary>Completes the first open task whose text contains the query (case-insensitive).</summary>
        public TaskItem CompleteMatching(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;
            string q = query.Trim().Trim('"').ToLowerInvariant();
            var t = Data.tasks.Find(x => !x.done && x.text.ToLowerInvariant() == q)
                    ?? Data.tasks.Find(x => !x.done && (x.text.ToLowerInvariant().Contains(q) || q.Contains(x.text.ToLowerInvariant())));
            if (t == null) return null;
            t.done = true;
            Touch(true);
            return t;
        }

        public void SetNotes(string notes, bool immediate = false)
        {
            notes = TextSanitizer.ToAscii(notes ?? "");
            if (notes.Length > MaxNoteChars) notes = notes.Substring(notes.Length - MaxNoteChars);
            if (Data.notes == notes) return;
            Data.notes = notes;
            Touch(immediate);
        }

        public void AppendNote(string note)
        {
            if (string.IsNullOrWhiteSpace(note)) return;
            string current = Data.notes ?? "";
            string joined = current.Length == 0 ? note.Trim() : current.TrimEnd() + "\n" + note.Trim();
            SetNotes(joined, true);
        }

        public void SetFocusMinutes(int minutes)
        {
            Data.focusMinutes = Mathf.Clamp(minutes, 1, 180);
            Touch(true);
        }

        public void CompleteSession()
        {
            Data.sessionsCompleted++;
            Touch(true);
        }

        public List<TaskItem> SortedTasks()
        {
            var list = new List<TaskItem>(Data.tasks);
            list.Sort((a, b) =>
            {
                if (a.done != b.done) return a.done ? 1 : -1;
                return a.created.CompareTo(b.created);
            });
            return list;
        }
    }
}
