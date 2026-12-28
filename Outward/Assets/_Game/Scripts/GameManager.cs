using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    public AudioSource sfxAudioSource;

    [Header("Звуки интерфейса и диалогов")]
    public AudioClip defaultVoiceBlipClip;
    public float typewriterCharsPerSecond = 28f;
    public int blipEveryNChars = 2;
    public float blipVolume = 0.6f;
    public float blipPitchVariance = 0.06f;
    public AudioClip paperOpenClip;
    public AudioClip paperCloseClip;
    public float paperVolume = 0.8f;
    public float finalReactionHoldSeconds = 2.5f;

    [Header("Посетители")]
    public VisitorData[] visitors;
    public float delayBetweenCars = 2f;
    public float phoneCallDuration = 6f;
    public bool startAutomatically = true;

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
    public GameObject pausePanel;
    public TMP_Text gameOverText;
    public CreditsScroller creditsScroller;
    public float endDemoDurationBeforeCredits = 2.5f;

    [Header("Тексты пропуска")]
    public TMP_Text passText;
    public TMP_Text dialogueText;
    public float dialogueDuration = 4f;

    private int currentIndex = -1;
    private bool shiftStarted = false;
    private bool shiftEnded = false;
    private bool isPaused = false;
    private bool waitingForDecision = false;
    private bool pendingAllow = false;
    private bool pendingPenalty = false;
    private bool lastDecisionWasAllow = false;
    private string lastViolationReason = "";
    private string currentDialogue = "";
    private VisitorData currentVisitor;
    private VisitorData lastResolvedVisitor;
    private Coroutine postExitCoroutine;
    private Coroutine typewriterCoroutine;
    private Coroutine finalEndingCoroutine;
    private Coroutine delayedDialogueCoroutine;
    private Coroutine endDemoCreditsCoroutine;
    [System.Serializable]
    public class CarVariant
    {
        public GameObject modelRoot;
        public Renderer bodyRenderer;
        public int bodyMaterialIndex = 0;
    }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;
        shiftEnded = false;

        if (passPanel) passPanel.SetActive(false);
        if (rulesPanel) rulesPanel.SetActive(false);
        if (endDemoPanel) endDemoPanel.SetActive(false);
        if (gameOverPanel) gameOverPanel.SetActive(false);
        if (pausePanel) pausePanel.SetActive(false);
        ClearDialogue();

        car.onArrived += HandleCarArrived;
        car.onExited += HandleCarExited;

        if (driver != null)
        {
            driver.onArrivedAtWindow += HandleDriverArrived;
            driver.onReturnedToCar += HandleDriverReturned;
        }

        if (startAutomatically)
            StartShift();
    }

    public void StartShift()
    {
        if (shiftStarted) return;
        shiftStarted = true;
        shiftEnded = false;
        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        currentIndex = -1;
        correctDecisions = 0;
        wrongDecisions = 0;
        pendingPenalty = false;
        waitingForDecision = false;
        lastResolvedVisitor = null;
        if (pausePanel) pausePanel.SetActive(false);
        ClearDialogue();
        CloseAllPanels();
        Invoke(nameof(SpawnNextVisitor), 1.5f);
    }

    public void RestartShift()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        if (isPaused)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }

    public void TogglePause()
    {
        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (!shiftStarted || shiftEnded || isPaused || pausePanel == null) return;
        if (creditsScroller != null && creditsScroller.gameObject.activeInHierarchy) return;

        isPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        pausePanel.SetActive(true);

        if (cameraLook != null)
        {
            cameraLook.enabled = false;
            cameraLook.SetCursorLocked(false);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (cameraLook != null)
        {
            cameraLook.enabled = true;
            cameraLook.SetCursorLocked(true);
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        if (isPaused)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                ResumeGame();
            return;
        }

        bool anySubPanelOpen = (passPanel && passPanel.activeSelf) || (rulesPanel && rulesPanel.activeSelf);

        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape))
        {
            if (anySubPanelOpen)
            {
                CloseAllPanels();
                return;
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape) && shiftStarted && !shiftEnded)
            PauseGame();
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
        car.SetHeadlights(currentVisitor.headlightsOn);
        car.StartArrival(currentVisitor.fromOppositeSide);
    }

    void HandleCarArrived()
    {
        if (!shiftStarted) return;

        if (driver != null)
        {
            if (currentVisitor != null)
            {
                driver.SetModel(currentVisitor.driverModelIndex);
                driver.StartApproach(currentVisitor.fromOppositeSide, currentVisitor.approachSpeedOverride, currentVisitor.runOnApproach);
            }
            else
            {
                driver.StartApproach(false, 0f, false);
            }
        }
        else
        {
            HandleDriverArrived();
        }
    }

    void HandleDriverArrived()
    {
        if (!shiftStarted) return;

        if (delayedDialogueCoroutine != null)
        {
            StopCoroutine(delayedDialogueCoroutine);
            delayedDialogueCoroutine = null;
        }

        bool hasSting = currentVisitor != null && currentVisitor.arrivalStingClip != null;
        if (hasSting)
            PlaySfx(currentVisitor.arrivalStingClip, currentVisitor.arrivalStingVolume);

        float delay = currentVisitor != null ? currentVisitor.dialogueDelayAfterSting : 0f;
        if (hasSting && delay > 0f)
        {
            waitingForDecision = false;
            delayedDialogueCoroutine = StartCoroutine(DelayedArrivalDialogueRoutine(delay));
            return;
        }

        StartVisitorDialogue();
    }

    IEnumerator DelayedArrivalDialogueRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        delayedDialogueCoroutine = null;
        StartVisitorDialogue();
    }

    void StartVisitorDialogue()
    {
        waitingForDecision = true;
        bool hasFullVoice = currentVisitor != null && currentVisitor.voiceClip != null;
        ShowDialogue(currentDialogue, dialogueDuration, !hasFullVoice, currentVisitor);

        if (voiceAudioSource != null && hasFullVoice)
        {
            voiceAudioSource.pitch = 1f;
            voiceAudioSource.PlayOneShot(currentVisitor.voiceClip);
        }
    }

    void HandleDriverReturned()
    {
        if (!shiftStarted) return;

        ClearDialogue();

        if (pendingAllow)
            car.StartExit();
        else
            car.StartReverse();
    }

    void HandleCarExited()
    {
        if (!shiftStarted) return;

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
            string penaltyText = $"Э, хорош косячить. {lastViolationReason} Ошибок: {wrongDecisions}/{maxWrongDecisions}.";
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

        ShowDialogue(line, waitTime, false, null);

        if (phoneAudioSource != null && clip != null)
            phoneAudioSource.PlayOneShot(clip);

        return waitTime;
    }

    public void ShowDialogue(string text)
    {
        ShowDialogue(text, dialogueDuration, false, null);
    }

    public void ShowDialogue(string text, float duration)
    {
        ShowDialogue(text, duration, false, null);
    }

    public void ShowDialogue(string text, float duration, bool useTypewriter, VisitorData speaker)
    {
        if (dialogueText == null) return;

        StopTypewriter();
        CancelInvoke(nameof(ClearDialogue));

        if (string.IsNullOrEmpty(text))
        {
            dialogueText.text = "";
            dialogueText.maxVisibleCharacters = int.MaxValue;
            return;
        }

        if (useTypewriter && typewriterCharsPerSecond > 0f)
        {
            typewriterCoroutine = StartCoroutine(TypewriterRoutine(text, duration, speaker));
            return;
        }

        dialogueText.text = text;
        dialogueText.maxVisibleCharacters = int.MaxValue;
        if (duration > 0f)
            Invoke(nameof(ClearDialogue), duration);
    }

    IEnumerator TypewriterRoutine(string text, float holdDuration, VisitorData speaker)
    {
        dialogueText.text = text;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();

        int totalChars = dialogueText.textInfo.characterCount;
        if (totalChars <= 0)
            totalChars = text.Length;

        float delay = 1f / Mathf.Max(1f, typewriterCharsPerSecond);
        int visible = 0;
        int blipCounter = 0;

        AudioClip blipClip = (speaker != null && speaker.voiceBlipClip != null)
            ? speaker.voiceBlipClip
            : defaultVoiceBlipClip;
        float basePitch = speaker != null ? speaker.voiceBlipPitch : 1f;

        while (visible < totalChars)
        {
            visible++;
            dialogueText.maxVisibleCharacters = visible;

            char c = GetCharacterAt(text, visible - 1);
            if (!char.IsWhiteSpace(c) && !char.IsPunctuation(c))
            {
                blipCounter++;
                if (blipClip != null && voiceAudioSource != null && blipEveryNChars > 0 && blipCounter % blipEveryNChars == 1 % blipEveryNChars)
                {
                    voiceAudioSource.pitch = Mathf.Clamp(basePitch + Random.Range(-blipPitchVariance, blipPitchVariance), 0.25f, 3f);
                    voiceAudioSource.PlayOneShot(blipClip, blipVolume);
                }
            }

            yield return new WaitForSeconds(delay);
        }

        if (voiceAudioSource != null)
            voiceAudioSource.pitch = 1f;

        typewriterCoroutine = null;

        if (holdDuration > 0f)
            Invoke(nameof(ClearDialogue), holdDuration);
    }

    char GetCharacterAt(string text, int index)
    {
        if (dialogueText != null && dialogueText.textInfo != null && index >= 0 && index < dialogueText.textInfo.characterCount)
            return dialogueText.textInfo.characterInfo[index].character;

        if (index >= 0 && index < text.Length)
            return text[index];

        return ' ';
    }

    void StopTypewriter()
    {
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }

        if (voiceAudioSource != null)
            voiceAudioSource.pitch = 1f;
    }

    public void ClearDialogue()
    {
        StopTypewriter();
        CancelInvoke(nameof(ClearDialogue));
        if (dialogueText != null)
        {
            dialogueText.text = "";
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }
    }

    void PlaySfx(AudioClip clip, float volume)
    {
        if (clip == null) return;

        AudioSource src = sfxAudioSource != null ? sfxAudioSource : voiceAudioSource;
        if (src == null) return;

        if (src == voiceAudioSource)
            src.pitch = 1f;

        src.PlayOneShot(clip, volume);
    }

    public void OpenPass()
    {
        if (!waitingForDecision || passPanel == null) return;
        bool wasOpen = passPanel.activeSelf;
        passPanel.SetActive(true);
        cameraLook.SetCursorLocked(false);
        if (!wasOpen)
            PlaySfx(paperOpenClip, paperVolume);
    }

    public void OpenRules()
    {
        if (rulesPanel == null) return;
        bool wasOpen = rulesPanel.activeSelf;
        rulesPanel.SetActive(true);
        cameraLook.SetCursorLocked(false);
        if (!wasOpen)
            PlaySfx(paperOpenClip, paperVolume);
    }

    public void CloseAllPanels()
    {
        bool anyOpen = (passPanel && passPanel.activeSelf) || (rulesPanel && rulesPanel.activeSelf);
        if (passPanel) passPanel.SetActive(false);
        if (rulesPanel) rulesPanel.SetActive(false);
        cameraLook.SetCursorLocked(true);
        if (anyOpen)
            PlaySfx(paperCloseClip, paperVolume);
    }

    public void AllowVisitor()
    {
        if (!waitingForDecision || currentVisitor == null) return;
        waitingForDecision = false;

        if (currentVisitor.isFinalVisitor)
        {
            CloseAllPanels();
            StartFinalReaction(currentVisitor.allowReaction, currentVisitor);
            return;
        }

        RegisterDecision(true);
        pendingAllow = true;
        CloseAllPanels();
        barrier.SetOpen(true);

        if (!string.IsNullOrEmpty(currentVisitor.allowReaction))
        {
            bool hasFullVoice = currentVisitor.voiceClip != null;
            ShowDialogue(currentVisitor.allowReaction, dialogueDuration, !hasFullVoice, currentVisitor);
        }
        else
        {
            ClearDialogue();
        }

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
            CloseAllPanels();
            StartFinalReaction(currentVisitor.denyReaction, currentVisitor);
            return;
        }

        RegisterDecision(false);
        pendingAllow = false;
        CloseAllPanels();

        if (!string.IsNullOrEmpty(currentVisitor.denyReaction))
        {
            bool hasFullVoice = currentVisitor.voiceClip != null;
            ShowDialogue(currentVisitor.denyReaction, dialogueDuration, !hasFullVoice, currentVisitor);
        }
        else
        {
            ClearDialogue();
        }

        if (driver != null)
            driver.StartReturn();
        else
            HandleDriverReturned();
    }

    void StartFinalReaction(string reaction, VisitorData speaker)
    {
        if (finalEndingCoroutine != null)
            StopCoroutine(finalEndingCoroutine);
        finalEndingCoroutine = StartCoroutine(FinalReactionRoutine(reaction, speaker));
    }

    IEnumerator FinalReactionRoutine(string reaction, VisitorData speaker)
    {
        if (!string.IsNullOrEmpty(reaction))
        {
            bool hasFullVoice = speaker != null && speaker.voiceClip != null;
            ShowDialogue(reaction, 0f, !hasFullVoice, speaker);

            while (typewriterCoroutine != null)
                yield return null;

            yield return new WaitForSeconds(finalReactionHoldSeconds);
        }

        finalEndingCoroutine = null;
        ShowEndDemo();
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
        shiftEnded = true;
        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        CancelInvoke(nameof(SpawnNextVisitor));
        if (postExitCoroutine != null)
        {
            StopCoroutine(postExitCoroutine);
            postExitCoroutine = null;
        }
        if (delayedDialogueCoroutine != null)
        {
            StopCoroutine(delayedDialogueCoroutine);
            delayedDialogueCoroutine = null;
        }
        if (finalEndingCoroutine != null)
        {
            StopCoroutine(finalEndingCoroutine);
            finalEndingCoroutine = null;
        }
        if (endDemoCreditsCoroutine != null)
        {
            StopCoroutine(endDemoCreditsCoroutine);
            endDemoCreditsCoroutine = null;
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
        shiftEnded = true;
        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        CancelInvoke(nameof(SpawnNextVisitor));
        if (postExitCoroutine != null)
        {
            StopCoroutine(postExitCoroutine);
            postExitCoroutine = null;
        }
        if (delayedDialogueCoroutine != null)
        {
            StopCoroutine(delayedDialogueCoroutine);
            delayedDialogueCoroutine = null;
        }
        if (finalEndingCoroutine != null)
        {
            StopCoroutine(finalEndingCoroutine);
            finalEndingCoroutine = null;
        }
        if (endDemoCreditsCoroutine != null)
        {
            StopCoroutine(endDemoCreditsCoroutine);
            endDemoCreditsCoroutine = null;
        }

        ClearDialogue();
        CloseAllPanels();
        if (endDemoPanel) endDemoPanel.SetActive(true);
        cameraLook.SetCursorLocked(false);

        if (creditsScroller != null)
            endDemoCreditsCoroutine = StartCoroutine(EndDemoCreditsRoutine());
    }

    IEnumerator EndDemoCreditsRoutine()
    {
        yield return new WaitForSeconds(endDemoDurationBeforeCredits);
        if (endDemoPanel) endDemoPanel.SetActive(false);
        endDemoCreditsCoroutine = null;
        creditsScroller.Open(RestartShift);
    }
    public void ApplyRandomCarAppearance()
    {
        if (carVariants == null || carVariants.Length == 0) return;

        Color[] palette =
        {
            new Color(0.65f, 0.64f, 0.61f),
            new Color(0.31f, 0.39f, 0.45f),
            new Color(0.18f, 0.22f, 0.20f),
            new Color(0.35f, 0.17f, 0.17f),
            new Color(0.26f, 0.21f, 0.17f),
            new Color(0.43f, 0.45f, 0.44f),
            new Color(0.16f, 0.17f, 0.19f)
        };

        int modelIndex = Random.Range(0, carVariants.Length);
        Color color = palette[Random.Range(0, palette.Length)];
        ApplyCarAppearance(modelIndex, color);
    }

    private void ApplyCarAppearance(VisitorData visitor)
    {
        ApplyCarAppearance(visitor.carModelIndex, visitor.carColor);
    }

    private void ApplyCarAppearance(int modelIndex, Color color)
    {
        if (carVariants == null || carVariants.Length == 0) return;

        if (carColorBlock == null)
            carColorBlock = new MaterialPropertyBlock();

        int targetIndex = Mathf.Clamp(modelIndex, 0, carVariants.Length - 1);

        for (int i = 0; i < carVariants.Length; i++)
        {
            bool isActive = (i == targetIndex);
            if (carVariants[i].modelRoot != null)
                carVariants[i].modelRoot.SetActive(isActive);

            if (isActive && carVariants[i].bodyRenderer != null)
            {
                carColorBlock.Clear();
                carColorBlock.SetColor("_BaseColor", color);
                carColorBlock.SetColor("_Color", color);
                carVariants[i].bodyRenderer.SetPropertyBlock(carColorBlock, carVariants[i].bodyMaterialIndex);
            }
        }
    }
}