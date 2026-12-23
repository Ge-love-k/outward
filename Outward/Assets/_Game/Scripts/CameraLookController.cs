using UnityEngine;

public class CameraLookController : MonoBehaviour
{
    public float sensitivity = 2f;
    public float maxYaw = 70f;
    public float maxPitchUp = 35f;
    public float maxPitchDown = 45f;

    public bool isLocked = true;

    private float baseYaw;
    private float basePitch;
    private float yaw;
    private float pitch;

    void Start()
    {
        Vector3 euler = transform.localEulerAngles;
        baseYaw = euler.y;
        basePitch = euler.x > 180f ? euler.x - 360f : euler.x;
        SetCursorLocked(true);
    }

    void Update()
    {
        if (!isLocked) return;

        yaw += Input.GetAxis("Mouse X") * sensitivity;
        pitch -= Input.GetAxis("Mouse Y") * sensitivity;

        yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);
        pitch = Mathf.Clamp(pitch, -maxPitchUp, maxPitchDown);

        transform.localRotation = Quaternion.Euler(basePitch + pitch, baseYaw + yaw, 0f);
    }

    public void SetCursorLocked(bool locked)
    {
        isLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}