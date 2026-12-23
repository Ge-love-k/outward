using UnityEngine;

public class BarrierController : MonoBehaviour
{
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
        Vector3 e = transform.localEulerAngles;
        closedRot = Quaternion.Euler(e.x, e.y, closedAngle);
        openRot = Quaternion.Euler(e.x, e.y, openAngle);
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