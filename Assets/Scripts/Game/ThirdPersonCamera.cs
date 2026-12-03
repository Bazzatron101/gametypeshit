using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// Free third-person camera: orbits the target with mouse (or right stick) look and follows
    /// it every frame. The cursor is locked while playing; Escape frees it and a click locks it again.
    /// Presentation only: the simulation never reads the camera. The local input source does,
    /// to make movement camera-relative.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the views have moved this frame
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        /// <summary>Starting values, shared with the scene builder so the editor view matches the first frame.</summary>
        public const float DefaultTargetHeight = 1.4f;
        public const float DefaultDistance = 7f;
        public const float DefaultPitch = 30f;

        /// <summary>How far the third-person camera can look up, in degrees (negative looks up): aim goes up as well as down (ticket 140). A scene saved with a smaller range still gets this one.</summary>
        public const float ThirdPersonMinPitch = -35f;

        [SerializeField] private Transform target;
        [SerializeField, Tooltip("Look-at point above the target's feet, in metres")] private float targetHeight = DefaultTargetHeight;
        [SerializeField, Min(1f)] private float distance = DefaultDistance;
        [SerializeField] private float minPitch = -5f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField, Tooltip("Degrees per pixel of mouse movement")] private float mouseSensitivity = 0.15f;
        [SerializeField, Tooltip("Degrees per second at full stick")] private float stickSensitivity = 180f;

        [SerializeField] private float yaw;
        [SerializeField] private float pitch = DefaultPitch;

        private InputAction _look;
        private SimulationRunner _runner;

        // First person (ticket 138): the same camera, at the hunter's eyes, with the hunter's own body hidden from it.
        public const string FirstPersonKey = "hs-first-person";
        public const float DefaultEyeHeight = 1.6f;
        private const float FirstPersonMaxPitch = 80f;
        private bool _firstPerson;
        private float _eyeHeight = DefaultEyeHeight;
        private readonly System.Collections.Generic.List<Renderer> _hiddenBody = new System.Collections.Generic.List<Renderer>();
        private Transform _hiddenFor;
        private int _bodyRefreshIn;

        /// <summary>True while the camera is at the hunter's eyes.</summary>
        public bool IsFirstPerson => _firstPerson;

        /// <summary>How high the eyes are above the hunter's feet (a species' own, ticket 138).</summary>
        public float EyeHeight
        {
            get => _eyeHeight;
            set => _eyeHeight = Mathf.Max(0.3f, value);
        }

        /// <summary>The current look direction's yaw and pitch in degrees (for tests).</summary>
        public float Yaw => yaw;
        public float Pitch => pitch;

        /// <summary>Switches between first and third person. The choice is the player's setting: it is saved and starts the next game.</summary>
        public void SetFirstPerson(bool on)
        {
            if (on == _firstPerson) return;
            _firstPerson = on;
            pitch = on ? Mathf.Clamp(pitch, -FirstPersonMaxPitch, FirstPersonMaxPitch) : Mathf.Clamp(pitch, Mathf.Min(minPitch, ThirdPersonMinPitch), maxPitch);
            ShowBody(!on);
            try { PlayerPrefs.SetInt(FirstPersonKey, on ? 1 : 0); }
            catch { /* preferences unavailable: the choice lasts this session */ }
        }

        /// <summary>The hunter's body shows in third person; in first person it only casts a shadow, so it is not seen from the eyes.</summary>
        private void ShowBody(bool shown)
        {
            if (!shown && target != null)
            {
                if (_hiddenFor != target) { _hiddenBody.Clear(); _hiddenFor = target; }
                foreach (var r in target.GetComponentsInChildren<Renderer>(true))
                    if (r != null && !_hiddenBody.Contains(r)) _hiddenBody.Add(r);
            }
            foreach (var r in _hiddenBody)
                if (r != null) r.shadowCastingMode = shown ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            if (shown) { _hiddenBody.Clear(); _hiddenFor = null; }
        }

        public Transform Target => target;

        /// <summary>Follows <paramref name="newTarget"/> from now on (online, the local player's view appears after joining).</summary>
        public void SetTarget(Transform newTarget) => target = newTarget;
        public float Distance => distance;
        public float TargetHeight => targetHeight;

        private readonly System.Collections.Generic.HashSet<object> _openMenus = new System.Collections.Generic.HashSet<object>();

        /// <summary>True while any menu is open: clicks do not re-capture the cursor and the mouse does not orbit.</summary>
        public bool InMenu => _openMenus.Count > 0;

        /// <summary>Frees the cursor for <paramref name="menu"/>. Several menus can be open at once.</summary>
        public void ReleaseCursorForMenu(object menu)
        {
            _openMenus.Add(menu);
            LockCursor(false);
        }

        /// <summary>
        /// Closes <paramref name="menu"/>. The cursor is re-captured only when this was the last open
        /// menu and <paramref name="recapture"/> asks for it.
        /// </summary>
        public void EndMenu(object menu, bool recapture)
        {
            _openMenus.Remove(menu);
            if (!InMenu && recapture && Application.isFocused) LockCursor(true);
        }

        private const float JumpFollowRate = 4f;
        private float _followHeight;

        private void Start()
        {
            _look = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Look") : null;
            _look?.Enable();
            if (GetComponent<FirstPersonArms>() == null) gameObject.AddComponent<FirstPersonArms>(); // arms and weapon in first person (ticket 139)
            try { _firstPerson = PlayerPrefs.GetInt(FirstPersonKey, 0) == 1; }
            catch { _firstPerson = false; }
            if (Application.isFocused && !InMenu) LockCursor(true); // a menu opened first keeps the cursor free
        }

        /// <summary>The aim's pitch in degrees, positive looking up: where shots climb or dive (ticket 140).</summary>
        public float AimPitchUp => -pitch;

        /// <summary>A small cross at the middle of the screen shows where the aim points, in both camera modes (ticket 140).</summary>
        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (target == null || InMenu || Cursor.lockState != CursorLockMode.Locked) return;
            var centre = new Vector2(UiScale.Width / 2f, UiScale.Height / 2f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(centre.x - 1f, centre.y - 8f, 2f, 16f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centre.x - 8f, centre.y - 1f, 16f, 2f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void LateUpdate()
        {
            HandleCursorLock();
            var keys = Keyboard.current;
            if (!InMenu && keys != null && keys.vKey.wasPressedThisFrame) SetFirstPerson(!_firstPerson); // V switches (ticket 138)

            if (_look != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var delta = _look.ReadValue<Vector2>();
                // Mouse delta is pixels per frame; stick is -1..1 and needs time scaling.
                var isMouse = _look.activeControl != null && _look.activeControl.device is Pointer;
                var scale = isMouse ? mouseSensitivity : stickSensitivity * Time.deltaTime;
                yaw += delta.x * scale;
                pitch = _firstPerson ? Mathf.Clamp(pitch - delta.y * scale, -FirstPersonMaxPitch, FirstPersonMaxPitch) : Mathf.Clamp(pitch - delta.y * scale, Mathf.Min(minPitch, ThirdPersonMinPitch), maxPitch);
            }

            if (target == null) return;
            // Height (a jump) is followed gently, so the view doesn't bob a full jump every hop.
            _followHeight = Mathf.Lerp(_followHeight, target.position.y, 1f - Mathf.Exp(-JumpFollowRate * Time.deltaTime));
            if (_firstPerson)
            {
                _runner ??= FindAnyObjectByType<SimulationRunner>();
                var me = _runner != null && _runner.World != null ? _runner.LocalPlayerId : null;
                if (me.HasValue && _runner.World.HasPlayer(me.Value) && _runner.World.GetPlayer(me.Value).Species != null)
                    _eyeHeight = _runner.World.GetPlayer(me.Value).Species.EyeHeight; // set per species (ADR 0024)
                if (_hiddenFor != target || --_bodyRefreshIn < 0) { _bodyRefreshIn = 60; ShowBody(false); } // a new target or new parts: hide again
                var eye = new Vector3(target.position.x, _followHeight, target.position.z) + Vector3.up * _eyeHeight;
                transform.position = eye;
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f); // positive pitch looks down, as the orbit's does
                return;
            }
            if (_hiddenFor != null) ShowBody(true);
            var focus = new Vector3(target.position.x, _followHeight, target.position.z) + Vector3.up * targetHeight;
            transform.position = CameraMath.OrbitPosition(focus, yaw, pitch, distance);
            transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
        }

        private void HandleCursorLock()
        {
            if (InMenu) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) LockCursor(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnDisable() => LockCursor(false);
    }
}
