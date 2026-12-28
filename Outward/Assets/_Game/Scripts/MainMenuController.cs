using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Ссылки")]
    public GameManager gameManager;
    public CameraLookController cameraLook;
    public Camera targetCamera;
    public Transform menuCameraPoint;
    public CarController car;
    public BarrierController barrier;
    public GameObject menuPanel;
    public GameObject[] hideInMenu;
    public CanvasGroup fadeOverlay;

    [Header("Фоновый трафик")]
    public float initialCarDelay = 1.0f;
    public float minCarDelay = 2.5f;
    public float maxCarDelay = 5.0f;
    public float stopWaitBeforeOpen = 1.2f;
    public float openWaitBeforeExit = 0.8f;

    [Header("Атмосфера камеры")]
    public bool enableCameraSway = true;
    public float swayAngle = 0.6f;
    public float swaySpeed = 0.3f;
    public float fadeDuration = 0.6f;

    private Vector3 gameplayLocalPos;
    private Quaternion gameplayLocalRot;
    private Quaternion menuBaseRot;
    private bool inMenu;
    private bool starting;
    private Coroutine menuTrafficCoroutine;

    void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera != null)
        {
            gameplayLocalPos = targetCamera.transform.localPosition;
            gameplayLocalRot = targetCamera.transform.localRotation;
        }

        if (gameManager != null)
            gameManager.startAutomatically = false;

        if (cameraLook != null)
            cameraLook.enabled = false;
    }

    void Start()
    {
        inMenu = true;
        starting = false;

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

        if (targetCamera != null && menuCameraPoint != null)
        {
            targetCamera.transform.position = menuCameraPoint.position;
            targetCamera.transform.rotation = menuCameraPoint.rotation;
            menuBaseRot = menuCameraPoint.rotation;
        }

        if (menuPanel != null)
            menuPanel.SetActive(true);

        SetHiddenObjectsActive(false);

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }

        if (barrier != null)
            barrier.SetOpen(false);

        if (car != null)
        {
            car.ResetToIdle();
            car.onArrived += HandleMenuCarArrived;
            car.onExited += HandleMenuCarExited;
            menuTrafficCoroutine = StartCoroutine(SpawnMenuCarAfter(initialCarDelay));
        }
    }

    void Update()
    {
        if (!inMenu || !enableCameraSway || targetCamera == null || menuCameraPoint == null)
            return;

        float t = Time.time * swaySpeed;
        float pitch = Mathf.Sin(t * 0.8f) * swayAngle * 0.6f;
        float yaw = Mathf.Cos(t) * swayAngle;
        targetCamera.transform.position = menuCameraPoint.position;
        targetCamera.transform.rotation = menuBaseRot * Quaternion.Euler(pitch, yaw, 0f);
    }

    void OnDestroy()
    {
        if (car != null)
        {
            car.onArrived -= HandleMenuCarArrived;
            car.onExited -= HandleMenuCarExited;
        }
    }

    public void StartGame()
    {
        if (!inMenu || starting) return;
        starting = true;
        StartCoroutine(StartGameRoutine());
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Settings()
    {
        throw new System.NotImplementedException();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator StartGameRoutine()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.blocksRaycasts = true;
            yield return Fade(0f, 1f, fadeDuration);
        }

        inMenu = false;

        if (menuTrafficCoroutine != null)
        {
            StopCoroutine(menuTrafficCoroutine);
            menuTrafficCoroutine = null;
        }

        if (car != null)
        {
            car.onArrived -= HandleMenuCarArrived;
            car.onExited -= HandleMenuCarExited;
            car.ResetToIdle();
        }

        if (barrier != null)
            barrier.SetOpen(false);

        if (menuPanel != null)
            menuPanel.SetActive(false);

        SetHiddenObjectsActive(true);

        if (targetCamera != null)
        {
            targetCamera.transform.localPosition = gameplayLocalPos;
            targetCamera.transform.localRotation = gameplayLocalRot;
        }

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

        if (gameManager != null)
            gameManager.StartShift();

        if (fadeOverlay != null)
        {
            yield return Fade(1f, 0f, fadeDuration);
            fadeOverlay.blocksRaycasts = false;
        }
    }

    void HandleMenuCarArrived()
    {
        if (!inMenu) return;
        if (menuTrafficCoroutine != null)
            StopCoroutine(menuTrafficCoroutine);
        menuTrafficCoroutine = StartCoroutine(MenuBarrierSequence());
    }

    void HandleMenuCarExited()
    {
        if (!inMenu) return;
        if (barrier != null)
            barrier.SetOpen(false);
        if (menuTrafficCoroutine != null)
            StopCoroutine(menuTrafficCoroutine);
        float delay = Random.Range(minCarDelay, maxCarDelay);
        menuTrafficCoroutine = StartCoroutine(SpawnMenuCarAfter(delay));
    }

    IEnumerator SpawnMenuCarAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (!inMenu || car == null) yield break;

        if (gameManager != null)
            gameManager.ApplyRandomCarAppearance();

        car.SetHeadlights(true);
        car.StartArrival(false);
    }

    IEnumerator MenuBarrierSequence()
    {
        yield return new WaitForSeconds(stopWaitBeforeOpen);
        if (!inMenu) yield break;

        if (barrier != null)
            barrier.SetOpen(true);

        yield return new WaitForSeconds(openWaitBeforeExit);
        if (!inMenu || car == null) yield break;

        car.StartExit();
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            fadeOverlay.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            fadeOverlay.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        fadeOverlay.alpha = to;
    }

    void SetHiddenObjectsActive(bool active)
    {
        if (hideInMenu == null) return;
        for (int i = 0; i < hideInMenu.Length; i++)
        {
            if (hideInMenu[i] != null)
                hideInMenu[i].SetActive(active);
        }
    }
}
