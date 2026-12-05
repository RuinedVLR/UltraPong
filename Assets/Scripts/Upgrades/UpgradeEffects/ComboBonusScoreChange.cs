using UnityEngine;

[CreateAssetMenu(fileName = "ComboBonusScoreChange", menuName = "Upgrades/Upgrade Effects/Combo Bonus Score Change")]
public class ComboBonusScoreChange : UpgradeEffectData
{
    [SerializeField] private int comboBonusChange;

    public override void Apply(UpgradeContext context)
    {
        if (context?.Player == null)
            return;

        context.Player.comboBonusScore += comboBonusChange;
    }

    public override string GetPreviewText(UpgradeContext context)
    {
        int currentBonus = context?.Player != null ? context.Player.comboBonusScore : 0;
        int nextBonus = currentBonus + comboBonusChange;
        return $"Bonus per 5-hit Combo: +{currentBonus} -> +{nextBonus}";
    }
}