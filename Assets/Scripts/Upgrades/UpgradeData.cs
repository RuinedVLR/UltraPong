using UnityEngine;

[CreateAssetMenu(menuName = "Upgrades/Upgrade")]
public class UpgradeData : ScriptableObject
{
    public string UpgradeName;

    [TextArea]
    public string Description;

    public Sprite Icon;

    public UpgradeRarity Rarity;

    [Range(1, 100)]
    public int Weight = 100;

    [Tooltip("If on, this upgrade is removed from the selection pool entirely once acquired " +
        "(e.g. a one-time ability like spawning a second ball), instead of being offered again.")]
    public bool IsUnique;

    public UpgradeEffectData[] Effects;
}
