using System.Linq;
using System.Collections;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Checks the camera rig and heavy attack wiring in the real greybox scene. Orbit and
    /// camera-relative maths are covered in CameraMathTest; aim and heavy rules in SimulationAimAndHeavyTest.
    /// </summary>
    public class GreyboxCameraTest
    {
        private static readonly PlayerId LocalPlayer = new PlayerId(1);

        private SimulationRunner _runner;
        private PlayerView _player;
        private ThirdPersonCamera _camera;

        [UnitySetUp]
        public IEnumerator LoadGreybox()
        {
            TestSaves.UseFreshFolder();
            yield return SceneManager.LoadSceneAsync("Greybox", LoadSceneMode.Single);
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            _player = Object.FindAnyObjectByType<PlayerView>();
            _camera = Object.FindAnyObjectByType<ThirdPersonCamera>();
            Assert.That(_camera, Is.Not.Null, "Greybox scene needs a ThirdPersonCamera");
            Assert.That(_camera.Target, Is.EqualTo(_player.transform), "camera follows the player");
        }

        [UnityTest]
        public IEnumerator TheFirstPersonArmsAreDrawnOnlyByTheirOwnOverlayCameraAndOnlyInFirstPerson()
        {
            var layer = LayerMask.NameToLayer(FirstPersonArms.LayerName);
            Assert.That(layer, Is.GreaterThanOrEqualTo(0), "the arms have a layer of their own (ticket 158)");
            _camera.SetFirstPerson(true);
            yield return null;
            yield return null;

            var arms = _camera.GetComponent<FirstPersonArms>();
            var main = _camera.GetComponent<Camera>();
            Assert.That(arms.Root, Is.Not.Null);
            Assert.That(arms.Root.GetComponentsInChildren<Transform>(true), Has.All.Matches<Transform>(t => t.gameObject.layer == layer), "the arms and the weapon are all on it");
            Assert.That(main.cullingMask & (1 << layer), Is.EqualTo(0), "the main camera does not draw it");
            Assert.That(arms.OverlayCamera, Is.Not.Null);
            Assert.That(arms.OverlayCamera.cullingMask, Is.EqualTo(1 << layer), "the overlay draws only it");
            Assert.That(arms.OverlayCamera.GetUniversalAdditionalCameraData().clearDepth, Is.True, "and clears depth, so walls never cut through");
            Assert.That(arms.OverlayCamera.enabled, Is.True);
            Assert.That(arms.OverlayCamera.fieldOfView, Is.EqualTo(main.fieldOfView).Within(0.01f));
            Assert.That(main.GetUniversalAdditionalCameraData().cameraStack, Has.Member(arms.OverlayCamera));

            _camera.SetFirstPerson(false);
            yield return null;
            yield return null;
            Assert.That(arms.OverlayCamera.enabled, Is.False, "off in third person");
            UnityEngine.PlayerPrefs.DeleteKey(ThirdPersonCamera.FirstPersonKey);
        }

        [UnityTest]
        public IEnumerator FirstPersonSitsAtTheEyesHidesTheBodyAndKeepsMovementCameraRelative()
        {
            _camera.SetFirstPerson(true);
            yield return null;
            yield return null;

            var eye = _player.transform.position + Vector3.up * _camera.EyeHeight;
            Assert.That(Vector3.Distance(_camera.transform.position, eye), Is.LessThan(0.6f), "at the hunter's eyes");
            var bodies = _player.GetComponentsInChildren<Renderer>(true);
            Assert.That(bodies, Is.Not.Empty);
            Assert.That(bodies, Has.All.Matches<Renderer>(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly), "not drawn from the hunter's own eyes");

            // The aim the input reads is the camera's yaw, the same in both modes.
            var yaw = _camera.transform.eulerAngles.y;
            Assert.That(yaw, Is.EqualTo(_camera.Yaw).Within(0.5f));

            _camera.SetFirstPerson(false);
            yield return null;
            Assert.That(_player.GetComponentsInChildren<Renderer>(true), Has.All.Matches<Renderer>(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On), "shown again");
            var focus = _player.transform.position + Vector3.up * _camera.TargetHeight;
            Assert.That(Vector3.Distance(_camera.transform.position, focus), Is.EqualTo(_camera.Distance).Within(0.1f));
            UnityEngine.PlayerPrefs.DeleteKey(ThirdPersonCamera.FirstPersonKey);
        }

        [UnityTest]
        public IEnumerator FirstPersonShowsTheArmsAndTheWornWeaponAndOnlyThen()
        {
            var arms = _camera.GetComponent<FirstPersonArms>();
            Assert.That(arms, Is.Not.Null);
            yield return null;
            Assert.That(arms.Root == null || !arms.Root.gameObject.activeSelf, Is.True, "not in third person");

            _camera.SetFirstPerson(true);
            yield return null;
            yield return null;
            Assert.That(arms.Root, Is.Not.Null);
            Assert.That(arms.Root.gameObject.activeSelf, Is.True);
            Assert.That(arms.Root.GetComponentsInChildren<Renderer>().Select(r => r.name), Does.Contain("Right arm_AI").And.Contain("Left arm_AI"));
            var weapon = _runner.World.GetPlayer(LocalPlayer).Worn[(int)GearSlot.Weapon];
            if (weapon != null) Assert.That(arms.WeaponLook, Is.Not.Null, "the worn weapon is in hand");

            _runner.SetCommandSource(LocalPlayer, new ConstantCommandSource(new PlayerCommand(0f, 0f, lightAttack: true)));
            yield return new WaitForSeconds(0.3f);
            Assert.That(arms.Root.gameObject.activeSelf, Is.True, "still there through a swing");

            _camera.SetFirstPerson(false);
            yield return null;
            Assert.That(arms.Root.gameObject.activeSelf, Is.False);
            UnityEngine.PlayerPrefs.DeleteKey(ThirdPersonCamera.FirstPersonKey);
        }

        [UnityTest]
        public IEnumerator CameraFollowsThePlayerAtItsOrbitDistance()
        {
            _runner.SetCommandSource(LocalPlayer, new ConstantCommandSource(new PlayerCommand(1f, 0f)));
            var startCamera = _camera.transform.position;

            yield return new WaitForSeconds(0.5f);

            var focus = _player.transform.position + Vector3.up * _camera.TargetHeight;
            Assert.That(Vector3.Distance(_camera.transform.position, focus), Is.EqualTo(_camera.Distance).Within(0.05f));
            Assert.That(_camera.transform.position.x - startCamera.x, Is.GreaterThan(1f), "moved with the player");
            var toPlayer = (focus - _camera.transform.position).normalized;
            Assert.That(Vector3.Dot(_camera.transform.forward, toPlayer), Is.GreaterThan(0.999f), "looking at the player");
        }

        [UnityTest]
        public IEnumerator HeavyAttackCommandSwingsAfterItsWindup()
        {
            var swung = false;
            _runner.SetCommandSource(LocalPlayer, new ConstantCommandSource(new PlayerCommand(0f, 0f, heavyAttack: true)));

            var deadline = Time.time + 2f;
            while (!swung && Time.time < deadline)
            {
                yield return null;
                foreach (var e in _runner.FrameEvents)
                    if (e is AttackPerformed a && a.Kind == AttackKind.Heavy) swung = true;
            }

            Assert.That(swung, Is.True);
        }
    }
}
