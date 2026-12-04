using System;
using System.Collections;
using System.Linq;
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
    public GameObject[] kugoKeyFrames;
    public GameObject KugoIdle;

    // the currently randomly selected number that correlates to a position in the list
    public int selectedPoint;

    // state bools could probably use a state manager
    public bool movingToPlayer = false;
    public bool movingToScreen = false;
    public bool movingToEnemy = false;

    public Transform enemyPos;
    public GameObject ball;

    //speed float could incrimentally increase as rally continues
    public float speed = 1f;
    public float baseSpeed;

    [Header("Arc / Bounce")]
    [Tooltip("How high the ball arcs above a straight line between two points, per leg of its flight.")]
    [SerializeField] private float arcHeight = 0.2f;

    [SerializeField] private int enemyMissChance = 0;
    [SerializeField] private int missedNum;

    private int roundsGone;

    private GameManager gameManager;

    public event Action OnBallScored;

    private MatchStart matchStart;

    private AudioManager audioManager;

    private enum BallLeg { None, Player, Enemy, Screen }

    private Coroutine moveCoroutine;
    private BallLeg currentLeg = BallLeg.None;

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

    void Update()
    {
        if (!gameManager.isRalying)
            return;

        BallLeg desiredLeg = movingToPlayer ? BallLeg.Player
            : movingToEnemy ? BallLeg.Enemy
            : movingToScreen ? BallLeg.Screen
            : BallLeg.None;

        if (desiredLeg == BallLeg.None || desiredLeg == currentLeg)
            return;

        // Flags changed to a different leg than the one currently animating (e.g. the player just
        // hit the ball while it was still mid-flight towards the screen) — interrupt and switch immediately.
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        currentLeg = desiredLeg;

        moveCoroutine = desiredLeg switch
        {
            BallLeg.Player => StartCoroutine(PlayerLeg()),
            BallLeg.Enemy => StartCoroutine(EnemyLeg()),
            BallLeg.Screen => StartCoroutine(ScreenLeg()),
            _ => null
        };
    }

    private IEnumerator ArcMove(Vector3 from, Vector3 to, float height)
    {
        float distance = Vector3.Distance(from, to);
        float duration = distance / Mathf.Max(speed, 0.01f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 pos = Vector3.Lerp(from, to, t);
            pos.y += height * Mathf.Sin(t * Mathf.PI);

            ball.transform.position = pos;

            if(Vector3.Distance(ball.transform.position, playerPoint[selectedPoint].position) <= 0.1f)
            {
                audioManager.PlaySFXRandomPitch("BallBounce", Random.Range(0.9f, 1.2f));
            }
            yield return null;
        }

        ball.transform.position = to;
    }

    private IEnumerator PlayerLeg()
    {
        yield return ArcMove(ball.transform.position, enemyPoint[selectedPoint].position, arcHeight);
        KugoIdle.SetActive(true);
        audioManager.PlaySFXRandomPitch("BallBounce", Random.Range(0.9f, 1.2f));
        foreach (GameObject kugoKeyFrame in kugoKeyFrames)
        {
            kugoKeyFrame.SetActive(false);
        }
        
        selectedPoint = UnityEngine.Random.Range(0, screenPoint.Length);
        movingToPlayer = false;
        movingToScreen = true;
        

        currentLeg = BallLeg.None;
        moveCoroutine = null;
    }

    private IEnumerator EnemyLeg()
    {
        yield return ArcMove(ball.transform.position, playerPoint[selectedPoint].position, arcHeight);
        yield return ArcMove(ball.transform.position, enemyScreenPoint[selectedPoint].position, arcHeight);

        roundsGone += 1;
        enemyMissChance = roundsGone * ((int)speed) / 2;
        if (enemyMissChance >= 100)
        {
            enemyMissChance = 100;
        }
        missedNum = UnityEngine.Random.Range(enemyMissChance, 101);

        if (missedNum == enemyMissChance)
        {
            // rally win score multi here, start new rally
            moveCoroutine = null;
            yield break;
        }

        for (int i = 0; i < kugoKeyFrames.Length; i++)
        {
            if (kugoKeyFrames[i] == null) continue;

            kugoKeyFrames[i].SetActive(i == selectedPoint);
            KugoIdle.SetActive(false);
        }
        
        audioManager.PlaySFX("PaddleThwackEnemy");
        movingToEnemy = false;
        movingToScreen = false;
        movingToPlayer = true;
        speed += .2f;

        currentLeg = BallLeg.None;
        moveCoroutine = null;
    }

    private IEnumerator ScreenLeg()
    {
        yield return ArcMove(ball.transform.position, screenPoint[selectedPoint].position, arcHeight);
        
        gameManager.lives -= 1;
        speed = baseSpeed;
        ball.transform.position = enemyPos.position;
        movingToEnemy = false;
        movingToPlayer = false;
        movingToScreen = false;
        audioManager.PlaySFX("BallMiss");
        currentLeg = BallLeg.None;
        moveCoroutine = null;

        StartCoroutine(EndOfRallyRoutine());
    }

    private IEnumerator EndOfRallyRoutine()
    {
        gameManager.CommitPendingScore();

        yield return new WaitForSeconds(2f);

        if (gameManager.HasReachedScoreTarget())
        {
            gameManager.CompleteLevel();
        }
        else if (gameManager.lives <= 0)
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

    public void OnRallyStart()
    {
        selectedPoint = UnityEngine.Random.Range(0, enemyPoint.Length);
        movingToPlayer = true;
    }
}
