using System.Collections;
using LastDecision.Controls;
using LastDecision.Core;
using LastDecision.Gameplay;
using LastDecision.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastDecision.Tests.PlayMode
{
    /// <summary>
    /// Drives the shipped Boot and Main scenes with simulated keyboard, mouse and touchscreen devices:
    /// movement, sprint, camera look, the touch HUD, multi-touch, interaction and input locking.
    /// </summary>
    public sealed class PlayerControlsPlayModeTests : InputTestFixture
    {
        // Open floor south-west of the office: no walls or props within several metres.
        private static readonly Vector3 OpenGround = new(-4f, 0.1f, -8f);
        // In front of the desk, within reach of the Envelope (the first event of a new game).
        private static readonly Vector3 NextToEnvelope = new(0f, 0.1f, -1.5f);

        private Keyboard keyboard;
        private Mouse mouse;

        public override void Setup()
        {
            // On-screen controls own a virtual Gamepad. Release it in the input system that created it,
            // before the fixture swaps in its isolated test input system (and again before it swaps back).
            DisableOnScreenControls();
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Touchscreen>();
            PlayModeTestSupport.ParkSave();
        }

        public override void TearDown()
        {
            // The fixture's TearDown restores the real input system, and it runs before [UnityTearDown].
            // Release everything bound to the test devices first: the on-screen controls' virtual Gamepad
            // and the gameplay action map.
            DisableOnScreenControls();
            GameRoot.Instance?.Input?.Dispose();
            base.TearDown();
        }

        [UnityTearDown]
        public IEnumerator ShutDownGame() => PlayModeTestSupport.ShutdownAndRestoreSave();

        private static void DisableOnScreenControls()
        {
            foreach (OnScreenControl control in Object.FindObjectsByType<OnScreenControl>(FindObjectsInactive.Exclude))
                control.enabled = false;
        }

        [UnityTest]
        public IEnumerator Keyboard_MovesPlayerTowardsCameraForward_AndShiftRunsFaster()
        {
            GameObject player = null;
            yield return StartAt(OpenGround, p => player = p);
            Vector3 cameraForward = FlatCameraForward();

            Vector3 start = player.transform.position;
            Press(keyboard.wKey);
            yield return PlayModeTestSupport.WaitSeconds(0.8f);
            Release(keyboard.wKey);
            Vector3 walked = player.transform.position - start;

            Assert.Greater(Vector3.Dot(walked, cameraForward), 1.5f, $"W should walk away from the camera (moved {walked}).");
            Assert.Less(Vector3.ProjectOnPlane(walked, cameraForward).magnitude, 0.3f, $"W should not drift sideways (moved {walked}).");
            Assert.Greater(Vector3.Dot(player.transform.forward, cameraForward), 0.9f, "The player should turn to face the walking direction.");

            yield return PlayModeTestSupport.WaitSeconds(0.3f);
            PlayModeTestSupport.Teleport(player, OpenGround);
            yield return null;
            start = player.transform.position;
            Press(keyboard.leftShiftKey);
            Press(keyboard.wKey);
            yield return PlayModeTestSupport.WaitSeconds(0.8f);
            Release(keyboard.wKey);
            Release(keyboard.leftShiftKey);
            Vector3 ran = player.transform.position - start;

            Assert.Greater(ran.magnitude, walked.magnitude * 1.4f, $"Running ({ran.magnitude:F2} m) should cover clearly more ground than walking ({walked.magnitude:F2} m).");
        }

        [UnityTest]
        public IEnumerator Player_StopsWhenInputIsReleased_AndStaysOnTheGround()
        {
            GameObject player = null;
            yield return StartAt(OpenGround, p => player = p);

            Press(keyboard.dKey);
            yield return PlayModeTestSupport.WaitSeconds(0.5f);
            Release(keyboard.dKey);
            yield return PlayModeTestSupport.WaitSeconds(0.3f);

            Vector3 stopped = player.transform.position;
            yield return PlayModeTestSupport.WaitSeconds(0.5f);
            Assert.Less((player.transform.position - stopped).magnitude, 0.01f, "The player should come to rest after the key is released.");
            Assert.IsTrue(player.GetComponent<CharacterController>().isGrounded, "The player should be standing on the ground.");
        }

        [UnityTest]
        public IEnumerator MouseLook_RotatesCameraOnlyWhileRightButtonHeld()
        {
            yield return StartAt(OpenGround, _ => { });
            CinemachineOrbitalFollow orbit = Object.FindAnyObjectByType<CinemachineOrbitalFollow>();
            float yaw = orbit.HorizontalAxis.Value;

            yield return DragMouse(new Vector2(60f, 0f), frames: 10);
            Assert.AreEqual(yaw, orbit.HorizontalAxis.Value, 0.001f, "Mouse movement without the right button must not turn the camera.");

            Press(mouse.rightButton);
            yield return DragMouse(new Vector2(60f, 0f), frames: 10);
            Release(mouse.rightButton);
            Assert.Greater(orbit.HorizontalAxis.Value, yaw + 5f, "Dragging right with the right button should orbit the camera right.");

            float pitch = orbit.VerticalAxis.Value;
            Press(mouse.rightButton);
            yield return DragMouse(new Vector2(0f, -2000f), frames: 10);
            Release(mouse.rightButton);
            Assert.Greater(orbit.VerticalAxis.Value, pitch, "Dragging down should raise the camera.");
            Assert.LessOrEqual(orbit.VerticalAxis.Value, orbit.VerticalAxis.Range.y + 0.001f, "Pitch must stay within its range.");
        }

        [UnityTest]
        public IEnumerator TouchStick_MovesPlayer_AndReleasingStops()
        {
            GameObject player = null;
            yield return StartAt(OpenGround, p => player = p);
            Vector3 cameraForward = FlatCameraForward();
            OnScreenStick stick = Object.FindAnyObjectByType<OnScreenStick>();
            Vector2 stickCenter = ScreenCenterOf((RectTransform)stick.transform);
            float fullTilt = stick.movementRange * stick.GetComponentInParent<Canvas>().scaleFactor * 1.5f;

            Vector3 start = player.transform.position;
            yield return Touch(1, stickCenter, stickCenter + Vector2.up * fullTilt);
            yield return PlayModeTestSupport.WaitSeconds(0.8f);
            Vector3 moved = player.transform.position - start;
            Assert.Greater(Vector3.Dot(moved, cameraForward), 1.5f, $"Pushing the stick up should walk forward (moved {moved}).");

            EndTouch(1, stickCenter + Vector2.up * fullTilt);
            yield return PlayModeTestSupport.WaitSeconds(0.3f);
            Vector3 stopped = player.transform.position;
            yield return PlayModeTestSupport.WaitSeconds(0.3f);
            Assert.Less((player.transform.position - stopped).magnitude, 0.01f, "Lifting the finger should stop the player.");
        }

        [UnityTest]
        public IEnumerator TouchLookZone_DragRotatesCamera()
        {
            yield return StartAt(OpenGround, _ => { });
            CinemachineOrbitalFollow orbit = Object.FindAnyObjectByType<CinemachineOrbitalFollow>();
            float yaw = orbit.HorizontalAxis.Value;
            Vector2 start = new(Screen.width * 0.7f, Screen.height * 0.5f);

            yield return Touch(2, start, start + new Vector2(Screen.width * 0.2f, 0f));
            EndTouch(2, start + new Vector2(Screen.width * 0.2f, 0f));
            yield return null;

            Assert.Greater(orbit.HorizontalAxis.Value, yaw + 5f, "Dragging a finger right on the look zone should orbit the camera.");
        }

        [UnityTest]
        public IEnumerator MultiTouch_MoveAndLookAtTheSameTime()
        {
            GameObject player = null;
            yield return StartAt(OpenGround, p => player = p);
            CinemachineOrbitalFollow orbit = Object.FindAnyObjectByType<CinemachineOrbitalFollow>();
            OnScreenStick stick = Object.FindAnyObjectByType<OnScreenStick>();
            Vector2 stickCenter = ScreenCenterOf((RectTransform)stick.transform);
            Vector2 stickTarget = stickCenter + Vector2.up * stick.movementRange * stick.GetComponentInParent<Canvas>().scaleFactor * 1.5f;
            Vector2 lookStart = new(Screen.width * 0.7f, Screen.height * 0.5f);
            Vector2 lookEnd = lookStart + new Vector2(Screen.width * 0.15f, 0f);

            Vector3 start = player.transform.position;
            float yaw = orbit.HorizontalAxis.Value;

            BeginTouch(1, stickCenter);
            yield return null;
            BeginTouch(2, lookStart);
            yield return null;
            for (int i = 1; i <= 10; i++)
            {
                MoveTouch(1, Vector2.Lerp(stickCenter, stickTarget, i / 10f));
                MoveTouch(2, Vector2.Lerp(lookStart, lookEnd, i / 10f));
                yield return null;
            }

            yield return PlayModeTestSupport.WaitSeconds(0.6f);
            EndTouch(2, lookEnd);
            EndTouch(1, stickTarget);
            yield return null;

            Assert.Greater((player.transform.position - start).magnitude, 1f, "The stick finger should move the player while another finger looks around.");
            Assert.Greater(orbit.HorizontalAxis.Value, yaw + 5f, "The look finger should turn the camera while another finger holds the stick.");
        }

        [UnityTest]
        public IEnumerator InteractButton_OpensDecision_AndHidesTouchControls()
        {
            yield return StartAt(NextToEnvelope, _ => { });
            GameplayHud hud = Object.FindAnyObjectByType<GameplayHud>();
            OnScreenButton button = Object.FindAnyObjectByType<OnScreenButton>();
            Assert.IsTrue(button.gameObject.activeInHierarchy, "The interact button should be visible during gameplay.");

            Vector2 center = ScreenCenterOf((RectTransform)button.transform);
            BeginTouch(3, center);
            yield return null;
            yield return null;
            EndTouch(3, center);
            yield return null;

            Assert.AreEqual(GameState.Interacting, GameRoot.Instance.State.Current, "Tapping USE next to the envelope should open its decision.");
            Assert.IsFalse(button.gameObject.activeInHierarchy, "Touch controls should hide while a decision is open.");
            Assert.IsTrue(hud.isActiveAndEnabled);

            yield return ChooseFirstOption();
            Assert.AreEqual(GameState.Playing, GameRoot.Instance.State.Current);
            Assert.IsTrue(button.gameObject.activeInHierarchy, "Touch controls should come back after the decision.");
        }

        [UnityTest]
        public IEnumerator KeyboardInteract_OpensDecision_AndBlocksMovementUntilChosen()
        {
            GameObject player = null;
            yield return StartAt(NextToEnvelope, p => player = p);

            PressAndRelease(keyboard.eKey);
            yield return null;
            Assert.AreEqual(GameState.Interacting, GameRoot.Instance.State.Current, "E next to the envelope should open its decision.");
            Assert.IsFalse(GameRoot.Instance.Input.IsGameplayEnabled, "Gameplay input must be off while a decision is open.");

            CinemachineOrbitalFollow orbit = Object.FindAnyObjectByType<CinemachineOrbitalFollow>();
            float yaw = orbit.HorizontalAxis.Value;
            Vector3 position = player.transform.position;
            Press(keyboard.sKey);
            Press(mouse.rightButton);
            yield return DragMouse(new Vector2(80f, 0f), frames: 15);
            Release(mouse.rightButton);
            Release(keyboard.sKey);

            Assert.Less(Vector3.ProjectOnPlane(player.transform.position - position, Vector3.up).magnitude, 0.01f, "The player must not move while a decision is open.");
            Assert.AreEqual(yaw, orbit.HorizontalAxis.Value, 0.001f, "The camera must not turn while a decision is open.");

            PressAndRelease(keyboard.eKey);
            yield return null;
            Assert.AreEqual(GameState.Interacting, GameRoot.Instance.State.Current, "A second E press must not start another interaction.");

            yield return ChooseFirstOption();
            Assert.AreEqual(GameState.Playing, GameRoot.Instance.State.Current);
            Assert.IsTrue(GameRoot.Instance.Input.IsGameplayEnabled, "Gameplay input should be back on after choosing.");
        }

        [UnityTest]
        public IEnumerator Interact_OutOfRange_DoesNothing()
        {
            yield return StartAt(OpenGround, _ => { });
            PressAndRelease(keyboard.eKey);
            yield return null;
            Assert.AreEqual(GameState.Playing, GameRoot.Instance.State.Current, "Nothing is in reach, so E must not open a decision.");
        }

        private static IEnumerator StartAt(Vector3 position, System.Action<GameObject> onReady)
        {
            yield return PlayModeTestSupport.BootGame();
            GameRoot.Instance.ResetGame();
            GameObject player = PlayModeTestSupport.FindPlayer();
            PlayModeTestSupport.Teleport(player, position);
            // Let the camera settle behind the player at its new position.
            yield return PlayModeTestSupport.WaitSeconds(0.6f);
            onReady(player);
        }

        private IEnumerator DragMouse(Vector2 deltaPerFrame, int frames)
        {
            Vector2 position = new(Screen.width * 0.5f, Screen.height * 0.5f);
            for (int i = 0; i < frames; i++)
            {
                position += deltaPerFrame;
                // Queued, like real input: processed at the start of the next frame, before gameplay reads it.
                Move(mouse.position, position, deltaPerFrame, queueEventOnly: true);
                yield return null;
            }
        }

        private IEnumerator Touch(int touchId, Vector2 from, Vector2 to)
        {
            BeginTouch(touchId, from);
            yield return null;
            for (int i = 1; i <= 10; i++)
            {
                MoveTouch(touchId, Vector2.Lerp(from, to, i / 10f));
                yield return null;
            }
        }

        private static IEnumerator ChooseFirstOption()
        {
            yield return null;
            var ui = Object.FindAnyObjectByType<DecisionUI>();
            Button[] buttons = ui.GetComponentsInChildren<Button>(false);
            Assert.IsNotEmpty(buttons, "The decision panel should show option buttons.");
            buttons[0].onClick.Invoke();
            yield return null;
        }

        private static Vector3 FlatCameraForward() => Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;

        private static Vector2 ScreenCenterOf(RectTransform rect) =>
            RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    }
}
