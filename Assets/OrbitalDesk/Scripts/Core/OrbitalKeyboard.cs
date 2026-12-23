using UnityEngine;
using UnityEngine.UI;

namespace OrbitalDesk
{
    /// <summary>
    /// In-app spatial keyboard. Every key is a pre-built <see cref="OrbitalButton"/> whose
    /// id is either a character or a command (DEL, ENTER, SPACE, SHIFT, CLEAR, HIDE).
    /// </summary>
    public class OrbitalKeyboard : MonoBehaviour
    {
        public OrbitalButton[] keys;
        public Text targetLabel;

        OrbitalTextField _target;
        OrbitalDeskApp _app;
        bool _shift;
        bool _initialised;

        public void Init(OrbitalDeskApp app)
        {
            _app = app;
            if (_initialised) return;
            _initialised = true;
            foreach (var key in keys)
            {
                if (key == null) continue;
                var k = key;
                k.Clicked += () => Press(k.id);
            }
            UpdateCase();
            SetTarget(null);
        }

        public void SetTarget(OrbitalTextField field)
        {
            _target = field;
            if (targetLabel != null)
            {
                targetLabel.text = field == null
                    ? "Tap a text box to type"
                    : "Typing into: " + field.displayName + (field.multiline ? "   (Enter = new line)" : "   (Enter = submit)");
            }
        }

        void Press(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            switch (id)
            {
                case "HIDE":
                    _app?.SetKeyboardVisible(false);
                    return;
                case "SHIFT":
                    _shift = !_shift;
                    UpdateCase();
                    return;
            }

            if (_target == null)
            {
                _app?.Toast("Tap a text box first");
                return;
            }

            switch (id)
            {
                case "DEL": _target.Backspace(); break;
                case "ENTER": _target.Enter(); break;
                case "SPACE": _target.Append(" "); break;
                case "CLEAR": _target.Clear(); break;
                default:
                    _target.Append(_shift ? id.ToUpperInvariant() : id);
                    if (_shift)
                    {
                        _shift = false;
                        UpdateCase();
                    }
                    break;
            }
        }

        void UpdateCase()
        {
            foreach (var key in keys)
            {
                if (key == null || key.id == null) continue;
                if (key.id.Length == 1 && char.IsLetter(key.id[0]))
                {
                    key.SetLabel(_shift ? key.id.ToUpperInvariant() : key.id);
                }
                else if (key.id == "SHIFT")
                {
                    key.SetToggled(_shift);
                }
            }
        }
    }
}
