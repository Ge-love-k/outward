using UnityEngine;

public class WheelSpinner : MonoBehaviour
{
    [SerializeField] private Transform[] wheels;
    [SerializeField] private float wheelRadius = 0.32f;
    [SerializeField] private Vector3 spinAxis = Vector3.right;

    private Vector3 previousPosition;

    private void Start()
    {
        previousPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (wheels == null || wheels.Length == 0 || wheelRadius <= 0f)
        {
            return;
        }

        Vector3 delta = transform.position - previousPosition;
        delta.y = 0f;
        float distance = delta.magnitude;
        float angle = (distance / wheelRadius) * Mathf.Rad2Deg;

        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] != null)
            {
                wheels[i].Rotate(spinAxis, angle, Space.Self);
            }
        }

        previousPosition = transform.position;
    }
}