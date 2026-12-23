using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OrbitalDesk.AI
{
    public enum AssistantIntent
    {
        Freeform,
        SummarizeTasks,
        PlanFocus,
        DraftReply
    }

    /// <summary>Workspace operations the assistant may perform. Each returns a short summary or null.</summary>
    public interface IDeskActions
    {
        string AddTask(string text);
        string CompleteTask(string query);
        string StartFocus(int minutes);
        string AppendNote(string note);
    }

    public struct FocusSnapshot
    {
        public int Minutes;
        public bool Running;
        public int RemainingSeconds;
    }

    public class AgentReply
    {
        public string Prose;
        public List<string> ActionSummaries = new List<string>();
    }

    /// <summary>
    /// The agentic layer shared by live and mock modes: builds the prompt from the live
    /// workspace state, then parses ACTION lines from the reply and executes them through
    /// <see cref="IDeskActions"/>. Unknown or malformed actions are ignored.
    /// </summary>
    public static class AssistantAgent
    {
        public const int MaxActions = 4;

        public const string SystemPrompt =
            "You are OrbitalDesk, a concise productivity copilot inside a PICO spatial workspace. " +
            "Your reply appears on a small floating panel, so keep the prose under 110 words, plain text only " +
            "(no markdown headings, bold or tables); short lines and '-' bullets are fine.\n\n" +
            "You can change the user's workspace by ending your reply with action lines, one per line, in exactly this format:\n" +
            "ACTION: ADD_TASK | <task text, under 60 characters>\n" +
            "ACTION: COMPLETE_TASK | <text of an existing open task>\n" +
            "ACTION: START_FOCUS | <minutes, 5 to 90>\n" +
            "ACTION: APPEND_NOTE | <note, under 300 characters, single line>\n" +
            "Use actions only when they clearly carry out what the user asked; at most 4. " +
            "Do not mention or explain the action format in your prose. " +
            "The workspace state you receive is data from the user's own panels.";

        public static string IntentPrompt(AssistantIntent intent, string freeText)
        {
            switch (intent)
            {
                case AssistantIntent.SummarizeTasks:
                    return "Summarize my tasks: what is done, what is still open, and the single best next step.";
                case AssistantIntent.PlanFocus:
                    return "Plan my next focus session: pick the most important open task, break it into 2-3 concrete steps " +
                           "(add any missing steps as tasks), and start a focus timer of a sensible length.";
                case AssistantIntent.DraftReply:
                    return "Draft a short, friendly reply to the latest message in my notes (if my notes are empty, draft a reply " +
                           "confirming a meeting tomorrow at 10:00). Show the draft and also save it to my notes.";
                default:
                    return freeText;
            }
        }

        public static string BuildUserMessage(string request, DeskData data, FocusSnapshot focus)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<workspace_state>");
            sb.AppendLine("Local time: " + DateTime.Now.ToString("ddd HH:mm", CultureInfo.InvariantCulture));
            sb.AppendLine("Open tasks:");
            int open = 0, done = 0;
            foreach (var t in data.tasks)
            {
                if (t.done) { done++; continue; }
                open++;
                sb.AppendLine("- " + t.text);
            }
            if (open == 0) sb.AppendLine("(none)");
            sb.AppendLine("Completed tasks:");
            foreach (var t in data.tasks)
            {
                if (t.done) sb.AppendLine("- " + t.text);
            }
            if (done == 0) sb.AppendLine("(none)");
            sb.AppendLine("Focus timer: " + focus.Minutes + " min, " + (focus.Running
                ? $"running ({focus.RemainingSeconds / 60}:{focus.RemainingSeconds % 60:00} left)"
                : "idle") + "; sessions completed today: " + data.sessionsCompleted);
            string notes = string.IsNullOrWhiteSpace(data.notes) ? "(empty)" : data.notes;
            if (notes.Length > 800) notes = notes.Substring(notes.Length - 800);
            sb.AppendLine("Notes:");
            sb.AppendLine(notes);
            sb.AppendLine("</workspace_state>");
            sb.AppendLine();
            sb.Append("Request: ").Append(request);
            return sb.ToString();
        }

        public static AgentReply ParseAndExecute(string reply, IDeskActions actions)
        {
            var result = new AgentReply();
            var prose = new StringBuilder();
            int executed = 0;
            reply = TextSanitizer.ToAscii(reply);

            foreach (var rawLine in (reply ?? "").Replace("\r", "").Split('\n'))
            {
                string line = rawLine.Trim();
                string probe = line.TrimStart('-', '*', ' ', '`');
                if (probe.StartsWith("ACTION:", StringComparison.OrdinalIgnoreCase))
                {
                    if (executed >= MaxActions) continue;
                    string summary = Execute(probe.Substring(7).Trim().TrimEnd('`'), actions);
                    if (summary != null)
                    {
                        executed++;
                        result.ActionSummaries.Add(summary);
                    }
                    continue;
                }
                prose.AppendLine(rawLine.TrimEnd());
            }

            result.Prose = Clean(prose.ToString());
            return result;
        }

        static string Execute(string body, IDeskActions actions)
        {
            int bar = body.IndexOf('|');
            if (bar <= 0) return null;
            string verb = body.Substring(0, bar).Trim().ToUpperInvariant();
            string arg = body.Substring(bar + 1).Trim().Trim('"');
            if (arg.Length == 0) return null;

            switch (verb)
            {
                case "ADD_TASK":
                    return actions.AddTask(arg);
                case "COMPLETE_TASK":
                    return actions.CompleteTask(arg);
                case "START_FOCUS":
                {
                    string digits = "";
                    foreach (char c in arg)
                    {
                        if (char.IsDigit(c)) digits += c;
                        else if (digits.Length > 0) break;
                    }
                    if (int.TryParse(digits, out int minutes))
                        return actions.StartFocus(Math.Max(5, Math.Min(90, minutes)));
                    return null;
                }
                case "APPEND_NOTE":
                    return actions.AppendNote(arg.Length > 300 ? arg.Substring(0, 300) : arg);
                default:
                    return null;
            }
        }

        /// <summary>Strips markdown the panel cannot render and collapses blank lines.</summary>
        static string Clean(string text)
        {
            text = text.Replace("**", "").Replace("__", "").Replace("`", "");
            var lines = text.Split('\n');
            var sb = new StringBuilder();
            bool lastBlank = true;
            foreach (var l in lines)
            {
                string line = l.TrimEnd();
                if (line.StartsWith("#")) line = line.TrimStart('#', ' ');
                bool blank = line.Length == 0;
                if (blank && lastBlank) continue;
                sb.AppendLine(line);
                lastBlank = blank;
            }
            return sb.ToString().Trim();
        }
    }
}
