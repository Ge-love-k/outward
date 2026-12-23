using UnityEngine;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    public float maxDistance = 4f;
    public LayerMask interactLayer = ~0;
    public TMP_Text promptUI;
    public CameraLookController cameraLook;

    private Interactable current;

    void Update()
    {
        if (cameraLook != null && !cameraLook.isLocked)
        {
            ClearPrompt();
            return;
        }

        Ray ray = new Ray(transform.position, transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, interactLayer))
        {
            Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
            if (interactable != null)
            {
                current = interactable;
                if (promptUI != null) promptUI.text = "[ЛКМ] " + current.promptText;

                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E))
                {
                    current.Interact();
                }
                return;
            }
        }

        ClearPrompt();
    }

    void ClearPrompt()
    {
        current = null;
        if (promptUI != null) promptUI.text = "";
    }
}