using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PCControllerInput : MonoBehaviour
{
    public Transform controller;
    public float moveSpeed = 5f;
    public float rotationSpeed = 50f;
    private TriggerDetector triggerDetector;
#if UNITY_EDITOR && ENABLE_VR
    private bool hiddenBySimulator;
#endif

    void Start()
    {
        if (!controller)
        {
            Debug.LogWarning("Right Move Object is not assigned.");
            return;
        }
        triggerDetector = controller.gameObject.GetComponent<TriggerDetector>();
    }

    void Update()
    {
#if UNITY_EDITOR && ENABLE_VR
        if (controller != null)
        {
            if (OculusControllerInput.IsSimulatorActive())
            {
                if (controller.gameObject.activeSelf)
                {
                    controller.gameObject.SetActive(false);
                    hiddenBySimulator = true;
                }
                return;
            }

            if (hiddenBySimulator)
            {
                controller.gameObject.SetActive(true);
                hiddenBySimulator = false;
            }
        }
#endif
        if (controller)
        {
            HandleMovement();

            if (triggerDetector != null)
            {
                if(triggerDetector.TriggerTag == "Interacable")
                {
                    {
                        Rigidbody rb = triggerDetector.TriggerTransform.GetComponent<Rigidbody>();

                        if (Input.GetKey(KeyCode.Mouse0))
                        {
                            // Disable Rigidbody to prevent physics simulation while moving
                            if (rb != null) rb.isKinematic = true;

                            // Move the object to follow the holder's position and rotation
                            triggerDetector.TriggerTransform.transform.position = controller.transform.position;
                            triggerDetector.TriggerTransform.transform.rotation = controller.transform.rotation;
                        }
                        else
                        {
                            // Enable Rigidbody when dropping the object
                            if (rb != null) rb.isKinematic = false;
                        }
                    }
                }
                if (triggerDetector.TriggerTag == "Hitable")
                {
                    Transform main = GetMostParent(triggerDetector.TriggerTransform);
                    DummyUnit dummyUnit = main.GetComponent<DummyUnit>();
                    if (dummyUnit != null)
                    {
                        if(triggerDetector.TriggerTransform.gameObject.name.Contains("Head"))
                        {
                            dummyUnit.HitHead();
                        }
                        if (triggerDetector.TriggerTransform.gameObject.name.Contains("Spine"))
                        {
                            dummyUnit.HitBody();
                        }
                    }
                }
            }
        }
    }

    private void HandleMovement()
    {
        Vector3 direction = Vector3.zero;

        if (Input.GetKey(KeyCode.W)) direction += Vector3.forward; // Move forward
        if (Input.GetKey(KeyCode.S)) direction += Vector3.back;    // Move backward
        if (Input.GetKey(KeyCode.A)) direction += Vector3.left;    // Move left
        if (Input.GetKey(KeyCode.D)) direction += Vector3.right;   // Move right

        if (Input.GetKey(KeyCode.Space)) direction += Vector3.up;    // Move up
        if (Input.GetKey(KeyCode.LeftControl)) direction += Vector3.down; // Move down

        controller.transform.Translate(direction * moveSpeed * Time.deltaTime, Space.World);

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

}
