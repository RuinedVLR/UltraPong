using UnityEngine;

[CreateAssetMenu(fileName = "ServesChange", menuName = "Upgrades/Upgrade Effects/Serves Change")]
public class ServesChange : UpgradeEffectData
{
    [SerializeField] private int servesChange;

    public override void Apply(UpgradeContext context)
    {
        if (context?.Player == null)
            return;

        context.Player.serveBonus += servesChange;

        // Also grant the extra serve(s) immediately if we're already mid-run in a battle scene.
        if (GameManager.Instance != null)
            GameManager.Instance.serves += servesChange;
    }

    public override string GetPreviewText(UpgradeContext context)
    {
        int currentBonus = context?.Player != null ? context.Player.serveBonus : 0;
        int nextBonus = currentBonus + servesChange;

        const int baseServes = 3; // keep in sync with GameManager.GetBaseServes
        return $"Serves: {baseServes + currentBonus} -> {baseServes + nextBonus}";
    }
}