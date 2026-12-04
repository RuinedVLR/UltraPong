using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent, scene-independent loading screen. Covers the screen with a wipe sliding in
/// from off-screen left, loads the requested scene asynchronously while the screen stays
/// covered for a minimum amount of time, then reveals the new scene by sliding the wipe
/// back out to the left (the same side it came in from).
public class LoadingScreenManager : MonoBehaviour
{
    public static LoadingScreenManager Instance { get; private set; }

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image wipeImage;
    [SerializeField] private Image loadingIcon;

    [Tooltip("How long the close-slide / open-slide takes, in seconds.")]
    [SerializeField] private float wipeDuration = 0.4f;

    [Tooltip("Minimum time the screen stays fully covered while the scene loads, in seconds.")]
    [SerializeField] private float minCoveredDuration = 2.5f;

    [Tooltip("Extra time to wait fully covered after the new scene activates, before opening. " +
        "Gives the new scene's Awake/Start calls (and any one-frame hitch) time to settle so the open wipe doesn't get skipped.")]
    [SerializeField] private float postActivationSettleDuration = 1f;

    [Tooltip("Eases the wipe so it starts fast and slows down towards the end.")]
    [SerializeField] private Ease wipeEase = Ease.OutQuad;

    [Tooltip("How long the loading icon takes to fade in/out, in seconds.")]
    [SerializeField] private float iconFadeDuration = 0.25f;

    private RectTransform wipeRect;
    private float coveredX;
    private float offScreenLeftX;

    private Coroutine activeRoutine;
    private Tween wipeTween;
    private Tween iconFadeTween;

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

        if (wipeImage != null)
        {
            wipeRect = wipeImage.rectTransform;
            coveredX = wipeRect.anchoredPosition.x;
            float width = wipeRect.rect.width;
            offScreenLeftX = coveredX - (width + 400);

            SetX(coveredX);
        }

        if (loadingIcon != null)
        {
            SetIconAlphaImmediate(0f);
            loadingIcon.gameObject.SetActive(false);
        }

        SetVisible(true);
    }

    private void Start()
    {
        // Game just launched: start fully covered and reveal the first scene.
        activeRoutine = StartCoroutine(OpenRoutine());
        audioManager = FindFirstObjectByType<AudioManager>();
    }

    private IEnumerator OpenRoutine()
    {
        float settleTimer = 0f;
        while (settleTimer < postActivationSettleDuration)
        {
            settleTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return Wipe(coveredX, offScreenLeftX);
        SetVisible(false);
        activeRoutine = null;
    }

    /// <summary>
    /// Loads a scene behind a wipe transition: closes (slides in from the left to cover the
    /// screen), loads the scene while staying covered for at least minCoveredDuration, then
    /// opens (slides back out to the left, off-screen).
    /// </summary>
    public void LoadScene(string sceneName)
    {
        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        activeRoutine = StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        SetVisible(true);
        FadeLoadingIcon(false);

        // Close: slides in from off-screen left until it fully covers the screen.
        yield return Wipe(offScreenLeftX, coveredX);

        // Screen is now fully covered — safe to fade the loading icon in.
        FadeLoadingIcon(true);

        float coveredTimer = 0f;

        AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName);
        loadOp.allowSceneActivation = false;

        while (loadOp.progress < 0.9f)
        {
            coveredTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        // Scene is ready to activate, but make sure the covered screen was shown long enough.
        while (coveredTimer < minCoveredDuration)
        {
            coveredTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        loadOp.allowSceneActivation = true;
        yield return loadOp;

        // The newly activated scene's Awake/Start calls typically cause a one-frame hitch;
        // wait it out (with unscaled time) so the open wipe doesn't get collapsed into a single jump.
        float settleTimer = 0f;
        while (settleTimer < postActivationSettleDuration)
        {
            settleTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        // About to start opening — fade the icon out before the wipe reveals the new scene.
        FadeLoadingIcon(false);
        yield return new WaitForSecondsRealtime(iconFadeDuration);
        if(sceneName == "Map")
        {
            audioManager.PlaySFX("MapOpen");
            audioManager.PlayMusic("MapMusic");
            audioManager.StopMusic("FightScene1Music");
            audioManager.StopMusic("BossScene1Music");
            audioManager.StopMusic("MenuMusic");
        }
        else if (sceneName == "Enemy1")
        {
            audioManager.PlayMusic("FightScene1Music");
            audioManager.StopMusic("MapMusic");
            audioManager.StopMusic("BossScene1Music");
            audioManager.StopMusic("MenuMusic");
        }
        else if (sceneName == "Boss1")
        {
            audioManager.PlayMusic("BossScene1Music");
            audioManager.StopMusic("MapMusic");
            audioManager.StopMusic("FightScene1Music");
            audioManager.StopMusic("MenuMusic");
        }
        else if (sceneName == "MainMenu")
        {
            audioManager.StopMusic("BossScene1Music");
            audioManager.StopMusic("MapMusic");
            audioManager.StopMusic("FightScene1Music");
            audioManager.PlayMusic("MenuMusic");
        }


            // Open: slides back out to the left, off-screen (same side it came in from).
            yield return Wipe(coveredX, offScreenLeftX);

        SetVisible(false);
        activeRoutine = null;
    }

    private IEnumerator Wipe(float fromX, float toX)
    {
        if (wipeRect == null)
            yield break;

        wipeTween?.Kill();
        SetX(fromX);

        wipeTween = wipeRect.DOAnchorPosX(toX, wipeDuration)
            .SetEase(wipeEase)
            .SetUpdate(true); // unscaled time, so the wipe still plays if Time.timeScale is 0 (e.g. paused)

        yield return wipeTween.WaitForCompletion();
    }

    private void SetX(float x)
    {
        Vector2 pos = wipeRect.anchoredPosition;
        pos.x = x;
        wipeRect.anchoredPosition = pos;
    }

    private void SetVisible(bool visible)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.blocksRaycasts = visible;
        canvasGroup.interactable = visible;
    }

    /// <summary>
    /// Fades the loading icon in or out. Activates the GameObject before fading in,
    /// and deactivates it once the fade-out completes.
    /// </summary>
    private void FadeLoadingIcon(bool visible, bool immediate = false)
    {
        if (loadingIcon == null)
            return;

        iconFadeTween?.Kill();

        if (visible)
        {
            loadingIcon.gameObject.SetActive(true);

            if (immediate)
            {
                SetIconAlphaImmediate(1f);
                return;
            }

            iconFadeTween = loadingIcon
                .DOFade(1f, iconFadeDuration)
                .From(0f)
                .SetUpdate(true);
        }
        else
        {
            if (immediate)
            {
                SetIconAlphaImmediate(0f);
                loadingIcon.gameObject.SetActive(false);
                return;
            }

            iconFadeTween = loadingIcon.DOFade(0f, iconFadeDuration)
                .SetUpdate(true)
                .OnComplete(() => loadingIcon.gameObject.SetActive(false));
        }
    }

    private void SetIconAlphaImmediate(float alpha)
    {
        Color c = loadingIcon.color;
        c.a = alpha;
        loadingIcon.color = c;
    }

    private void OnDestroy()
    {
        wipeTween?.Kill();
        iconFadeTween?.Kill();
    }
}
