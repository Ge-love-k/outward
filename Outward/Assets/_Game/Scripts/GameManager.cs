using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Ссылки на сцену")]
    public CarController car;
    public BarrierController barrier;
    public CameraLookController cameraLook;
    public Renderer carBodyRenderer;

    [Header("Посетители")]
    public VisitorData[] visitors;
    public float delayBetweenCars = 2f;

    [Header("UI панели")]
    public GameObject passPanel;
    public GameObject rulesPanel;
    public GameObject endDemoPanel;

    [Header("Тексты пропуска")]
    public TMP_Text passText;
    public TMP_Text dialogueText;

    private int currentIndex = -1;
    private bool waitingForDecision = false;

    void Start()
    {
        if (passPanel) passPanel.SetActive(false);
        if (rulesPanel) rulesPanel.SetActive(false);
        if (endDemoPanel) endDemoPanel.SetActive(false);

        car.onArrived += HandleCarArrived;
        car.onExited += HandleCarExited;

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

        VisitorData v = visitors[currentIndex];
        if (carBodyRenderer != null) carBodyRenderer.material.color = v.carColor;

        if (passText != null)
            passText.text = $"ФИО: {v.visitorName}\nНомер: {v.carPlate}\nПропуск: {v.passNumber}\nЦель: {v.destination}";

        if (dialogueText != null)
            dialogueText.text = v.dialogue;

        car.StartArrival();
    }

    void HandleCarArrived()
    {
        waitingForDecision = true;
    }

    void HandleCarExited()
    {
        barrier.SetOpen(false);
        Invoke(nameof(SpawnNextVisitor), delayBetweenCars);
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
        if (!waitingForDecision) return;
        waitingForDecision = false;
        CloseAllPanels();
        barrier.SetOpen(true);
        car.StartExit();
    }

    public void DenyVisitor()
    {
        if (!waitingForDecision) return;
        waitingForDecision = false;
        CloseAllPanels();
        car.StartExit();
    }

    void ShowEndDemo()
    {
        if (endDemoPanel) endDemoPanel.SetActive(true);
        cameraLook.SetCursorLocked(false);
    }
}