using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The hunter's arms and weapon in first person (ticket 139). Two arms (one shared shape, tinted with the hunter's colour), the worn
    /// weapon in the right hand built from its gear look, and motion timed to the simulation's events: a swing for each light or heavy
    /// attack, a thrust for a cast with the charge shown as a pull back while a skill is held, a dip for the dodge, a punch for fists, and a
    /// kick for a bow or staff shot. Everything is a placeholder shape made in code and named with the AI suffix. It rides on the camera and is
    /// shown only in first person; it is drawn at arm's length, close to the eyes.
    /// </summary>
    [DefaultExecutionOrder(110)] // after the camera has moved this frame
    public sealed class FirstPersonArms : MonoBehaviour
    {
        private const float SwingSeconds = 0.28f;
        private const float DipSeconds = 0.35f;

        private ThirdPersonCamera _camera;
        private SimulationRunner _runner;
        private Transform _root, _right, _left;
        private Material _skin;
        private GameObject _weaponLook;
        private string _weaponId;
        private float _swingAt = -10f, _swingSize = 1f, _dipAt = -10f, _castAt = -10f;
        private bool _punchLeft;
        private bool _ranged;

        /// <summary>The root of the arms (for tests).</summary>
        public Transform Root => _root;

        /// <summary>The weapon look in hand, or null with none (for tests).</summary>
        public GameObject WeaponLook => _weaponLook;

        private void Start()
        {
            _camera = GetComponent<ThirdPersonCamera>();
            _runner = FindAnyObjectByType<SimulationRunner>();
        }

        private void LateUpdate()
        {
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (_camera == null || world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var show = _camera.IsFirstPerson;
            if (_root == null)
            {
                if (!show) return;
                Build();
            }
            _root.gameObject.SetActive(show && !world.GetPlayer(me.Value).IsDefeated);
            if (!show) return;

            var state = world.GetPlayer(me.Value);
            _skin.color = CharacterLooks.Colour(state.Look);
            SyncWeapon(state);
            foreach (var e in _runner.FrameEvents)
            {
                switch (e)
                {
                    case AttackPerformed attack when attack.Player == me.Value:
                        _swingAt = Time.time;
                        _swingSize = attack.Kind == AttackKind.Heavy ? 1.6f : 1f;
                        _ranged = attack.Weapon != null && attack.Weapon.Effect != SkillEffectKind.Cone;
                        _punchLeft = !_punchLeft;
                        break;
                    case SkillUsed skill when skill.Player == me.Value:
                        _castAt = Time.time;
                        break;
                    case DodgePerformed dodge when dodge.Player == me.Value:
                        _dipAt = Time.time;
                        break;
                }
            }
            Pose(state);
        }

        private void Build()
        {
            _root = new GameObject("First-person arms_AI").transform;
            _root.SetParent(transform, false);
            _skin = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = "FirstPersonArms_AI" };
            _right = Arm("Right arm_AI", new Vector3(0.28f, -0.3f, 0.55f));
            _left = Arm("Left arm_AI", new Vector3(-0.28f, -0.3f, 0.55f));
        }

        private Transform Arm(string name, Vector3 at)
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arm.name = name;
            Destroy(arm.GetComponent<Collider>());
            arm.transform.SetParent(_root, false);
            arm.transform.localPosition = at;
            arm.transform.localScale = new Vector3(0.1f, 0.22f, 0.1f);
            arm.transform.localRotation = Quaternion.Euler(80f, 0f, 0f); // pointing ahead
            arm.GetComponent<Renderer>().sharedMaterial = _skin;
            return arm.transform;
        }

        /// <summary>The worn weapon, built from its look and put in the right hand; a change of weapon changes it.</summary>
        private void SyncWeapon(PlayerState state)
        {
            var weapon = state.Worn[(int)GearSlot.Weapon];
            var id = weapon?.Id;
            if (id == _weaponId) return;
            _weaponId = id;
            if (_weaponLook != null) Destroy(_weaponLook);
            _weaponLook = null;
            if (weapon == null) return;
            var catalog = GearLooks.Catalog(_runner.Content);
            catalog.TryGetValue(weapon.Id, out var prefab);
            _weaponLook = GearLooks.Wear(weapon, prefab, _right.GetComponent<Renderer>());
            _weaponLook.name = "Weapon_AI";
            _weaponLook.transform.SetParent(_right, false);
            _weaponLook.transform.localPosition = new Vector3(0f, 2.2f, 0.2f); // out past the hand, in the arm's own (stretched) space
            _weaponLook.transform.localRotation = Quaternion.Euler(-60f, 0f, 0f);
            _weaponLook.transform.localScale = new Vector3(2.5f, 1.2f, 2.5f); // the arm is 0.1 wide and 0.22 long: undo the squash
        }

        private void Pose(PlayerState state)
        {
            var now = Time.time;
            var swing = Mathf.Clamp01((now - _swingAt) / SwingSeconds);
            var cast = Mathf.Clamp01((now - _castAt) / SwingSeconds);
            var dip = Mathf.Clamp01((now - _dipAt) / DipSeconds);
            var charging = state.ChargingSlot.HasValue ? Mathf.Clamp01(state.ChargeFraction) : 0f;

            var arms = state.Worn[(int)GearSlot.Weapon] == null || _weaponLook == null; // fists
            var basePos = new Vector3(0f, -0.3f, 0.55f);
            var offset = Vector3.zero;
            offset.y -= Mathf.Sin(dip * Mathf.PI) * 0.35f; // a dip for the dodge
            offset.z -= charging * 0.2f; // held back while charging
            var pitch = 0f;
            var yaw = 0f;
            var roll = 0f;
            if (swing < 1f)
            {
                var s = Mathf.Sin(swing * Mathf.PI);
                if (_ranged) { offset.z -= s * 0.12f; pitch -= s * 12f; } // a shot kicks back
                else if (arms) { offset.z += s * 0.25f; } // a punch
                else { yaw = Mathf.Lerp(40f, -50f, swing) * _swingSize; roll = s * 25f * _swingSize; pitch -= s * 30f * _swingSize; } // a slash across
            }
            if (cast < 1f) { offset.z += Mathf.Sin(cast * Mathf.PI) * 0.3f; pitch -= Mathf.Sin(cast * Mathf.PI) * 20f; }

            _right.localPosition = basePos + new Vector3(0.28f, 0f, 0f) + offset;
            _right.localRotation = Quaternion.Euler(80f + pitch, yaw, roll);
            var leftOffset = arms && swing < 1f && _punchLeft ? new Vector3(0f, 0f, Mathf.Sin(swing * Mathf.PI) * 0.25f) : Vector3.zero;
            _left.localPosition = basePos + new Vector3(-0.28f, 0f, 0f) + new Vector3(0f, offset.y, offset.z * 0.5f) + leftOffset;
            _left.localRotation = Quaternion.Euler(80f + pitch * 0.5f, -yaw * 0.3f, 0f);
        }
    }
}
