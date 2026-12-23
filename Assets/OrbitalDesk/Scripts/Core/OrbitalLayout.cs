using UnityEngine;

namespace OrbitalDesk
{
    /// <summary>
    /// Places the workspace panels on an arc (a slice of an orbit around the user) and
    /// animates them between slots. Orbit moves every panel one slot along the ring; the
    /// panel that wraps around swings out behind the others so nothing intersects.
    /// </summary>
    public class OrbitalLayout : MonoBehaviour
    {
        [Tooltip("Panels in default order: left, centre, right.")]
        public Transform[] panels;
        public Vector3 ringCenter = new Vector3(0f, 0.14f, -0.95f);
        public float radius = 1.0f;
        public float[] slotAngles = { -30f, 0f, 30f };
        public float animationTime = 0.5f;
        public float wrapLift = 0.3f;

        int[] _slotOf;
        float[] _fromAngle;
        float[] _toAngle;
        float _animStart = -1f;

        public bool IsAnimating => _animStart >= 0f;

        void Awake()
        {
            EnsureInit();
        }

        void EnsureInit()
        {
            if (_slotOf != null && _slotOf.Length == panels.Length) return;
            _slotOf = new int[panels.Length];
            _fromAngle = new float[panels.Length];
            _toAngle = new float[panels.Length];
            for (int i = 0; i < panels.Length; i++)
            {
                _slotOf[i] = i;
                _fromAngle[i] = _toAngle[i] = slotAngles[i];
            }
        }

        /// <summary>Snaps panels to their slots without animation (used at start).</summary>
        public void ApplyImmediate()
        {
            EnsureInit();
            for (int i = 0; i < panels.Length; i++) Place(i, slotAngles[_slotOf[i]], 0f);
        }

        /// <summary>dir = +1 moves panels to the right, -1 to the left.</summary>
        public void Orbit(int dir)
        {
            EnsureInit();
            int n = slotAngles.Length;
            for (int i = 0; i < panels.Length; i++)
            {
                _fromAngle[i] = CurrentAngle(i);
                _slotOf[i] = ((_slotOf[i] + dir) % n + n) % n;
                _toAngle[i] = slotAngles[_slotOf[i]];
            }
            _animStart = Time.unscaledTime;
        }

        /// <summary>Returns every panel to its default slot.</summary>
        public void ResetView()
        {
            EnsureInit();
            for (int i = 0; i < panels.Length; i++)
            {
                _fromAngle[i] = CurrentAngle(i);
                _slotOf[i] = i;
                _toAngle[i] = slotAngles[i];
                if (panels[i] != null && !panels[i].gameObject.activeSelf) panels[i].gameObject.SetActive(true);
            }
            _animStart = Time.unscaledTime;
        }

        /// <summary>Index of the panel currently in the centre slot.</summary>
        public int CenterPanel()
        {
            EnsureInit();
            int centerSlot = slotAngles.Length / 2;
            for (int i = 0; i < _slotOf.Length; i++)
            {
                if (_slotOf[i] == centerSlot) return i;
            }
            return 0;
        }

        public void SetPanelVisible(int index, bool visible)
        {
            if (index < 0 || index >= panels.Length || panels[index] == null) return;
            if (panels[index].gameObject.activeSelf != visible) panels[index].gameObject.SetActive(visible);
        }

        public bool IsPanelVisible(int index)
        {
            return index >= 0 && index < panels.Length && panels[index] != null && panels[index].gameObject.activeSelf;
        }

        float CurrentAngle(int i)
        {
            if (!IsAnimating) return _toAngle[i];
            float t = Mathf.Clamp01((Time.unscaledTime - _animStart) / animationTime);
            return Mathf.Lerp(_fromAngle[i], _toAngle[i], Ease(t));
        }

        void Update()
        {
            if (!IsAnimating) return;
            float t = Mathf.Clamp01((Time.unscaledTime - _animStart) / animationTime);
            float e = Ease(t);
            for (int i = 0; i < panels.Length; i++)
            {
                float angle = Mathf.Lerp(_fromAngle[i], _toAngle[i], e);
                bool wraps = Mathf.Abs(_toAngle[i] - _fromAngle[i]) > 40f;
                float lift = wraps ? Mathf.Sin(t * Mathf.PI) * wrapLift : 0f;
                Place(i, angle, lift);
            }
            if (t >= 1f) _animStart = -1f;
        }

        void Place(int i, float angleDeg, float extraRadius)
        {
            var p = panels[i];
            if (p == null) return;
            float a = angleDeg * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            p.localPosition = ringCenter + dir * (radius + extraRadius);
            // Canvas front faces local -Z, so pointing +Z away from the ring centre
            // makes every panel face the user.
            p.localRotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        static float Ease(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }
    }
}
