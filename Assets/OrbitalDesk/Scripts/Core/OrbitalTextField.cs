using System;
using UnityEngine;
using UnityEngine.UI;

namespace OrbitalDesk
{
    /// <summary>
    /// Lightweight text field driven by the in-app <see cref="OrbitalKeyboard"/>.
    /// Tapping it asks the app for keyboard focus.
    /// </summary>
    public class OrbitalTextField : MonoBehaviour
    {
        public string displayName = "Field";
        public Text display;
        public OrbitalButton button;
        public string placeholder = "Tap to type...";
        public int maxChars = 280;
        public int visibleChars = 120;
        public bool multiline;

        public event Action<OrbitalTextField> FocusRequested;
        public event Action<string> Submitted;
        public event Action<string> Changed;

        public string Value { get; private set; } = "";
        public bool Focused { get; private set; }

        bool _wired;

        void Awake()
        {
            Wire();
            Render();
        }

        /// <summary>Hooks the tap handler; safe to call more than once.</summary>
        public void Wire()
        {
            if (_wired || button == null) return;
            button.Clicked += () => FocusRequested?.Invoke(this);
            _wired = true;
        }

        public void SetFocused(bool focused)
        {
            Focused = focused;
            if (button != null) button.SetToggled(focused);
            Render();
        }

        public void SetValue(string value, bool notify = false)
        {
            value ??= "";
            if (value.Length > maxChars) value = value.Substring(value.Length - maxChars);
            Value = value;
            Render();
            if (notify) Changed?.Invoke(Value);
        }

        public void Append(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            int room = maxChars - Value.Length;
            if (room <= 0) return;
            if (text.Length > room) text = text.Substring(0, room);
            Value += text;
            Render();
            Changed?.Invoke(Value);
        }

        public void Backspace()
        {
            if (Value.Length == 0) return;
            Value = Value.Substring(0, Value.Length - 1);
            Render();
            Changed?.Invoke(Value);
        }

        public void Clear()
        {
            if (Value.Length == 0) return;
            Value = "";
            Render();
            Changed?.Invoke(Value);
        }

        /// <summary>Enter key: new line for multi-line fields, submit otherwise.</summary>
        public void Enter()
        {
            if (multiline) Append("\n");
            else Submitted?.Invoke(Value);
        }

        void Render()
        {
            if (display == null) return;
            string shown;
            Color color;
            if (string.IsNullOrEmpty(Value))
            {
                shown = Focused ? "|" : placeholder;
                color = Focused ? OrbitalTheme.Accent : OrbitalTheme.TextSecondary;
            }
            else
            {
                string v = Value;
                if (v.Length > visibleChars) v = "..." + v.Substring(v.Length - visibleChars);
                shown = Focused ? v + "|" : v;
                color = OrbitalTheme.TextPrimary;
            }
            if (display.text != shown) display.text = shown;
            if (display.color != color) display.color = color;
        }
    }
}
