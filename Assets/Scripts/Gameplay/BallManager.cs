using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class BallManager : MonoBehaviour
{
    public static BallManager Instance { get; private set; }
    

    //collection of positions that will be randomly selected depending on which state the rally is in
    public Transform[] enemyPoint;
    public Transform[] playerPoint;
    public Transform[] screenPoint;
    public Transform[] enemyScreenPoint;
    public Transform targetPoint;


    [Header("Kugo 3D model animation")]
    [Tooltip("One pose per playerPoint index; the pose matching the ball's target is shown when the enemy hits.")]
    public GameObject[] kugoKeyFrames;
    public GameObject KugoIdle;

    // the currently randomly selected number that correlates to a position in the list
    public int selectedPoint;

    // state bools could probably use a state manager
    public bool movingToPlayer = false;
    public bool movingToScreen = false;
    public bool movingToEnemy = false;


    public Transform enemyPos;
    public GameObject ball; // the primary ball's visual GameObject (must have a BallInstance component)
    [SerializeField] private GameObject ballPrefab; // used to spawn extra balls

    public float speed = 1f;
    public float baseSpeed;

    [Header("Arc / Bounce")]
    [Tooltip("How high the ball arcs above a straight line between two points, per leg of its flight.")]
    public float arcHeight = 0.2f;

    [Tooltip("Fixed flight time (seconds, at base speed) of the ball towards the enemy points, regardless of distance. Scales down as speed increases. 0 = distance-based.")]
    public float enemyLegDuration = 1f;



    public event Action OnBallScored;

    private GameManager gameManager;
    private MatchStart matchStart;

    private readonly List<BallInstance> activeBalls = new();
    private Coroutine extraBallRoutine;
    private AudioManager audioManager;

    private enum BallLeg { None, Player, Enemy, Screen }

    private Coroutine moveCoroutine;
    private BallLeg currentLeg = BallLeg.None;
    private readonly List<BallInstance> activeBalls = new();
    private Coroutine extraBallRoutine;


    void Start()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);
        }
        
        gameManager = GameManager.Instance;
        matchStart = FindFirstObjectByType<MatchStart>();
        audioManager = FindFirstObjectByType<AudioManager>();

        if (matchStart == null)
            Debug.LogError("BallManager could not find a MatchStart in the scene.");

        speed = baseSpeed;

        
    }

    public void OnRallyStart()
    {
        CancelExtraBallRoutine();
        ClearActiveBalls();

        BallInstance mainBall = SpawnBall(ball, isExtra: false);
        mainBall.transform.position = enemyPos.position;
        mainBall.ResetSpeed(baseSpeed);
        mainBall.BeginServe();

        if (Player.Instance != null && Player.Instance.extraBallEnabled)
            extraBallRoutine = StartCoroutine(SpawnExtraBallAfterDelay(Player.Instance.extraBallDelay));
    }

    private IEnumerator SpawnExtraBallAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!gameManager.isRalying)
            yield break;

        if (ballPrefab == null)
        {
            Debug.LogWarning("BallManager: extra ball upgrade is active but no ballPrefab is assigned.");

            yield break;
        }

        GameObject extraObj = Instantiate(ballPrefab);
        BallInstance extraBall = SpawnBall(extraObj, isExtra: true);
        extraBall.transform.position = enemyPos.position;
        extraBall.ResetSpeed(speed); // match current rally speed so it doesn't feel out of place
        extraBall.BeginServe();

        extraBallRoutine = null;



    }

    public void ShowKugoIdle(BallInstance caller = null)
    {
        foreach (var b in activeBalls)
        {
            if (b != null && b != caller && b.CurrentLeg == BallInstance.Leg.Player)
                return;
        }



        if (KugoIdle != null)
            KugoIdle.SetActive(true);

        if (kugoKeyFrames == null)
            return;

        foreach (GameObject keyFrame in kugoKeyFrames)
        {
            if (keyFrame != null)
                keyFrame.SetActive(false);
        }
    }

    public void ShowKugoKeyFrame(int index)
    {
        if (kugoKeyFrames == null)
            return;

        for (int i = 0; i < kugoKeyFrames.Length; i++)
        {
            if (kugoKeyFrames[i] != null)
                kugoKeyFrames[i].SetActive(i == index);
        }

        if (KugoIdle != null)
            KugoIdle.SetActive(false);
    }

    private BallInstance SpawnBall(GameObject ballObj, bool isExtra)
    {
        BallInstance instance = ballObj.GetComponent<BallInstance>();
        if (instance == null)
            instance = ballObj.AddComponent<BallInstance>();

        instance.Init(this, isExtra ? speed : baseSpeed, isExtra);
        instance.OnMissed += HandleBallMissed;
        instance.OnPlayerHit += HandleEnemyMissed;

        activeBalls.Add(instance);
        return instance;
    }

    /// <summary>Called by PaddleTracker: attempts to hit whichever active ball is currently awaiting a swing.</summary>
    public bool TryHit(BallInstance specificBall = null)
    {
        BallInstance target = specificBall;

        if (target == null)
        {
            foreach (var b in activeBalls)
            {
                if (b.IsAwaitingPlayerHit)
                {
                    target = b;
                    break;
                }
            }
        }

        if (target == null || !target.IsAwaitingPlayerHit)
            return false;

        target.Hit();
        return true;
    }

    private void HandleEnemyMissed(BallInstance instance)
    {
        // Enemy failed to return the ball — this counts as the ball being "resolved" successfully.
        // Nothing special happens here beyond letting it continue its normal flight loop (handled inside BallInstance).
    }

    private void HandleBallMissed(BallInstance instance)
    {
        instance.OnMissed -= HandleBallMissed;
        instance.OnPlayerHit -= HandleEnemyMissed;
        activeBalls.Remove(instance);

        if (instance.IsExtra)
        {
            // Extra balls simply vanish on a miss: no serve lost by itself.
            Destroy(instance.gameObject);

            // If another ball (e.g. the main ball) is still in play, the rally keeps going.
            if (activeBalls.Count > 0)
                return;

            // No balls left in play at all - the main ball must have already been missed earlier,
            // so this costs a serve and ends the rally.
            CancelExtraBallRoutine();
            ClearActiveBalls();

            gameManager.serves -= 1;
            speed = baseSpeed;
            ball.transform.position = enemyPos.position;
            audioManager.PlaySFX("BallMiss");

            StartCoroutine(EndOfRallyRoutine());
            return;
        }

        // The main ball was missed. If another ball (e.g. the extra ball from the "second ball"
        // upgrade) is still in play, the rally continues regardless of which ball was missed -
        // only reset the main ball's position so it's ready for when it's needed again.
        if (activeBalls.Count > 0)
        {
            speed = baseSpeed;
            ball.transform.position = enemyPos.position;
            return;
        }

        // No balls left in play at all - this costs a serve and ends the rally.

        CancelExtraBallRoutine();
        ClearActiveBalls();

        gameManager.serves -= 1;
        speed = baseSpeed;
        ball.transform.position = enemyPos.position;
        audioManager.PlaySFX("BallMiss");


        StartCoroutine(EndOfRallyRoutine());
    }

    private void CancelExtraBallRoutine()
    {
        if (extraBallRoutine != null)
        {
            StopCoroutine(extraBallRoutine);
            extraBallRoutine = null;
        }
    }

    private void ClearActiveBalls()
    {
        for (int i = activeBalls.Count - 1; i >= 0; i--)
        {
            var b = activeBalls[i];
            if (b == null)
                continue;

            b.OnMissed -= HandleBallMissed;
            b.OnPlayerHit -= HandleEnemyMissed;

            if (b.gameObject != ball)
                Destroy(b.gameObject);
        }

        activeBalls.Clear();
    }

    private IEnumerator EndOfRallyRoutine()
    {
        gameManager.CommitPendingScore();

        yield return new WaitForSeconds(2f);

        if (gameManager.HasReachedScoreTarget())
        {
            gameManager.CompleteLevel();
        }
        else if (gameManager.serves <= 0)
        {
            OnBallScored?.Invoke();
        }
        else
        {
            if (matchStart != null)
                matchStart.StartCoroutine(matchStart.WaitForStart());
            else
                Debug.LogError("BallManager cannot restart the rally: matchStart reference is missing.");
        }
    }
}
