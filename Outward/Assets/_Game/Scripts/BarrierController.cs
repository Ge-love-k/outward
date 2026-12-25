using UnityEngine;

public class BarrierController : MonoBehaviour
{
    public enum Axis { X, Y, Z }

    public Axis openAxis = Axis.Z;
    public float closedAngle = 0f;
    public float openAngle = 80f;
    public float speed = 3f;
    public bool isOpen = false;

    public AudioSource audioSource;
    public AudioClip toggleClip;

    private Quaternion closedRot;
    private Quaternion openRot;

    void Start()
    {
        Vector3 axisVector = openAxis switch
        {
            Axis.X => Vector3.right,
            Axis.Y => Vector3.up,
            _ => Vector3.forward
        };

        Quaternion baseRot = transform.localRotation;
        closedRot = baseRot * Quaternion.AngleAxis(closedAngle, axisVector);
        openRot = baseRot * Quaternion.AngleAxis(openAngle, axisVector);
    }

    void Update()
    {
        Quaternion target = isOpen ? openRot : closedRot;
        transform.localRotation = Quaternion.Lerp(transform.localRotation, target, Time.deltaTime * speed);
    }

    public void SetOpen(bool open)
    {
        if (isOpen == open) return;
        isOpen = open;
        if (audioSource && toggleClip) audioSource.PlayOneShot(toggleClip);
    }

    public void Toggle() => SetOpen(!isOpen);
}