using System.Collections;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastDecision.Tests.PlayMode
{
    /// <summary>World, camera and UI-layout checks against the shipped Main scene.</summary>
    public sealed class GameWorldPlayModeTests
    {
        [SetUp]
        public void SetUp() => PlayModeTestSupport.ParkSave();

        [UnityTearDown]
        public IEnumerator TearDown() => PlayModeTestSupport.ShutdownAndRestoreSave();

        [UnityTest]
        public IEnumerator Camera_StaysOnPlayersSideOfAWall()
        {
            yield return PlayModeTestSupport.BootGame();
            GameObject player = PlayModeTestSupport.FindPlayer();

            // North of the office back wall (z = 3.7..4.3). The camera orbits behind the player (towards -z),
            // so without collision handling it ends up on the far side of the wall.
            PlayModeTestSupport.Teleport(player, new Vector3(0f, 0.1f, 5.2f));
            yield return PlayModeTestSupport.WaitSeconds(1.5f);

            var followCamera = Object.FindAnyObjectByType<CinemachineCamera>();
            Assert.IsNotNull(followCamera, "The player rig should contain a Cinemachine camera.");
            Vector3 pivot = followCamera.Target.TrackingTarget.position;
            Vector3 cameraPosition = Camera.main.transform.position;
            bool blocked = Physics.Linecast(pivot, cameraPosition, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore);
            Assert.IsFalse(blocked, $"Camera at {cameraPosition} is behind '{(blocked ? hit.collider.name : "")}' and cannot see the player.");
        }

        [UnityTest]
        public IEnumerator Player_CannotWalkOffTheEdgeOfTheWorld()
        {
            yield return PlayModeTestSupport.BootGame();
            GameObject player = PlayModeTestSupport.FindPlayer();
            var controller = player.GetComponent<CharacterController>();

            Vector3[] outward = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            foreach (Vector3 direction in outward)
            {
                PlayModeTestSupport.Teleport(player, new Vector3(0f, 0.1f, -9f));
                yield return null;
                for (int step = 0; step < 40; step++)
                {
                    controller.Move(direction * 1f + Vector3.down * 0.5f);
                    yield return null;
                }

                Vector3 position = player.transform.position;
                Assert.Greater(position.y, -1f, $"Player fell off the world walking {direction} (ended at {position}).");
            }
        }

        [UnityTest]
        public IEnumerator Canvas_ScalesWithScreenSize()
        {
            yield return PlayModeTestSupport.BootGame();

            foreach (CanvasScaler scaler in Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include))
            {
                Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode, $"Canvas '{scaler.name}' does not scale with screen size.");
                Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution, $"Canvas '{scaler.name}' reference resolution.");
            }
        }

        [UnityTest]
        public IEnumerator Scene_HasNoUnusedOptionButtonTemplate()
        {
            yield return PlayModeTestSupport.BootGame();

            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                Assert.AreNotEqual("OptionButton", t.name, "Leftover inactive OptionButton template should be removed.");
        }
    }
}
