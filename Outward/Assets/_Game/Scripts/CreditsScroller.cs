using UnityEngine;
using UnityEngine.Events;

public class CreditsScroller : MonoBehaviour
{
    public RectTransform content;
    public float scrollSpeed = 55f;
    public float startOffsetY = -420f;
    public float endOffsetY = 950f;
    public bool loop = false;
    public bool closeOnFinish = true;
    public bool allowEscapeClose = true;

    public GameObject easterEggObject;
    public GameObject easterEggRig;
    public Transform easterEggSpinTransform;
    public Vector3 easterEggSpinSpeed = new Vector3(0f, 90f, 0f);
    public float easterEggDuration = 0f;
    public bool hideContentDuringEasterEgg = true;

    public UnityEvent onClosed;

    private Vector2 initialAnchoredPosition;
    private bool hasInitialPosition;
    private bool showingEasterEgg;
    private float easterEggTimer;
    private System.Action onClosedCallback;

    void Awake()
    {
        if (content != null)
        {
            initialAnchoredPosition = content.anchoredPosition;
            hasInitialPosition = true;
        }
    }

    void OnEnable()
    {
        showingEasterEgg = false;
        easterEggTimer = 0f;

        if (easterEggObject != null)
            easterEggObject.SetActive(false);

        if (easterEggRig != null)
            easterEggRig.SetActive(false);

        if (content == null) return;

        if (!hasInitialPosition)
        {
            initialAnchoredPosition = content.anchoredPosition;
            hasInitialPosition = true;
        }

        content.gameObject.SetActive(true);
        content.anchoredPosition = new Vector2(initialAnchoredPosition.x, startOffsetY);
    }

    void OnDisable()
    {
        if (easterEggObject != null)
            easterEggObject.SetActive(false);

        if (easterEggRig != null)
            easterEggRig.SetActive(false);
    }

    void Update()
    {
        if (allowEscapeClose && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (showingEasterEgg)
        {
            Transform spinTarget = easterEggSpinTransform != null
                ? easterEggSpinTransform
                : (easterEggObject != null ? easterEggObject.transform : null);

            if (spinTarget != null)
                spinTarget.Rotate(easterEggSpinSpeed * Time.unscaledDeltaTime, Space.Self);

            if (easterEggDuration > 0f)
            {
                easterEggTimer += Time.unscaledDeltaTime;
                if (easterEggTimer >= easterEggDuration)
                    Close();
            }

            return;
        }

        if (content == null) return;

        Vector2 pos = content.anchoredPosition;
        pos.y += scrollSpeed * Time.unscaledDeltaTime;
        content.anchoredPosition = pos;

        if (pos.y >= endOffsetY)
        {
            if (easterEggObject != null)
            {
                showingEasterEgg = true;
                easterEggTimer = 0f;
                if (hideContentDuringEasterEgg)
                    content.gameObject.SetActive(false);
                if (easterEggRig != null)
                    easterEggRig.SetActive(true);
                easterEggObject.SetActive(true);
            }
            else if (loop)
            {
                pos.y = startOffsetY;
                content.anchoredPosition = pos;
            }
            else if (closeOnFinish)
            {
                Close();
            }
        }
    }

    public void Open()
    {
        onClosedCallback = null;
        gameObject.SetActive(true);
    }

    public void Open(System.Action closedCallback)
    {
        onClosedCallback = closedCallback;
        gameObject.SetActive(true);
    }

    public void Close()
    {
        if (easterEggObject != null)
            easterEggObject.SetActive(false);

        if (easterEggRig != null)
            easterEggRig.SetActive(false);

        System.Action callback = onClosedCallback;
        onClosedCallback = null;

        gameObject.SetActive(false);
        onClosed?.Invoke();
        callback?.Invoke();
    }
}
