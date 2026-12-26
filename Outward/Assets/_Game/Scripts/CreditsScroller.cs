using UnityEngine;

public class CreditsScroller : MonoBehaviour
{
    public RectTransform content;
    public float scrollSpeed = 55f;
    public float startOffsetY = -420f;
    public float endOffsetY = 950f;
    public bool loop = false;
    public bool closeOnFinish = true;
    public bool allowEscapeClose = true;

    private Vector2 initialAnchoredPosition;
    private bool hasInitialPosition;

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
        if (content == null) return;

        if (!hasInitialPosition)
        {
            initialAnchoredPosition = content.anchoredPosition;
            hasInitialPosition = true;
        }

        content.anchoredPosition = new Vector2(initialAnchoredPosition.x, startOffsetY);
    }

    void Update()
    {
        if (allowEscapeClose && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (content == null) return;

        Vector2 pos = content.anchoredPosition;
        pos.y += scrollSpeed * Time.unscaledDeltaTime;
        content.anchoredPosition = pos;

        if (pos.y >= endOffsetY)
        {
            if (loop)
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
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }
}
