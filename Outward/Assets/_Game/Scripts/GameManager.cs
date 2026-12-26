using System.Collections;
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
    public int maxWrongDecisions = 3;
    public float penaltyCallDelay = 1.5f;
    public float penaltyCallDuration = 6f;
    public float postDecisionCallDelay = 3f;
    public AudioClip penaltyPhoneClip;

    [Header("UI панели")]
    public GameObject passPanel;
    public GameObject rulesPanel;
    public GameObject endDemoPanel;
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;

    [Header("Тексты пропуска")]
    public TMP_Text passText;
    public TMP_Text dialogueText;
    public float dialogueDuration = 4f;

    private int currentIndex = -1;
    private bool waitingForDecision = false;
    private bool pendingAllow = false;
    private bool pendingPenalty = false;
    private bool lastDecisionWasAllow = false;
    private string lastViolationReason = "";
    private string currentDialogue = "";
    private VisitorData currentVisitor;
    private VisitorData lastResolvedVisitor;
    private Coroutine postExitCoroutine;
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
        if (gameOverPanel) gameOverPanel.SetActive(false);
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
            float waitTime = PlayPhoneCall(currentVisitor.dialogueLine, currentVisitor.phoneCallClip, phoneCallDuration);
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
        if (postExitCoroutine != null)
            StopCoroutine(postExitCoroutine);
        postExitCoroutine = StartCoroutine(PostExitRoutine());
    }

    IEnumerator PostExitRoutine()
    {
        if (pendingPenalty)
        {
            pendingPenalty = false;

            if (wrongDecisions >= maxWrongDecisions)
            {
                yield return new WaitForSeconds(penaltyCallDelay);
                ShowFiredEnding();
                yield break;
            }

            yield return new WaitForSeconds(penaltyCallDelay);
            string penaltyText = $"КПП-04, штаб. Зафиксировано нарушение: {lastViolationReason} Выговор {wrongDecisions}/{maxWrongDecisions}.";
            float penaltyWait = PlayPhoneCall(penaltyText, penaltyPhoneClip, penaltyCallDuration);
            yield return new WaitForSeconds(penaltyWait);
        }

        if (lastResolvedVisitor != null && lastResolvedVisitor.hasPostDecisionCall)
        {
            string line = lastDecisionWasAllow ? lastResolvedVisitor.allowCallLine : lastResolvedVisitor.denyCallLine;
            AudioClip clip = lastDecisionWasAllow ? lastResolvedVisitor.allowCallClip : lastResolvedVisitor.denyCallClip;
            if (!string.IsNullOrEmpty(line) || clip != null)
            {
                yield return new WaitForSeconds(postDecisionCallDelay);
                float callWait = PlayPhoneCall(line, clip, lastResolvedVisitor.postDecisionCallDuration);
                yield return new WaitForSeconds(callWait);
            }
        }

        lastResolvedVisitor = null;
        postExitCoroutine = null;
        yield return new WaitForSeconds(delayBetweenCars);
        SpawnNextVisitor();
    }

    float PlayPhoneCall(string line, AudioClip clip, float defaultDuration)
    {
        float waitTime = clip != null
            ? Mathf.Max(defaultDuration, clip.length + 1f)
            : defaultDuration;

        ShowDialogue(line, waitTime);

        if (phoneAudioSource != null && clip != null)
            phoneAudioSource.PlayOneShot(clip);

        return waitTime;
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

        lastResolvedVisitor = currentVisitor;
        lastDecisionWasAllow = playerAllowed;

        if (playerAllowed == currentVisitor.shouldAllow)
        {
            correctDecisions++;
            pendingPenalty = false;
        }
        else
        {
            wrongDecisions++;
            pendingPenalty = true;
            lastViolationReason = string.IsNullOrEmpty(currentVisitor.violationReason)
                ? "Неверное решение на КПП."
                : currentVisitor.violationReason;
        }
    }

    void ShowFiredEnding()
    {
        CancelInvoke(nameof(SpawnNextVisitor));
        if (postExitCoroutine != null)
        {
            StopCoroutine(postExitCoroutine);
            postExitCoroutine = null;
        }

        CloseAllPanels();

        string message = $"ВЫ ОТСТРАНЕНЫ ЗА ХАЛАТНОСТЬ\nОшибок: {wrongDecisions}/{maxWrongDecisions}\nПоследнее нарушение: {lastViolationReason}";

        if (gameOverText != null)
            gameOverText.text = message;

        if (gameOverPanel != null)
        {
            ClearDialogue();
            gameOverPanel.SetActive(true);
        }
        else
        {
            ShowDialogue(message, 0f);
            if (endDemoPanel) endDemoPanel.SetActive(true);
        }

        cameraLook.SetCursorLocked(false);
    }

    void ShowEndDemo()
    {
        CancelInvoke(nameof(SpawnNextVisitor));
        if (postExitCoroutine != null)
        {
            StopCoroutine(postExitCoroutine);
            postExitCoroutine = null;
        }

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