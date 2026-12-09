using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
#if UNITY_EDITOR
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

namespace XRBoxing
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(CharacterController))]
    public sealed class BoxingPlayer : MonoBehaviour
    {
        private readonly InputAction move = new InputAction("Move", InputActionType.Value,
            "<XRController>{RightHand}/primary2DAxis", expectedControlType: "Vector2");
        private readonly InputAction restart = new InputAction("Restart", InputActionType.Button,
            "<XRController>{RightHand}/primaryButton");
        private readonly InputAction leftTracked = new InputAction("Left tracked", InputActionType.Button,
            "<XRController>{LeftHand}/isTracked");
        private readonly InputAction rightTracked = new InputAction("Right tracked", InputActionType.Button,
            "<XRController>{RightHand}/isTracked");

        private struct HandSample
        {
            public Vector3 PreviousLocal;
            public bool Valid;
            public float NextHit;
        }

        private BoxingArena arena;
        private CharacterController body;
        private Transform left;
        private Transform right;
        private HandSample leftSample;
        private HandSample rightSample;
        private float fallSpeed;
#if UNITY_EDITOR
        private XRDeviceSimulator simulator;
        private bool practiceEnabled = true;
        private Transform simulatedRightHand;
        private Vector3 punchStart;
        private Vector3 punchEnd;
        private Vector3 punchPosition;
        private bool punchActive;
        private bool punchReturning;
#endif
        public Transform Head { get; private set; }
        public Vector3 Position => new Vector3(Head.position.x, transform.position.y, Head.position.z);
#if UNITY_EDITOR
        public bool SimulatorActive => simulator && simulator.isActiveAndEnabled;
        public bool PracticeMode => SimulatorActive && practiceEnabled;
#else
        public bool SimulatorActive => false;
        public bool PracticeMode => false;
#endif

        public void Configure(BoxingArena match, Transform head, Transform leftHand, Transform rightHand)
        {
            arena = match;
            Head = head;
            left = leftHand;
            right = rightHand;
            body = GetComponent<CharacterController>();
            body.radius = 0.24f;
            body.height = 1.7f;
            body.stepOffset = 0.2f;
#if UNITY_EDITOR
            simulator = FindObjectOfType<XRDeviceSimulator>(true);
            if (simulator && right)
            {
                simulatedRightHand = new GameObject("Simulated Right Hand").transform;
                int visualCount = right.childCount;
                simulatedRightHand.SetParent(right, false);
                for (int index = 0; index < visualCount; index++)
                    right.GetChild(0).SetParent(simulatedRightHand, false);
            }
#endif
        }

        private void OnEnable()
        {
            move.Enable();
            restart.Enable();
            leftTracked.Enable();
            rightTracked.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            restart.Disable();
            leftTracked.Disable();
            rightTracked.Disable();
            leftSample = default;
            rightSample = default;
#if UNITY_EDITOR
            ResetSimulatedPunch();
#endif
        }

        private void OnDestroy()
        {
            move.Dispose();
            restart.Dispose();
            leftTracked.Dispose();
            rightTracked.Dispose();
        }

        public void ResetPosition(Vector3 position)
        {
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
            leftSample = default;
            rightSample = default;
            fallSpeed = 0;
#if UNITY_EDITOR
            ResetSimulatedPunch();
#endif
        }

        private void Update()
        {
#if UNITY_EDITOR
            bool simulatorWasActive = SimulatorActive;
            UpdateSimulator();
#endif
            if (!arena)
                return;
#if UNITY_EDITOR
            bool togglePractice = SimulatorActive && Keyboard.current?.fKey.wasPressedThisFrame == true;
            if (togglePractice)
                practiceEnabled = !practiceEnabled;
            if (togglePractice || simulatorWasActive != SimulatorActive)
                arena.RefreshHud();
#endif
            if (restart.WasPressedThisFrame()
#if UNITY_EDITOR
                || Keyboard.current?.enterKey.wasPressedThisFrame == true
#endif
                )
                arena.Restart();

            var headLocal = transform.InverseTransformPoint(Head.position);
            body.height = Mathf.Clamp(headLocal.y, 0.65f, 2.25f);
            body.center = new Vector3(headLocal.x, body.height * 0.5f, headLocal.z);
            if (!arena.RoundActive)
                return;

            Vector2 input = move.ReadValue<Vector2>();
#if UNITY_EDITOR
            if (SimulatorActive && Keyboard.current is Keyboard keyboard)
            {
                var keyboardMove = new Vector2(
                    (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0),
                    (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0));
                if (keyboardMove != Vector2.zero)
                    input = keyboardMove.normalized;
            }
#endif
            if (input.sqrMagnitude < 0.18f * 0.18f)
                input = Vector2.zero;
            var planar = Vector3.ProjectOnPlane(Head.forward, Vector3.up);
            var forward = planar.sqrMagnitude > 0.01f ? planar.normalized : transform.forward;
#if UNITY_EDITOR
            if (SimulatorActive && simulatedRightHand && rightTracked.IsPressed()
                && !punchActive && Keyboard.current?.jKey.wasPressedThisFrame == true)
            {
                Vector3 guard = Head.position - Vector3.up * 0.32f
                    + Vector3.Cross(Vector3.up, forward) * 0.12f;
                punchStart = transform.InverseTransformPoint(guard);
                punchEnd = transform.InverseTransformPoint(arena.GetSimulatorPunchEnd(guard, forward));
                punchPosition = punchStart;
                simulatedRightHand.position = guard;
                rightSample.PreviousLocal = punchStart;
                rightSample.Valid = true;
                punchActive = true;
            }
#endif
            var rightward = Vector3.Cross(Vector3.up, forward);
            fallSpeed = body.isGrounded ? -1f : fallSpeed + Physics.gravity.y * Time.deltaTime;
            body.Move(((forward * input.y + rightward * input.x) * 3f + Vector3.up * fallSpeed) * Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!arena || !arena.RoundActive)
            {
#if UNITY_EDITOR
                ResetSimulatedPunch();
#endif
                return;
            }
            SampleHand(left, leftTracked, XRNode.LeftHand, ref leftSample);
#if UNITY_EDITOR
            if (punchActive)
            {
                if (SimulatorActive && rightTracked.IsPressed())
                {
                    AdvanceSimulatedPunch();
                    return;
                }
                ResetSimulatedPunch();
                rightSample.Valid = false;
            }
#endif
            SampleHand(right, rightTracked, XRNode.RightHand, ref rightSample);
        }

        private void SampleHand(Transform hand, InputAction tracking, XRNode node, ref HandSample sample)
        {
            if (!hand || !tracking.IsPressed())
            {
                sample.Valid = false;
                return;
            }

            Vector3 local = transform.InverseTransformPoint(hand.position);
            Vector3 displacement = local - sample.PreviousLocal;
            float minimumSpeed = 1.15f;
#if UNITY_EDITOR
            if (SimulatorActive)
                minimumSpeed = 0.15f;
#endif
            float minimumDistance = minimumSpeed * Time.deltaTime;
            if (sample.Valid && Time.time >= sample.NextHit && Time.deltaTime > 0
                && displacement.sqrMagnitude >= minimumDistance * minimumDistance
                && displacement.sqrMagnitude < 0.45f * 0.45f)
            {
                var strike = arena.ResolvePunch(transform.TransformPoint(sample.PreviousLocal),
                    hand.position);
                if (strike.sqrMagnitude > 0)
                {
                    sample.NextHit = Time.time + 0.24f;
                    var device = InputDevices.GetDeviceAtXRNode(node);
                    if (device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse)
                        device.SendHapticImpulse(0, 0.35f, 0.07f);
                }
            }

            sample.PreviousLocal = local;
            sample.Valid = true;
        }

#if UNITY_EDITOR
        private void AdvanceSimulatedPunch()
        {
            Vector3 target = punchReturning ? punchStart : punchEnd;
            // Keep each extension step inside the same tracking-jump limit as a tracked hand.
            float step = Mathf.Min(0.25f, 6f * Time.deltaTime);
            punchPosition = Vector3.MoveTowards(punchPosition, target, step);
            simulatedRightHand.position = transform.TransformPoint(punchPosition);
            if (!punchReturning)
                SampleHand(simulatedRightHand, rightTracked, XRNode.RightHand, ref rightSample);

            if (punchPosition != target)
                return;
            if (punchReturning)
                ResetSimulatedPunch();
            else
                punchReturning = true;
        }

        private void ResetSimulatedPunch()
        {
            if (punchActive)
                rightSample.Valid = false;
            punchActive = false;
            punchReturning = false;
            if (simulatedRightHand)
                simulatedRightHand.localPosition = Vector3.zero;
        }

        private void UpdateSimulator()
        {
            if (!simulator)
                return;
            bool useSimulator = true;
            foreach (var device in UnityEngine.InputSystem.InputSystem.devices)
            {
                if (device is XRHMD headset && !(device is XRSimulatedHMD) && headset.isTracked.isPressed)
                {
                    useSimulator = false;
                    break;
                }
            }
            if (simulator.gameObject.activeSelf != useSimulator)
                simulator.gameObject.SetActive(useSimulator);
        }
#endif
    }
}
