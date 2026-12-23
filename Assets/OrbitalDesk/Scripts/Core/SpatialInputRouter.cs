using System.Collections.Generic;
using ByteDance.PICO.SpatialAdapter;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace OrbitalDesk
{
    /// <summary>
    /// Routes PICO Spatial input (gaze/hand pinch on device, mouse pointer in the Emulator)
    /// to <see cref="OrbitalButton"/>s, using the documented EnhancedTouch +
    /// SpatialInputSupport.GetInputState path. Press feedback on Began, activation on Ended.
    /// </summary>
    public class SpatialInputRouter : MonoBehaviour
    {
        readonly Dictionary<int, OrbitalButton> _pressed = new Dictionary<int, OrbitalButton>();
        bool _loggedFailure;

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        void OnDisable()
        {
            foreach (var b in _pressed.Values)
            {
                if (b != null) b.SetPressed(false);
            }
            _pressed.Clear();
        }

        void Update()
        {
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                Touch touch = touches[i];
                SpatialInputState state;
                try
                {
                    state = SpatialInputSupport.GetInputState(touch);
                }
                catch (System.Exception e)
                {
                    if (!_loggedFailure)
                    {
                        _loggedFailure = true;
                        Debug.LogWarning("[OrbitalDesk] Spatial input state unavailable: " + e.Message);
                    }
                    continue;
                }

                int key = touch.touchId;
                switch (state.phase)
                {
                    case TouchPhase.Began:
                    {
                        var button = FindButton(state.targetObject);
                        if (button != null)
                        {
                            _pressed[key] = button;
                            button.SetPressed(true);
                        }
                        break;
                    }
                    case TouchPhase.Ended:
                    {
                        var current = FindButton(state.targetObject);
                        if (_pressed.TryGetValue(key, out var started))
                        {
                            _pressed.Remove(key);
                            if (started != null)
                            {
                                started.SetPressed(false);
                                if (current == null || current == started) started.Fire();
                            }
                        }
                        else if (current != null)
                        {
                            // Began and Ended landed in the same frame.
                            current.Fire();
                        }
                        break;
                    }
                    case TouchPhase.Canceled:
                    {
                        if (_pressed.TryGetValue(key, out var started))
                        {
                            _pressed.Remove(key);
                            if (started != null) started.SetPressed(false);
                        }
                        break;
                    }
                }
            }
        }

        static OrbitalButton FindButton(GameObject target)
        {
            if (target == null) return null;
            return target.GetComponentInParent<OrbitalButton>();
        }
    }
}
