using System.Collections;
using Map;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Tooltip("Scene name of the map")]
    [SerializeField] private string mapSceneName = "Map";

    [Header("Score targets per run level (hardcoded for now)")]
    [SerializeField] private int[] levelScoreTargets = { 500, 1000, 1500 };

    [Header("Rally combo multiplier (resets when a life is lost)")]
    [Tooltip("Multiplier applied to score gained per hit, indexed by how many successful hits " +
        "happened so far in the current rally. The last value repeats once the rally goes past the list length.")]
    [SerializeField] private float[] rallyMultiplierSteps = { 1.0f, 1.05f, 1.1f, 1.2f, 1.4f, 1.6f, 1.9f, 2.3f };

    public bool isRalying;

    public int lives = 3;
    public int score;
    public int pendingScore;
    public int currentLevelIndex;

    public int serves = 3;

    private int rallyHitCount;

    private bool isBossBattle;

    private AudioManager audioManager;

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
    private void Start()
    {
        audioManager = FindFirstObjectByType<AudioManager>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        if (BallManager.Instance != null)
            BallManager.Instance.OnBallScored -= LoseState;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == mapSceneName)
            return;

        serves = GetBaseServes();
        score = 0;
        pendingScore = 0;
        rallyHitCount = 0;
        isRalying = true;

        var sceneInfo = FindFirstObjectByType<BattleSceneInfo>();
        isBossBattle = sceneInfo != null && sceneInfo.isBossBattle;

        UIManager.Instance.SetScoreTextImmediate(score);
        UIManager.Instance.SetTargetScoreText(GetCurrentScoreTarget(), score);
        UIManager.Instance.SetPendingScoreTextImmediate(pendingScore);
        UIManager.Instance.SetMultiplierTextImmediate(GetDisplayedMultiplier());

        StartCoroutine(SubscribeToBallManagerNextFrame());
        StartCoroutine(RefreshHudAfterUpgradesApplied());
    }

    private IEnumerator SubscribeToBallManagerNextFrame()
    {
        yield return null;

        if (BallManager.Instance == null)
            yield break;

        BallManager.Instance.OnBallScored -= LoseState;
        BallManager.Instance.OnBallScored += LoseState;
    }

    /// <summary>
    /// UpgradeManager reapplies acquired upgrades (e.g. Player.scoreMultiplier) one frame after
    /// scene load, so any HUD value derived from them (the multiplier readout) must wait a couple
    /// of frames too, otherwise it briefly shows stale/default values until the first hit updates it.
    /// </summary>
    private IEnumerator RefreshHudAfterUpgradesApplied()
    {
        yield return null;
        yield return null;

        UIManager.Instance.SetMultiplierTextImmediate(GetDisplayedMultiplier());
    }

    public void RestartGame()
    {
        serves = GetBaseServes();
        score = 0;
        pendingScore = 0;
        rallyHitCount = 0;
        currentLevelIndex = 0;
        isRalying = true;
        UIManager.Instance.isPaused = false;
        UIManager.Instance.CloseAllUI();

        if (SaveManager.Instance != null)
            SaveManager.Instance.DeleteSave();
        audioManager.StopMusic("BossScene1Music");
        audioManager.StopMusic("MapMusic");
        audioManager.StopMusic("FightScene1Music");
        LoadScene(mapSceneName);
    }

    private static void LoadScene(string sceneName)
    {
        if (LoadingScreenManager.Instance != null)
            LoadingScreenManager.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }

    public float GetCurrentRallyMultiplier()
    {
        if (rallyMultiplierSteps == null || rallyMultiplierSteps.Length == 0)
            return 1f;

        int index = Mathf.Clamp(rallyHitCount, 0, rallyMultiplierSteps.Length - 1);
        return rallyMultiplierSteps[index];
    }

    /// <summary>
    /// The rally combo multiplier plus the permanent bonus granted by upgrades
    /// (Player.scoreMultiplier above its base value of 1.0), used purely for HUD display.
    /// </summary>
    public float GetDisplayedMultiplier()
    {
        float playerBonus = Player.Instance != null ? Player.Instance.scoreMultiplier - 1f : 0f;
        return GetCurrentRallyMultiplier() + playerBonus;
    }

    /// <summary>
    /// Called on every successful hit over the net. Applies the current rally combo multiplier
    /// on top of the raw amount, accumulates into the pending (not-yet-committed) bucket for the
    /// current rally, then advances the combo for the next hit.
    /// </summary>
    public void AddScore(int rawAmount)
    {
        if (!isRalying)
            return;

        float rallyMultiplierBeforeHit = GetCurrentRallyMultiplier();
        float displayedMultiplierBeforeHit = GetDisplayedMultiplier();
        int amount = Mathf.RoundToInt(rawAmount * rallyMultiplierBeforeHit);

        rallyHitCount++;

        // Upgrade bonus: every 5 consecutive hits within the same rally grants extra points.
        if (Player.Instance != null && Player.Instance.comboBonusScore > 0 && rallyHitCount % 5 == 0)
        {
            amount += Player.Instance.comboBonusScore;
        }

        pendingScore += amount;
        UIManager.Instance.AnimatePendingScore(pendingScore - amount, pendingScore, 0.25f);

        float displayedMultiplierAfterHit = GetDisplayedMultiplier();
        UIManager.Instance.AnimateMultiplier(displayedMultiplierBeforeHit, displayedMultiplierAfterHit, 0.25f);
    }

    /// <summary>
    /// Called by BallManager when a life is lost: commits the pending score into the total,
    /// animates both HUD counters, and resets the rally combo multiplier back to its base value.
    /// </summary>
    public void CommitPendingScore()
    {
        int oldScore = score;
        int oldPending = pendingScore;

        score += pendingScore;
        pendingScore = 0;

        UIManager.Instance.AnimateScore(oldScore, score, 1f);
        UIManager.Instance.AnimatePendingScore(oldPending, 0, 0.3f);

        float oldMultiplier = GetDisplayedMultiplier();
        rallyHitCount = 0;
        UIManager.Instance.AnimateMultiplier(oldMultiplier, GetDisplayedMultiplier(), 0.3f);
    }

    public bool HasReachedScoreTarget()
    {
        return score >= GetCurrentScoreTarget();
    }

    public int GetCurrentScoreTarget()
    {
        int index = Mathf.Clamp(currentLevelIndex, 0, levelScoreTargets.Length - 1);
        return levelScoreTargets[index];
    }

    public void CompleteLevel()
    {
        isRalying = false;

        if (MapManager.Instance != null)
            MapManager.Instance.CompletePendingNode();

        if (isBossBattle)
        {
            // Boss defeated: show final run results and wipe the save � the run is over.
            audioManager.PlaySFX("EncounterWin");


            if (SaveManager.Instance != null)
                SaveManager.Instance.DeleteSave();

            UIManager.Instance.ShowRunResultsScreen(score, currentLevelIndex + 1);
        }
        else
        {
            audioManager.PlaySFX("EncounterWin");
            UIManager.Instance.ShowWinScreen();
        }
    }

    // Called by the normal Win panel's "Continue" button
    public void OnWinContinue()
    {
        
        UIManager.Instance.HideWinScreen();
        UIManager.Instance.ShowUpgradeSelection();
    }

    // Called once the player picks an upgrade
    public void OnUpgradeChosenContinue()
    {
        currentLevelIndex++;
        LoadScene(mapSceneName);
    }

    // Called by the Run Results panel's button after defeating a boss
    public void OnRunResultsContinue()
    {
        currentLevelIndex = 0;
        score = 0;
        UIManager.Instance.BackToMenu();
    }

    private void LoseState()
    {
        isRalying = false;
        audioManager.PlaySFX("EncounterLost");
        SaveManager.Instance.DeleteSave();
        UIManager.Instance.ShowLoseScreen();
    }

    public int GetBaseServes()
    {
        int bonus = Player.Instance != null ? Player.Instance.serveBonus : 0;
        return 3 + bonus;
    }
}

