using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

[DefaultExecutionOrder(100)]
public class OpenXRControllerInput : MonoBehaviour
{
    public TextMeshProUGUI TriggerButton;
    [SerializeField] private Transform rightMoveObject;
    [SerializeField] private TriggerDetector rightTriggerDetector;
    [SerializeField] private InputAction rightTracked;
    [SerializeField] private InputAction grab;

    private Rigidbody grabbedBody;
    private bool wasKinematic;

#if UNITY_EDITOR
    private XRDeviceSimulator simulator;

    private void Awake()
    {
        simulator = FindObjectOfType<XRDeviceSimulator>();
    }

    private void UpdateSimulator()
    {
        if (!simulator)
        {
            return;
        }

        bool useSimulator = true;
        foreach (var device in InputSystem.devices)
        {
            if (device is XRHMD headset && !(device is XRSimulatedHMD) && headset.isTracked.isPressed)
            {
                useSimulator = false;
                break;
            }
        }

        if (simulator.gameObject.activeSelf != useSimulator)
        {
            simulator.gameObject.SetActive(useSimulator);
        }
    }
#endif

    private void OnEnable()
    {
        rightTracked?.Enable();
        grab?.Enable();
    }

    private void OnDisable()
    {
        rightTracked?.Disable();
        grab?.Disable();
        Release();
    }

    private void Update()
    {
#if UNITY_EDITOR
        UpdateSimulator();
#endif
        if (rightTriggerDetector == null || rightTracked?.IsPressed() != true)
        {
            Release();
            return;
        }

        Transform controller = rightTriggerDetector.transform;
        Transform nearbyObject = rightTriggerDetector.TriggerTransform;
        if (grab?.IsPressed() == true)
        {
            if (TriggerButton != null)
            {
                TriggerButton.text = $"A button pressed {controller.localPosition} : {controller.localRotation}";
            }

            if (grabbedBody == null && nearbyObject != null && nearbyObject.CompareTag("Interacable")
                && (rightMoveObject == null || nearbyObject == rightMoveObject)
                && nearbyObject.TryGetComponent(out Rigidbody body))
            {
                grabbedBody = body;
                wasKinematic = body.isKinematic;
                body.isKinematic = true;
            }

            if (grabbedBody != null)
            {
                grabbedBody.transform.SetPositionAndRotation(controller.position, controller.rotation);
            }
        }
        else
        {
            Release();
        }

        if (nearbyObject != null && nearbyObject.CompareTag("Hitable")
            && nearbyObject.root.TryGetComponent(out DummyUnit dummy))
        {
            if (nearbyObject.name.Contains("Head"))
            {
                dummy.HitHead();
            }
            if (nearbyObject.name.Contains("Spine"))
            {
                dummy.HitBody();
            }
        }
    }

    private void Release()
    {
        if (grabbedBody != null)
        {
            grabbedBody.isKinematic = wasKinematic;
            grabbedBody = null;
        }
    }
}
