using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance;

    private Player player;
    private BallManager ballManager;
    private Paddle paddle;
    private UpgradePanel upgradePanel;

    [SerializeField] private UpgradeDatabase database;

    [SerializeField] private List<RaritySettings> raritySettings;

    private readonly List<string> acquiredUpgradeNames = new();

    private UpgradeContext context;

    public UpgradeContext Context => context;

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

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Defer by one frame to guarantee every object in the newly loaded scene (Paddle, Player, ...)
        // has fully finished its own Awake()/Start() before we reapply upgrades on top of it.
        StartCoroutine(RebindAndReapplyNextFrame());
    }

    private IEnumerator RebindAndReapplyNextFrame()
    {
        yield return null;

        if (!RebindSceneReferences())
            yield break; // Not a battle scene (MainMenu, Map, ...) — nothing to do here.

        ReapplyAcquiredUpgrades();
    }

    private bool RebindSceneReferences()
    {
        player = FindFirstObjectByType<Player>();
        ballManager = FindFirstObjectByType<BallManager>();
        paddle = FindFirstObjectByType<Paddle>();
        upgradePanel = FindFirstObjectByType<UpgradePanel>(FindObjectsInactive.Include);

        bool anyFound = player != null || ballManager != null || paddle != null;
        if (!anyFound)
            return false;

        context = new UpgradeContext
        {
            Player = player,
            BallManager = ballManager,
            Paddle = paddle
        };

        bool allFound = player != null && ballManager != null && paddle != null;
        if (!allFound)
            Debug.LogWarning("UpgradeManager found some but not all required scene references (Player/BallManager/Paddle) in the loaded scene — check that this battle scene is set up correctly.");

        return true;
    }

    public void ChooseUpgrades()
    {
        if (upgradePanel == null)
            return;

        upgradePanel.Show();
    }

    public RaritySettings GetRaritySettings(UpgradeRarity rarity)
    {
        foreach (var settings in raritySettings)
        {
            if (settings.Rarity == rarity)
            {
                return settings;
            }
        }

        return null;
    }

    public void AddUpgrade(UpgradeData upgrade)
    {
        foreach (var effect in upgrade.Effects)
        {
            effect.Apply(context);
        }

        acquiredUpgradeNames.Add(upgrade.name);

        if (SaveManager.Instance != null)
            SaveManager.Instance.RecordUpgradeAcquired(upgrade.name);
    }

    private void ReapplyAcquiredUpgrades()
    {
        if (database == null)
            return;

        foreach (var upgradeName in acquiredUpgradeNames)
        {
            UpgradeData upgrade = database.Upgrades.Find(u => u.name == upgradeName);
            if (upgrade == null)
            {
                Debug.LogWarning($"UpgradeManager: could not find acquired upgrade \"{upgradeName}\" in the database.");
                continue;
            }

            foreach (var effect in upgrade.Effects)
            {
                effect.Apply(context);
            }
        }
    }

    public void RestoreUpgrades(List<string> upgradeNames)
    {
        if (upgradeNames == null)
            return;

        acquiredUpgradeNames.AddRange(upgradeNames);
    }

    public bool HasAcquired(string upgradeName)
    {
        return acquiredUpgradeNames.Contains(upgradeName);
    }

    public void ResetUpgrades()
    {
        acquiredUpgradeNames.Clear();
    }
}

