using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Scene names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string mapSceneName = "Map";

    [Header("Main Menu")]
    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private GameObject settingsCanvas;
    [SerializeField] private Button continueButton;

    [Header("Battle / HUD")]
    public Canvas hudCanvas;
    [SerializeField] private TextMeshProUGUI livesText;
    [SerializeField] private TextMeshProUGUI targetScoreText;
    [SerializeField] private TextMeshProUGUI rallyScoreText;
    [SerializeField] private TextMeshProUGUI multiplierText;
    [SerializeField] private GameObject pauseCanvas;
    [SerializeField] private GameObject loseCanvas;
    [SerializeField] private GameObject winCanvas;
    [SerializeField] private UpgradePanel upgradePanel;

    [Header("Ready Banner")]
    [Tooltip("Image component on the Ready_Banner object. Must have Image Type set to Filled (Horizontal, Origin = Left).")]
    [SerializeField] private Image readyBannerFill;
    [SerializeField] private GameObject readyBannerObject;

    [Header("Run Results (after defeating a boss)")]
    [SerializeField] private GameObject runResultsCanvas;
    //[SerializeField] private TextMeshProUGUI runResultsScoreText;
    //[SerializeField] private TextMeshProUGUI runResultsLevelsText;

    [Header("Tutorial")]
    [SerializeField] private TutorialPanel tutorialPanel;

    private GameManager gameManager;
    private AudioManager audioManager;

    private Coroutine scoreAnimCoroutine;
    private Coroutine rallyScoreAnimCoroutine;
    private Coroutine multiplierAnimCoroutine;

    public bool isPaused;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        audioManager = FindFirstObjectByType<AudioManager>();
    }

    private void Update()
    {
        if (gameManager != null && livesText != null)
            livesText.text = "Serves: " + gameManager.serves;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!isPaused && hudCanvas != null && hudCanvas.gameObject.activeSelf)
                Pause();
            else if (isPaused)
                Unpause();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool isMainMenu = scene.name == mainMenuSceneName;
        bool isMap = scene.name == mapSceneName;
        bool isBattle = !isMainMenu && !isMap;

        CloseAllUI();

        if (isMainMenu)
        {
            ShowMainMenuPanel();

            if (continueButton != null)
                continueButton.interactable = SaveManager.Instance != null && SaveManager.Instance.HasSave;
        }

        if (isBattle)
        {
            gameManager = GameManager.Instance;

            if (hudCanvas != null)
                hudCanvas.gameObject.SetActive(true);
        }
    }

    public void CloseAllUI()
    {
        if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);
        if (loseCanvas != null) loseCanvas.SetActive(false);
        if (pauseCanvas != null) pauseCanvas.SetActive(false);
        if (winCanvas != null) winCanvas.SetActive(false);
        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(false);
        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (upgradePanel != null) upgradePanel.gameObject.SetActive(false);
        if (runResultsCanvas != null) runResultsCanvas.SetActive(false);
        if (tutorialPanel != null) tutorialPanel.Hide();
    }

    #region Score HUD
    private int currentScoreTarget;

    public void SetScoreTextImmediate(int value)
    {
        if (scoreAnimCoroutine != null)
            StopCoroutine(scoreAnimCoroutine);

        if (targetScoreText != null)
            targetScoreText.text = "Score: " + value + "/" + currentScoreTarget;
    }

    public void SetPendingScoreTextImmediate(int value)
    {
        if (rallyScoreAnimCoroutine != null)
            StopCoroutine(rallyScoreAnimCoroutine);

        if (rallyScoreText != null)
            rallyScoreText.text = "Rally: " + value;
    }

    public void SetTargetScoreText(int target, int current)
    {
        currentScoreTarget = target;

        if (targetScoreText != null)
            targetScoreText.text = "Score: " + current + "/" + target;
    }

    public void AnimateScore(int from, int to, float duration)
    {
        if (scoreAnimCoroutine != null)
            StopCoroutine(scoreAnimCoroutine);

        scoreAnimCoroutine = StartCoroutine(AnimateScoreRoutine(from, to, duration));
    }

    private IEnumerator AnimateScoreRoutine(int from, int to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            int current = Mathf.RoundToInt(Mathf.Lerp(from, to, t));

            if (targetScoreText != null)
                targetScoreText.text = "Score: " + current + "/" + currentScoreTarget;

            yield return null;
        }

        if (targetScoreText != null)
            targetScoreText.text = "Score: " + to + "/" + currentScoreTarget;
    }

    public void AnimatePendingScore(int from, int to, float duration)
    {
        if (rallyScoreAnimCoroutine != null)
            StopCoroutine(rallyScoreAnimCoroutine);

        if (duration <= 0f)
        {
            if (rallyScoreText != null)
                rallyScoreText.text = "Rally: " + to;
            return;
        }

        rallyScoreAnimCoroutine = StartCoroutine(AnimateTextRoutine(rallyScoreText, "Rally: ", from, to, duration));
    }

    private IEnumerator AnimateTextRoutine(TextMeshProUGUI target, string prefix, int from, int to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            int current = Mathf.RoundToInt(Mathf.Lerp(from, to, t));

            if (target != null)
                target.text = prefix + current;

            yield return null;
        }

        if (target != null)
            target.text = prefix + to;
    }
    #endregion

    #region Pause
    public void Pause()
    {
        isPaused = true;
        pauseCanvas.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }

    public void Unpause()
    {
        isPaused = false;
        pauseCanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;
        Time.timeScale = 1f;
    }
    #endregion

    #region Lose / Win / Results
    public void ShowLoseScreen()
    {
        loseCanvas.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ShowWinScreen()
    {
        winCanvas.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void HideWinScreen()
    {
        winCanvas.SetActive(false);
    }

    public void ShowUpgradeSelection()
    {
        upgradePanel.Show();
    }

    public void ShowRunResultsScreen(int finalScore, int levelsCleared)
    {
        if (runResultsCanvas == null)
            return;

        runResultsCanvas.SetActive(true);

        //if (runResultsScoreText != null)
        //    runResultsScoreText.text = $"Score: {finalScore}";

        //if (runResultsLevelsText != null)
        //    runResultsLevelsText.text = $"Levels cleared: {levelsCleared}";

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    #endregion

    #region Main Menu
    public void ShowMainMenuPanel()
    {
        mainMenuCanvas.SetActive(true);
        settingsCanvas.SetActive(false);
    }

    public void ShowSettingsPanel()
    {
        mainMenuCanvas.SetActive(false);
        settingsCanvas.SetActive(true);
    }

    public void NewGame()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.DeleteSave();

        if (tutorialPanel != null)
        {
            mainMenuCanvas.SetActive(false);
            tutorialPanel.Show(StartNewGameAfterTutorial);
        }
        else
        {
            StartNewGameAfterTutorial();
        }
    }

    private void StartNewGameAfterTutorial()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentLevelIndex = 0;
            GameManager.Instance.score = 0;
        }

        if (LoadingScreenManager.Instance != null)
            LoadingScreenManager.Instance.LoadScene(mapSceneName);
        else
            SceneManager.LoadScene(mapSceneName);
        SaveManager.Instance.Save();
    }

    public void ContinueGame()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.HasSave)
            SaveManager.Instance.ContinueGame(mapSceneName);

    }

    public void QuitGame()
    {
        Application.Quit();
    }
    #endregion

    public void RestartGame()
    {
        GameManager.Instance.RestartGame();
    }

    public void BackToMenu()
    {
        Time.timeScale = 1f; // Reset time scale in case it was paused

        if (LoadingScreenManager.Instance != null)
            LoadingScreenManager.Instance.LoadScene(mainMenuSceneName);
        else
            SceneManager.LoadScene(mainMenuSceneName);
    }

    #region Multiplier
    public void SetMultiplierTextImmediate(float value)
    {
        if (multiplierAnimCoroutine != null)
            StopCoroutine(multiplierAnimCoroutine);

        if (multiplierText != null)
            multiplierText.text = "Mult: " + FormatMultiplier(value);
    }

    public void AnimateMultiplier(float from, float to, float duration)
    {
        if (multiplierAnimCoroutine != null)
            StopCoroutine(multiplierAnimCoroutine);

        multiplierAnimCoroutine = StartCoroutine(AnimateMultiplierRoutine(from, to, duration));
    }

    private IEnumerator AnimateMultiplierRoutine(float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float current = Mathf.Lerp(from, to, t);

            if (multiplierText != null)
                multiplierText.text = FormatMultiplier(current);

            yield return null;
        }

        if (multiplierText != null)
            multiplierText.text = FormatMultiplier(to);

        multiplierAnimCoroutine = null;
    }

    private string FormatMultiplier(float value)
    {
        return $"x{value:0.00}";
    }
    #endregion

    #region Ready Banner
    public IEnumerator PlayReadyBanner(float fillInDuration, float holdDuration, float fillOutDuration)
    {
        if (readyBannerFill == null)
        {
            Debug.LogWarning("UIManager: readyBannerFill is not assigned, skipping Ready banner.");
            yield break;
        }

        if (readyBannerObject == null)
            Debug.LogWarning("UIManager: readyBannerObject is not assigned; banner may stay hidden.");

        if (hudCanvas != null && !hudCanvas.gameObject.activeInHierarchy)
            Debug.LogWarning("UIManager: HUD canvas is inactive, so the Ready banner won't be visible.");

        if (readyBannerObject != null)
            readyBannerObject.SetActive(true);

        readyBannerFill.fillAmount = 0f;

        float elapsed = 0f;
        while (elapsed < fillInDuration)
        {
            elapsed += Time.deltaTime;
            readyBannerFill.fillAmount = Mathf.Clamp01(elapsed / fillInDuration);
            yield return null;
        }
        readyBannerFill.fillAmount = 1f;

        yield return new WaitForSeconds(holdDuration);

        elapsed = 0f;
        while (elapsed < fillOutDuration)
        {
            elapsed += Time.deltaTime;
            readyBannerFill.fillAmount = 1f - Mathf.Clamp01(elapsed / fillOutDuration);
            yield return null;
        }
        readyBannerFill.fillAmount = 0f;

        if (readyBannerObject != null)
            readyBannerObject.SetActive(false);
    }
    #endregion
}
