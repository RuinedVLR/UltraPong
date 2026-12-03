using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UpgradeSelector : MonoBehaviour
{
    [SerializeField]
    private UpgradeDatabase database;

    /// <summary>
    /// Picks `count` distinct upgrades from the database using weighted random selection,
    /// combining each upgrade's own Weight with its rarity's Weight (from UpgradeManager's
    /// RaritySettings, if available) so legendary upgrades appear less often than common ones.
    /// Upgrades already acquired that are marked IsUnique are excluded from the pool entirely.

    /// </summary>
    public List<UpgradeData> GetRandomUpgrades(int count = 3)
    {
        var pool = new List<UpgradeData>(database.Upgrades);

        if (UpgradeManager.Instance != null)
            pool.RemoveAll(u => u.IsUnique && UpgradeManager.Instance.HasAcquired(u.name));


        var result = new List<UpgradeData>();

        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            float totalWeight = 0f;
            var weights = new float[pool.Count];

            for (int p = 0; p < pool.Count; p++)
            {
                weights[p] = GetEffectiveWeight(pool[p]);
                totalWeight += weights[p];
            }

            if (totalWeight <= 0f)
            {
                // Fallback: no valid weights, just pick uniformly.
                int fallbackIndex = Random.Range(0, pool.Count);
                result.Add(pool[fallbackIndex]);
                pool.RemoveAt(fallbackIndex);
                continue;
            }

            float roll = Random.value * totalWeight;
            float cumulative = 0f;
            int chosenIndex = pool.Count - 1;

            for (int p = 0; p < pool.Count; p++)
            {
                cumulative += weights[p];
                if (roll <= cumulative)
                {
                    chosenIndex = p;
                    break;
                }
            }

            result.Add(pool[chosenIndex]);
            pool.RemoveAt(chosenIndex);
        }

        return result;
    }

    private float GetEffectiveWeight(UpgradeData upgrade)
    {
        float weight = Mathf.Max(0, upgrade.Weight);

        if (UpgradeManager.Instance != null)
        {
            RaritySettings raritySettings = UpgradeManager.Instance.GetRaritySettings(upgrade.Rarity);
            if (raritySettings != null)
                weight *= Mathf.Max(0, raritySettings.Weight);
        }

        return weight;
    }
}
