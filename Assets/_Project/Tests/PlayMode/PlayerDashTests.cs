using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EMeiJinDing.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EMeiJinDing.Tests
{
    /// <summary>
    /// Play mode tests for <see cref="PlayerDash"/>: camera-relative WASD direction, distance
    /// clamping, cooldown handling, and the wiring of the component on the Player in GrayBoxArena.
    /// </summary>
    public class PlayerDashTests : InputTestFixture
    {
        private const string ArenaSceneName = "GrayBoxArena";
        private const float DotTolerance = 0.999f;

        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private Keyboard _keyboard;
        private GameObject _playerObject;
        private PlayerDash _dash;
        private Camera _camera;

        public override void Setup()
        {
            base.Setup();

            _createdObjects.Clear();
            _playerObject = null;
            _dash = null;
            _camera = null;
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            foreach (GameObject created in _createdObjects)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _createdObjects.Clear();
            base.TearDown();
        }

        [Test]
        public void CanDash_IsTrue_WhenTheComponentIsCreated()
        {
            CreateDash();

            Assert.That(_dash.IsDashing, Is.False);
            Assert.That(_dash.IsInvulnerable, Is.False);
            Assert.That(_dash.CanDash, Is.True);
        }

        [UnityTest]
        public IEnumerator Dash_WithNoDirectionKey_DashesAlongCameraForward()
        {
            CreateDash();

            Press(_keyboard.spaceKey);
            yield return null;
            yield return new WaitForSeconds(0.1f);

            AssertDashDisplacement(CameraForwardOnGround());
        }

        [UnityTest]
        public IEnumerator Dash_WithWKey_DashesAlongCameraForward()
        {
            CreateDash();

            Press(_keyboard.wKey);
            Press(_keyboard.spaceKey);
            yield return null;
            yield return new WaitForSeconds(0.1f);

            AssertDashDisplacement(CameraForwardOnGround());
        }

        [UnityTest]
        public IEnumerator Dash_WithSKey_DashesAgainstCameraForward()
        {
            CreateDash();

            Press(_keyboard.sKey);
            Press(_keyboard.spaceKey);
            yield return null;
            yield return new WaitForSeconds(0.1f);

            AssertDashDisplacement(-CameraForwardOnGround());
        }

        [UnityTest]
        public IEnumerator Dash_WithDKey_DashesAlongCameraRight()
        {
            CreateDash();

            Press(_keyboard.dKey);
            Press(_keyboard.spaceKey);
            yield return null;
            yield return new WaitForSeconds(0.1f);

            AssertDashDisplacement(CameraRightOnGround());
        }

        [UnityTest]
        public IEnumerator Dash_WithAKey_DashesAgainstCameraRight()
        {
            CreateDash();

            Press(_keyboard.aKey);
            Press(_keyboard.spaceKey);
            yield return null;
            yield return new WaitForSeconds(0.1f);

            AssertDashDisplacement(-CameraRightOnGround());
        }

        [UnityTest]
        public IEnumerator Dash_WithWAndD_DashesDiagonallyAtFullDistance()
        {
            CreateDash();

            Press(_keyboard.wKey);
            Press(_keyboard.dKey);
            Press(_keyboard.spaceKey);
            yield return null;
            yield return new WaitForSeconds(0.1f);

            Vector3 expected = (CameraForwardOnGround() + CameraRightOnGround()).normalized;
            AssertDashDisplacement(expected);
        }

        [UnityTest]
        public IEnumerator Dash_DoesNotOvershoot_WhenAFrameIsLongerThanTheDash()
        {
            CreateDash(dashDistance: 5f, dashDuration: 0.001f, dashCooldown: 0f);

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;
            yield return null;

            AssertDashDisplacement(CameraForwardOnGround(), 5f);
            Assert.That(_dash.IsDashing, Is.False, "The dash should have finished.");
            Assert.That(_dash.CanDash, Is.True);
        }

        [UnityTest]
        public IEnumerator Dash_WithZeroDuration_MovesTheFullDistanceInOneFrame()
        {
            CreateDash(dashDistance: 3f, dashDuration: 0f, dashCooldown: 0f);

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;
            yield return null;

            AssertDashDisplacement(CameraForwardOnGround(), 3f);
            Assert.That(_dash.IsDashing, Is.False, "A zero second dash should finish immediately.");
        }

        [UnityTest]
        public IEnumerator Dash_StartsCooldownOnlyAfterTheDashFinishes()
        {
            CreateDash(dashDuration: 0.2f, dashCooldown: 0.5f);

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;

            Assert.That(_dash.IsDashing, Is.True, "Space should start a dash.");
            Assert.That(_dash.CanDash, Is.False, "A dash cannot start while another dash is running.");

            Release(_keyboard.spaceKey);
            yield return new WaitForSeconds(0.3f);

            Assert.That(_dash.IsDashing, Is.False, "The dash should have finished.");
            Assert.That(_dash.CanDash, Is.False, "The cooldown should still be running after the dash finished.");

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.That(_dash.IsDashing, Is.False, "A dash started while still on cooldown.");

            Release(_keyboard.spaceKey);
            yield return new WaitForSeconds(0.6f);

            Assert.That(_dash.CanDash, Is.True, "The dash should be available again once the cooldown elapsed.");

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.That(_dash.IsDashing, Is.True, "A dash should start again after the cooldown elapsed.");
        }

        [UnityTest]
        public IEnumerator Dash_RaisesOnDashStartedOnceAndIgnoresSpaceWhileDashing()
        {
            CreateDash(dashDuration: 0.5f, dashCooldown: 0.5f);

            int dashStarts = 0;
            _dash.OnDashStarted += () => dashStarts++;

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;

            Assert.That(_dash.IsDashing, Is.True, "Space should start a dash.");
            Assert.That(dashStarts, Is.EqualTo(1), "OnDashStarted should fire when the dash starts.");

            Release(_keyboard.spaceKey);
            yield return null;
            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;

            Assert.That(dashStarts, Is.EqualTo(1), "OnDashStarted fired more than once for a single dash.");
            Assert.That(_dash.IsDashing, Is.True, "Space during a dash should not restart the dash.");
        }

        [UnityTest]
        public IEnumerator GrayBoxArena_PlayerHasPlayerDash_AndDashesOnSpaceAndW()
        {
            Scene arenaScene = SceneManager.GetSceneByName(ArenaSceneName);
            bool loadedByTest = !arenaScene.IsValid() || !arenaScene.isLoaded;

            if (loadedByTest)
            {
                AsyncOperation loadOperation = SceneManager.LoadSceneAsync(ArenaSceneName, LoadSceneMode.Additive);
                Assert.That(loadOperation, Is.Not.Null,
                    $"Scene '{ArenaSceneName}' could not be loaded. Is it enabled in the build settings?");

                while (!loadOperation.isDone)
                {
                    yield return null;
                }

                arenaScene = SceneManager.GetSceneByName(ArenaSceneName);
            }

            Assert.That(arenaScene.IsValid(), Is.True, $"Scene '{ArenaSceneName}' is not loaded.");

            GameObject player = FindRootObject(arenaScene, "Player");
            Assert.That(player, Is.Not.Null, $"Scene '{ArenaSceneName}' has no 'Player' object.");

            PlayerDash dash = player.GetComponent<PlayerDash>();
            NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();

            Assert.That(dash, Is.Not.Null, "The Player has no PlayerDash component, so Space never dashes.");
            Assert.That(agent, Is.Not.Null, "The Player has no NavMeshAgent component.");
            Assert.That(motor, Is.Not.Null, "The Player has no PlayerMotor component.");

            float navMeshTimeout = Time.time + 1f;
            while (!agent.isOnNavMesh && Time.time < navMeshTimeout)
            {
                yield return null;
            }

            Assert.That(agent.isOnNavMesh, Is.True, "The Player's NavMeshAgent is not on the NavMesh.");

            Vector3 startPosition = player.transform.position;
            float dashDistance = GetField<float>(dash, "dashDistance");

            Press(_keyboard.wKey);
            Press(_keyboard.spaceKey);

            bool sawDash = false;
            bool sawAgentDisabled = false;
            float timeout = Time.time + 2f;

            while (Time.time < timeout)
            {
                if (dash.IsDashing)
                {
                    sawDash = true;
                    sawAgentDisabled |= !agent.enabled;
                }
                else if (sawDash)
                {
                    break;
                }

                yield return null;
            }

            Release(_keyboard.wKey);
            Release(_keyboard.spaceKey);

            Assert.That(sawDash, Is.True, "Space + W did not start a dash on the Player.");
            Assert.That(sawAgentDisabled, Is.True, "The NavMeshAgent was not disabled while dashing.");
            Assert.That(dash.IsDashing, Is.False, "The dash did not finish.");
            Assert.That(agent.enabled, Is.True, "The NavMeshAgent was not re-enabled after the dash.");
            Assert.That(agent.isOnNavMesh, Is.True, "The Player was not put back on the NavMesh after the dash.");

            float travelled = Vector3.Distance(startPosition, player.transform.position);
            Assert.That(travelled, Is.EqualTo(dashDistance).Within(0.25f),
                "The dash did not move the Player the configured distance.");

            if (loadedByTest)
            {
                yield return SceneManager.UnloadSceneAsync(arenaScene);
            }
        }

        /// <summary>
        /// Creates a player object with a <see cref="PlayerDash"/> and a camera looking at the play
        /// field from the default isometric angle, so expected directions are camera-relative.
        /// </summary>
        private void CreateDash(float dashDistance = 5f, float dashDuration = 0.05f, float dashCooldown = 0f)
        {
            GameObject cameraObject = new GameObject("Test Camera");
            _createdObjects.Add(cameraObject);
            _camera = cameraObject.AddComponent<Camera>();
            cameraObject.transform.rotation = Quaternion.Euler(45f, 45f, 0f);

            _playerObject = new GameObject("Test Player");
            _createdObjects.Add(_playerObject);
            _playerObject.transform.position = Vector3.zero;

            _dash = _playerObject.AddComponent<PlayerDash>();
            SetField(_dash, "dashDistance", dashDistance);
            SetField(_dash, "dashDuration", dashDuration);
            SetField(_dash, "dashCooldown", dashCooldown);
            SetField(_dash, "worldCamera", _camera);
        }

        private Vector3 CameraForwardOnGround()
        {
            return Vector3.ProjectOnPlane(_camera.transform.forward, Vector3.up).normalized;
        }

        private Vector3 CameraRightOnGround()
        {
            return Vector3.ProjectOnPlane(_camera.transform.right, Vector3.up).normalized;
        }

        private void AssertDashDisplacement(Vector3 expectedDirection, float expectedDistance = 5f)
        {
            Vector3 displacement = _playerObject.transform.position;

            Assert.That(displacement.magnitude, Is.EqualTo(expectedDistance).Within(0.01f),
                "The dash did not move the expected distance.");
            Assert.That(Vector3.Dot(displacement.normalized, expectedDirection), Is.GreaterThan(DotTolerance),
                "The dash did not move in the expected direction.");
        }

        private static void SetField<T>(object target, string fieldName, T value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' was not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' was not found on {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static GameObject FindRootObject(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }
    }
}