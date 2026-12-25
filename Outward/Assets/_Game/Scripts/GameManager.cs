using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Ссылки на сцену")]
    public CarController car;
    public DriverController driver;
    public BarrierController barrier;
    public CameraLookController cameraLook;
    [SerializeField] private CarVariant[] carVariants;
    private MaterialPropertyBlock carColorBlock;
    public AudioSource voiceAudioSource;
    public AudioSource phoneAudioSource;

    [Header("Посетители")]
    public VisitorData[] visitors;
    public float delayBetweenCars = 2f;
    public float phoneCallDuration = 6f;

    [Header("Статистика смены")]
    public int correctDecisions;
    public int wrongDecisions;

    [Header("UI панели")]
    public GameObject passPanel;
    public GameObject rulesPanel;
    public GameObject endDemoPanel;

    [Header("Тексты пропуска")]
    public TMP_Text passText;
    public TMP_Text dialogueText;
    public float dialogueDuration = 4f;

    private int currentIndex = -1;
    private bool waitingForDecision = false;
    private bool pendingAllow = false;
    private string currentDialogue = "";
    private VisitorData currentVisitor;
    [System.Serializable]
    public class CarVariant
    {
        public GameObject modelRoot;
        public Renderer bodyRenderer;
        public int bodyMaterialIndex = 0;
    }

    void Start()
    {
        if (passPanel) passPanel.SetActive(false);
        if (rulesPanel) rulesPanel.SetActive(false);
        if (endDemoPanel) endDemoPanel.SetActive(false);
        ClearDialogue();

        car.onArrived += HandleCarArrived;
        car.onExited += HandleCarExited;

        if (driver != null)
        {
            driver.onArrivedAtWindow += HandleDriverArrived;
            driver.onReturnedToCar += HandleDriverReturned;
        }

        Invoke(nameof(SpawnNextVisitor), 1.5f);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape))
        {
            if (passPanel && passPanel.activeSelf || rulesPanel && rulesPanel.activeSelf)
                CloseAllPanels();
        }
    }

    void SpawnNextVisitor()
    {
        currentIndex++;
        if (currentIndex >= visitors.Length)
        {
            ShowEndDemo();
            return;
        }

        currentVisitor = visitors[currentIndex];

        if (currentVisitor.isPhoneCall)
        {
            waitingForDecision = false;
            CloseAllPanels();
            ShowDialogue(currentVisitor.dialogueLine, phoneCallDuration);

            if (phoneAudioSource != null && currentVisitor.phoneCallClip != null)
                phoneAudioSource.PlayOneShot(currentVisitor.phoneCallClip);

            float waitTime = (currentVisitor.phoneCallClip != null)
                ? Mathf.Max(phoneCallDuration, currentVisitor.phoneCallClip.length + 1f)
                : phoneCallDuration;

            Invoke(nameof(SpawnNextVisitor), waitTime);
            return;
        }

        if (passText != null)
            passText.text = currentVisitor.FormatPassText();

        currentDialogue = currentVisitor.dialogueLine;
        ClearDialogue();
        ApplyCarAppearance(currentVisitor);
        car.StartArrival(currentVisitor.fromOppositeSide);
    }

    void HandleCarArrived()
    {
        if (driver != null)
        {
            if (currentVisitor != null)
                driver.SetModel(currentVisitor.driverModelIndex);
            driver.StartApproach(currentVisitor != null && currentVisitor.fromOppositeSide);
        }
        else
        {
            HandleDriverArrived();
        }
    }

    void HandleDriverArrived()
    {
        waitingForDecision = true;
        ShowDialogue(currentDialogue);

        if (voiceAudioSource != null && currentVisitor != null && currentVisitor.voiceClip != null)
            voiceAudioSource.PlayOneShot(currentVisitor.voiceClip);
    }

    void HandleDriverReturned()
    {
        ClearDialogue();

        if (pendingAllow)
            car.StartExit();
        else
            car.StartReverse();
    }

    void HandleCarExited()
    {
        barrier.SetOpen(false);
        Invoke(nameof(SpawnNextVisitor), delayBetweenCars);
    }

    public void ShowDialogue(string text)
    {
        ShowDialogue(text, dialogueDuration);
    }

    public void ShowDialogue(string text, float duration)
    {
        if (dialogueText == null) return;
        CancelInvoke(nameof(ClearDialogue));
        dialogueText.text = text;
        if (!string.IsNullOrEmpty(text) && duration > 0f)
            Invoke(nameof(ClearDialogue), duration);
    }

    public void ClearDialogue()
    {
        CancelInvoke(nameof(ClearDialogue));
        if (dialogueText != null)
            dialogueText.text = "";
    }

    public void OpenPass()
    {
        if (!waitingForDecision || passPanel == null) return;
        passPanel.SetActive(true);
        cameraLook.SetCursorLocked(false);
    }

    public void OpenRules()
    {
        if (rulesPanel == null) return;
        rulesPanel.SetActive(true);
        cameraLook.SetCursorLocked(false);
    }

    public void CloseAllPanels()
    {
        if (passPanel) passPanel.SetActive(false);
        if (rulesPanel) rulesPanel.SetActive(false);
        cameraLook.SetCursorLocked(true);
    }

    public void AllowVisitor()
    {
        if (!waitingForDecision || currentVisitor == null) return;
        waitingForDecision = false;

        if (currentVisitor.isFinalVisitor)
        {
            ShowEndDemo();
            return;
        }

        RegisterDecision(true);
        pendingAllow = true;
        ClearDialogue();
        CloseAllPanels();
        barrier.SetOpen(true);

        if (driver != null)
            driver.StartReturn();
        else
            HandleDriverReturned();
    }

    public void DenyVisitor()
    {
        if (!waitingForDecision || currentVisitor == null) return;
        waitingForDecision = false;

        if (currentVisitor.isFinalVisitor)
        {
            ShowEndDemo();
            return;
        }

        RegisterDecision(false);
        pendingAllow = false;
        CloseAllPanels();

        if (!string.IsNullOrEmpty(currentVisitor.denyReaction))
            ShowDialogue(currentVisitor.denyReaction);
        else
            ClearDialogue();

        if (driver != null)
            driver.StartReturn();
        else
            HandleDriverReturned();
    }

    void RegisterDecision(bool playerAllowed)
    {
        if (currentVisitor == null) return;

        if (playerAllowed == currentVisitor.shouldAllow)
            correctDecisions++;
        else
            wrongDecisions++;
    }

    void ShowEndDemo()
    {
        CancelInvoke(nameof(SpawnNextVisitor));
        ClearDialogue();
        CloseAllPanels();
        if (endDemoPanel) endDemoPanel.SetActive(true);
        cameraLook.SetCursorLocked(false);
    }
    private void ApplyCarAppearance(VisitorData visitor)
    {
        if (carVariants == null || carVariants.Length == 0) return;

        if (carColorBlock == null)
            carColorBlock = new MaterialPropertyBlock();

        int targetIndex = Mathf.Clamp(visitor.carModelIndex, 0, carVariants.Length - 1);

        for (int i = 0; i < carVariants.Length; i++)
        {
            bool isActive = (i == targetIndex);
            if (carVariants[i].modelRoot != null)
                carVariants[i].modelRoot.SetActive(isActive);

            if (isActive && carVariants[i].bodyRenderer != null)
            {
                carColorBlock.Clear();
                carColorBlock.SetColor("_BaseColor", visitor.carColor);
                carColorBlock.SetColor("_Color", visitor.carColor);
                carVariants[i].bodyRenderer.SetPropertyBlock(carColorBlock, carVariants[i].bodyMaterialIndex);
            }
        }
    }
}