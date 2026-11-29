using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
#if UNITY_EDITOR && ENABLE_VR
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

[DefaultExecutionOrder(100)]
public class OculusControllerInput : MonoBehaviour
{
    public TextMeshProUGUI TriggerButton;
   // public Transform leftMoveObject;
    [SerializeField] private Transform rightMoveObject;
    private Rigidbody grabbedBody;
    public OVRInput.Controller rightControllerType = OVRInput.Controller.RTouch;
    public OVRInput.Controller leftControllerType = OVRInput.Controller.LTouch;
    // Start is called before the first frame update

    public Transform leftController;
   public Transform rightController;
    [SerializeField]private TriggerDetector leftTriggerDetector;
    [SerializeField]private TriggerDetector rightTriggerDetector;

#if UNITY_EDITOR && ENABLE_VR
    private OVRCameraRig cameraRig;

    private void OnEnable()
    {
        cameraRig = rightController != null ? rightController.GetComponentInParent<OVRCameraRig>() : null;
        if (cameraRig != null)
        {
            cameraRig.UpdatedAnchors += ApplySimulatedHeadPose;
        }
    }

    private void OnDisable()
    {
        if (cameraRig != null)
        {
            cameraRig.UpdatedAnchors -= ApplySimulatedHeadPose;
        }
    }

    public static bool IsSimulatorActive()
    {
        if (OVRManager.isHmdPresent)
        {
            return false;
        }

        foreach (InputDevice device in InputSystem.devices)
        {
            if (device is XRSimulatedHMD)
            {
                return true;
            }
        }

        return false;
    }

    private void ApplySimulatedHeadPose(OVRCameraRig rig)
    {
        if (OVRManager.isHmdPresent)
        {
            return;
        }

        foreach (InputDevice device in InputSystem.devices)
        {
            if (device is XRSimulatedHMD head && head.isTracked.isPressed)
            {
                Vector3 position = head.centerEyePosition.ReadValue();
                Quaternion rotation = head.centerEyeRotation.ReadValue();
                rig.centerEyeAnchor.SetLocalPositionAndRotation(position, rotation);
                if (rig.usePerEyeCameras)
                {
                    rig.leftEyeAnchor.SetLocalPositionAndRotation(position, rotation);
                    rig.rightEyeAnchor.SetLocalPositionAndRotation(position, rotation);
                }
                return;
            }
        }
    }

    private bool TryReadSimulatedRightController(out bool pressed, out Vector3 position, out Quaternion rotation)
    {
        pressed = false;
        position = Vector3.zero;
        rotation = Quaternion.identity;
        if (cameraRig == null || cameraRig.trackingSpace == null || !IsSimulatorActive())
        {
            return false;
        }

        bool rightControllerTracked = false;
        foreach (InputDevice device in InputSystem.devices)
        {
            if (!(device is XRSimulatedController controller) || !controller.isTracked.isPressed)
            {
                continue;
            }

            foreach (var usage in controller.usages)
            {
                if (usage == UnityEngine.InputSystem.CommonUsages.RightHand)
                {
                    position = controller.devicePosition.ReadValue();
                    rotation = controller.deviceRotation.ReadValue();
                    Transform tracking = cameraRig.trackingSpace;
                    rightController.SetPositionAndRotation(tracking.TransformPoint(position), tracking.rotation * rotation);
                    pressed = controller.primaryButton.isPressed;
                    rightControllerTracked = true;
                }

                if (usage == UnityEngine.InputSystem.CommonUsages.LeftHand && leftController != null)
                {
                    Transform tracking = cameraRig.trackingSpace;
                    leftController.SetPositionAndRotation(
                        tracking.TransformPoint(controller.devicePosition.ReadValue()),
                        tracking.rotation * controller.deviceRotation.ReadValue());
                }
            }
        }

        return rightControllerTracked;
    }
#endif

    // Update is called once per frame
    void Update()
    {
        bool grabPressed;
        Vector3 position;
        Quaternion rotation;
#if UNITY_EDITOR && ENABLE_VR
        if (!TryReadSimulatedRightController(out grabPressed, out position, out rotation))
#endif
        {
            grabPressed = OVRInput.Get(OVRInput.Button.One, rightControllerType);
            position = OVRInput.GetLocalControllerPosition(rightControllerType);
            rotation = OVRInput.GetLocalControllerRotation(rightControllerType);
        }

        if (grabPressed)
        {
            ShowGrabInput(position, rotation);
        }

        if (!grabPressed && grabbedBody != null)
        {
            grabbedBody.isKinematic = false;
            grabbedBody = null;
        }

        if (rightController)
        {
            if (rightTriggerDetector != null)
            {
                Transform nearbyObject = rightTriggerDetector.TriggerTransform;
                if (grabPressed && nearbyObject != null
                    && rightTriggerDetector.TriggerTag == "Interacable"
                    && (rightMoveObject == null || nearbyObject == rightMoveObject))
                {
                    Rigidbody body = nearbyObject.GetComponent<Rigidbody>();
                    if (grabbedBody != null && grabbedBody != body)
                    {
                        grabbedBody.isKinematic = false;
                    }

                    grabbedBody = body;
                    if (grabbedBody != null)
                    {
                        grabbedBody.isKinematic = true;
                    }

                    nearbyObject.SetPositionAndRotation(
                        rightTriggerDetector.transform.position,
                        rightTriggerDetector.transform.rotation);
                }

                if (rightTriggerDetector.TriggerTag == "Hitable")
                {
                    Transform main = GetMostParent(rightTriggerDetector.TriggerTransform);
                    DummyUnit dummyUnit = main.GetComponent<DummyUnit>();
                    if (dummyUnit != null)
                    {
                        if (rightTriggerDetector.TriggerTransform.gameObject.name.Contains("Head"))
                        {
                            dummyUnit.HitHead();
                        }
                        if (rightTriggerDetector.TriggerTransform.gameObject.name.Contains("Spine"))
                        {
                            dummyUnit.HitBody();
                        }
                    }
                }
            }
        }
    }
    private void ShowGrabInput(Vector3 position, Quaternion rotation)
    {
        if (TriggerButton != null)
        {
            TriggerButton.text = $"A button pressed {position} : {rotation}";
        }
    }

    private Transform GetMostParent(Transform current)
    {
        // Loop until we reach the topmost parent
        while (current.parent != null)
        {
            current = current.parent;
        }
        return current;
    }

    //void OnTriggerStay(Collider other)
    //{
    //    if (other.CompareTag("Interacable"))
    //    {
    //        Rigidbody rb = other.GetComponent<Rigidbody>();

    //        if (OVRInput.Get(OVRInput.Button.One, controllerType))
    //        {
    //            // Disable Rigidbody to prevent physics simulation while moving
    //            if (rb != null) rb.isKinematic = true;

    //            // Move the object to follow the holder's position and rotation

    //            Vector3 controllerPosition = OVRInput.GetLocalControllerPosition(controllerType);
    //            Quaternion controllerRotation = OVRInput.GetLocalControllerRotation(controllerType);

    //            other.transform.position = controllerPosition;
    //            other.transform.rotation = controllerRotation;
    //        }
    //        else
    //        {
    //            // Enable Rigidbody when dropping the object
    //            if (rb != null) rb.isKinematic = false;
    //        }
    //    }
    //}
}
