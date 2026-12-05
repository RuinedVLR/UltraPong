using UnityEngine;

[CreateAssetMenu(fileName = "ExtraBallChange", menuName = "Upgrades/Upgrade Effects/Extra Ball Change")]
public class ExtraBallChange : UpgradeEffectData
{
    [SerializeField] private float extraBallDelay = 1.5f;

    public override void Apply(UpgradeContext context)
    {
        if (context?.Player == null)
            return;

        context.Player.extraBallEnabled = true;
        context.Player.extraBallDelay = extraBallDelay;
    }

    public override string GetPreviewText(UpgradeContext context)
    {
        bool alreadyHasIt = context?.Player != null && context.Player.extraBallEnabled;
        return alreadyHasIt
            ? $"Extra Ball: delay updated to {extraBallDelay:0.#}s"
            : $"Extra Ball: spawns {extraBallDelay:0.#}s after serve";
    }
}