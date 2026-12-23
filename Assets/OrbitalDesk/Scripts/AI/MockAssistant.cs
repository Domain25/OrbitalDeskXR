using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace OrbitalDesk.AI
{
    /// <summary>
    /// Offline assistant so judges can test without an API key. It answers from the live
    /// workspace state and emits the same ACTION lines as the live model, so the agentic
    /// path (parse -> execute -> report) is exercised identically.
    /// </summary>
    public static class MockAssistant
    {
        public static string Respond(AssistantIntent intent, string prompt, DeskData data, FocusSnapshot focus)
        {
            string direct = null;
            if (intent == AssistantIntent.Freeform) intent = Classify(prompt, out direct);
            if (direct != null) return direct;

            switch (intent)
            {
                case AssistantIntent.SummarizeTasks: return Summarize(data);
                case AssistantIntent.PlanFocus: return PlanFocus(data);
                case AssistantIntent.DraftReply: return DraftReply(data);
                default: return Help(prompt);
            }
        }

        static AssistantIntent Classify(string prompt, out string direct)
        {
            direct = null;
            string p = (prompt ?? "").Trim();
            string lower = p.ToLowerInvariant();

            var add = Regex.Match(p, @"^(?:please\s+)?(?:add(?:\s+a)?(?:\s+task)?|todo|remind me to)\s*[:\-]?\s*(.+)$", RegexOptions.IgnoreCase);
            if (add.Success && add.Groups[1].Value.Trim().Length > 0)
            {
                string task = add.Groups[1].Value.Trim();
                direct = $"Added \"{Short(task, 50)}\" to your task orbit.\nACTION: ADD_TASK | {task}";
                return AssistantIntent.Freeform;
            }

            var done = Regex.Match(p, @"^(?:complete|finish|done|mark done|check off)\s*[:\-]?\s*(.+)$", RegexOptions.IgnoreCase);
            if (done.Success)
            {
                string task = done.Groups[1].Value.Trim();
                direct = $"Marking \"{Short(task, 50)}\" as done. Nice work!\nACTION: COMPLETE_TASK | {task}";
                return AssistantIntent.Freeform;
            }

            var focusMatch = Regex.Match(lower, @"(focus|timer|pomodoro)\D*(\d{1,2})|(\d{1,2})\s*(?:min|minute)");
            if (focusMatch.Success)
            {
                string num = focusMatch.Groups[2].Success && focusMatch.Groups[2].Value.Length > 0 ? focusMatch.Groups[2].Value : focusMatch.Groups[3].Value;
                direct = $"Starting a {num}-minute focus block. Close distractions and pick one task.\nACTION: START_FOCUS | {num}";
                return AssistantIntent.Freeform;
            }

            var note = Regex.Match(p, @"^(?:note|remember|jot)\s*[:\-]?\s*(.+)$", RegexOptions.IgnoreCase);
            if (note.Success)
            {
                string text = note.Groups[1].Value.Trim();
                direct = $"Saved to your notes.\nACTION: APPEND_NOTE | {text}";
                return AssistantIntent.Freeform;
            }

            if (lower.Contains("summar") || lower.Contains("status") || lower.Contains("progress")) return AssistantIntent.SummarizeTasks;
            if (lower.Contains("plan") || lower.Contains("focus")) return AssistantIntent.PlanFocus;
            if (lower.Contains("reply") || lower.Contains("draft") || lower.Contains("email")) return AssistantIntent.DraftReply;
            return AssistantIntent.Freeform;
        }

        static string Summarize(DeskData data)
        {
            var open = new List<string>();
            var done = new List<string>();
            foreach (var t in data.tasks) (t.done ? done : open).Add(t.text);

            var sb = new StringBuilder();
            if (data.tasks.Count == 0)
            {
                sb.AppendLine("Your orbit is empty - a clean slate.");
                sb.AppendLine("Add a task, or tap Plan Focus and I will set one up for you.");
                return sb.ToString();
            }
            sb.AppendLine($"{open.Count} open, {done.Count} done ({Percent(done.Count, data.tasks.Count)}% complete).");
            if (open.Count > 0)
            {
                sb.AppendLine("Open:");
                for (int i = 0; i < open.Count && i < 4; i++) sb.AppendLine("- " + open[i]);
                if (open.Count > 4) sb.AppendLine($"- ...and {open.Count - 4} more");
            }
            if (done.Count > 0) sb.AppendLine($"Done: {Short(string.Join(", ", done), 90)}");
            sb.AppendLine(open.Count > 0
                ? $"Next step: start with \"{Short(open[0], 45)}\" - it is the oldest open item."
                : "Everything is done. Take a break or plan the next session.");
            return sb.ToString();
        }

        static string PlanFocus(DeskData data)
        {
            string target = null;
            foreach (var t in data.tasks)
            {
                if (!t.done) { target = t.text; break; }
            }
            var sb = new StringBuilder();
            bool created = target == null;
            if (created) target = "Deep work block";

            sb.AppendLine($"Focus plan: \"{Short(target, 50)}\"");
            sb.AppendLine("1. Define what done looks like (2 min)");
            sb.AppendLine("2. Work the core of it, no switching (20 min)");
            sb.AppendLine("3. Review and write the next step (3 min)");
            sb.AppendLine("Timer started: 25 minutes. Good luck!");
            if (created) sb.AppendLine($"ACTION: ADD_TASK | {target}");
            sb.AppendLine($"ACTION: ADD_TASK | Review progress: {Short(target, 36)}");
            sb.AppendLine($"ACTION: APPEND_NOTE | Focus plan for {Short(target, 40)}: define done, build the core, review.");
            sb.AppendLine("ACTION: START_FOCUS | 25");
            return sb.ToString();
        }

        static string DraftReply(DeskData data)
        {
            string source = LastParagraph(data.notes);
            string reply;
            if (string.IsNullOrEmpty(source))
            {
                reply = "Hi! Thanks for reaching out - tomorrow at 10:00 works for me. I'll bring the latest build and a short list of open items. See you then!";
            }
            else if (source.Contains("?"))
            {
                reply = $"Hi! Thanks for your message about \"{Short(source, 40)}\". Good question - I'm on it and will send a full answer by end of day. Happy to jump on a quick call if that's easier.";
            }
            else
            {
                reply = $"Hi! Thanks for the update on \"{Short(source, 40)}\". That sounds good to me - I'll follow up with next steps shortly.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("Draft reply:");
            sb.AppendLine();
            sb.AppendLine(reply);
            sb.AppendLine();
            sb.AppendLine("Saved to your notes so you can copy it later.");
            sb.AppendLine($"ACTION: APPEND_NOTE | Reply draft: {reply}");
            return sb.ToString();
        }

        static string Help(string prompt)
        {
            return "Mock mode (no API key needed). Try:\n" +
                   "- add buy coffee beans\n" +
                   "- focus 15\n" +
                   "- note call Sam at 3pm\n" +
                   "- done buy coffee\n" +
                   "or the quick actions below. Add an API key to chat with Claude." +
                   (string.IsNullOrWhiteSpace(prompt) ? "" : $"\n\nYou said: \"{Short(prompt.Trim(), 80)}\"");
        }

        static string LastParagraph(string notes)
        {
            if (string.IsNullOrWhiteSpace(notes)) return null;
            var parts = notes.Replace("\r", "").Split('\n');
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                string p = parts[i].Trim();
                if (p.Length > 0 && !p.StartsWith("Reply draft:") && !p.StartsWith("Focus plan for")) return p;
            }
            return null;
        }

        static int Percent(int a, int b) => b == 0 ? 0 : (int)System.Math.Round(100.0 * a / b);
        static string Short(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 3) + "...";
    }
}
