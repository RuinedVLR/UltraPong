using UnityEngine;

public class Player : MonoBehaviour
{
    public static Player Instance { get; private set; }

    // Bonus score-per-hit granted by upgrades only. Starts at 0 — the base 100 pts/hit
    public int scoreGain = 0;
    public float scoreMultiplier = 1.0f;

    // Bonus serves granted by upgrades only. Starts at 0 — base serve count is 3.
    public int serveBonus = 0;
    public int comboBonusScore = 0; // Bonus points granted every 5 consecutive hits in one rally.

    public bool extraBallEnabled = false;
    public float extraBallDelay = 1.5f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
