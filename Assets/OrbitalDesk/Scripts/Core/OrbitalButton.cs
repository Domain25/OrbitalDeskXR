using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OrbitalDesk
{
    /// <summary>
    /// A button that works with both input paths PICO Spatial offers:
    /// the uGUI EventSystem (Button.onClick) and raw spatial touches routed by
    /// <see cref="SpatialInputRouter"/>. A short debounce stops one tap firing twice.
    /// Feedback is colour + a slight scale change, both of which sync to the Spatial engine.
    /// </summary>
    [DisallowMultipleComponent]
    public class OrbitalButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public string id;
        public Image background;
        public Text label;

        public Color normalColor = new Color32(28, 38, 66, 255);
        public Color hoverColor = new Color32(44, 60, 102, 255);
        public Color pressedColor = new Color32(120, 225, 255, 255);
        public Color activeColor = new Color32(24, 110, 150, 255);
        public Color labelColor = new Color32(234, 241, 255, 255);
        public Color pressedLabelColor = new Color32(6, 14, 30, 255);

        public event Action Clicked;

        public bool IsToggled { get; private set; }

        const float Debounce = 0.22f;
        const float PulseTime = 0.16f;

        bool _hovered;
        bool _pressed;
        float _lastFire = -10f;
        float _pulseUntil;
        bool _listenerAdded;

        void Awake()
        {
            var button = GetComponent<Button>();
            if (button != null && !_listenerAdded)
            {
                button.onClick.AddListener(Fire);
                _listenerAdded = true;
            }
            Refresh();
        }

        void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            _pulseUntil = 0f;
            Refresh();
        }

        void Update()
        {
            if (_pulseUntil > 0f && Time.unscaledTime > _pulseUntil)
            {
                _pulseUntil = 0f;
                Refresh();
            }
        }

        /// <summary>Activates the button (debounced). Safe to call from any input path.</summary>
        public void Fire()
        {
            if (Time.unscaledTime - _lastFire < Debounce) return;
            _lastFire = Time.unscaledTime;
            _pulseUntil = Time.unscaledTime + PulseTime;
            Refresh();
            try
            {
                Clicked?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void SetPressed(bool pressed)
        {
            if (_pressed == pressed) return;
            _pressed = pressed;
            Refresh();
        }

        public void SetHovered(bool hovered)
        {
            if (_hovered == hovered) return;
            _hovered = hovered;
            Refresh();
        }

        public void SetToggled(bool toggled)
        {
            if (IsToggled == toggled) return;
            IsToggled = toggled;
            Refresh();
        }

        public void SetLabel(string text)
        {
            if (label != null && label.text != text) label.text = text;
        }

        void Refresh()
        {
            bool flash = _pressed || _pulseUntil > 0f;
            Color bg = IsToggled ? activeColor : normalColor;
            if (_hovered && !flash) bg = IsToggled ? Color.Lerp(activeColor, Color.white, 0.18f) : hoverColor;
            if (flash) bg = pressedColor;

            if (background != null && background.color != bg) background.color = bg;
            if (label != null)
            {
                Color lc = flash ? pressedLabelColor : labelColor;
                if (label.color != lc) label.color = lc;
            }

            Vector3 scale = _pressed ? new Vector3(0.96f, 0.96f, 1f) : Vector3.one;
            if (transform.localScale != scale) transform.localScale = scale;
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
        public void OnPointerExit(PointerEventData eventData)
        {
            SetHovered(false);
            SetPressed(false);
        }
        public void OnPointerDown(PointerEventData eventData) => SetPressed(true);
        public void OnPointerUp(PointerEventData eventData) => SetPressed(false);
    }
}
