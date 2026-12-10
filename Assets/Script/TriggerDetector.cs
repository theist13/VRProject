using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TriggerDetector : MonoBehaviour
{
    public string TriggerTag { get; private set; }
    public Transform TriggerTransform { get; private set; }

    private void OnTriggerStay(Collider other)
    {
        TriggerTag = other.tag;
        TriggerTransform = other.transform;
    }

    private void OnTriggerExit(Collider other)
    {
        TriggerTag = "";
        TriggerTransform = null;
    }
}
