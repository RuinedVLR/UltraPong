using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Represents a single physical ball's flight state and movement.
/// BallManager spawns/owns one or more of these per rally (the main ball,
/// plus an optional delayed "extra ball" granted by an upgrade).
/// </summary>
public class BallInstance : MonoBehaviour
{
    public enum Leg { None, Player, Enemy, Screen }

    public Leg CurrentLeg { get; private set; } = Leg.None;

    /// <summary>True while this ball is on its way towards the screen/player and can be swung at.</summary>
    public bool IsAwaitingPlayerHit => CurrentLeg == Leg.Screen;

    /// <summary>
    /// If true, missing this ball does NOT cost a serve and does NOT end the rally by itself —
    /// it simply disappears. Granted to every ball beyond the first one in a rally (extra balls).
    /// </summary>
    public bool IsExtra;

    public event Action<BallInstance> OnMissed;   // Player failed to hit it in time (reached screen point)
    public event Action<BallInstance> OnPlayerHit; // Player successfully swung at it

    private BallManager manager;
    private int selectedPoint;
    private float speed;
    private int roundsGone;
    private bool movingToPlayer;
    private bool movingToEnemy;
    private bool movingToScreen;

    private Coroutine moveCoroutine;

    public void Init(BallManager owner, float startSpeed, bool isExtra)
    {
        manager = owner;
        speed = startSpeed;
        IsExtra = isExtra;
    }

    public void BeginServe()
    {
        selectedPoint = UnityEngine.Random.Range(0, manager.enemyPoint.Length);
        movingToPlayer = true;
        movingToEnemy = false;
        movingToScreen = false;
        TryStartLeg(Leg.Player);
    }

    private void Update()
    {
        Leg desiredLeg = movingToPlayer ? Leg.Player
            : movingToEnemy ? Leg.Enemy
            : movingToScreen ? Leg.Screen
            : Leg.None;

        if (desiredLeg == Leg.None || desiredLeg == CurrentLeg)
            return;

        TryStartLeg(desiredLeg);
    }

    private void TryStartLeg(Leg leg)
    {
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        CurrentLeg = leg;

        moveCoroutine = leg switch
        {
            Leg.Player => StartCoroutine(PlayerLeg()),
            Leg.Enemy => StartCoroutine(EnemyLeg()),
            Leg.Screen => StartCoroutine(ScreenLeg()),
            _ => null
        };
    }

    private IEnumerator ArcMove(Vector3 from, Vector3 to, float height, float fixedDuration = -1f)
    {
        float distance = Vector3.Distance(from, to);
        float duration = fixedDuration > 0f
            ? fixedDuration * Mathf.Max(manager.baseSpeed, 0.01f) / Mathf.Max(speed, 0.01f)
            : distance / Mathf.Max(speed, 0.01f);


        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 pos = Vector3.Lerp(from, to, t);
            pos.y += height * Mathf.Sin(t * Mathf.PI);

            transform.position = pos;

            if (Vector3.Distance(manager.ball.transform.position, manager.playerPoint[selectedPoint].position) <= 0.1f)
                manager.audioManager.PlaySFXRandomPitch("BallBounce", UnityEngine.Random.Range(0.9f, 1.2f));

            yield return null;
        }

        transform.position = to;
    }

    private IEnumerator PlayerLeg()
    {
        yield return ArcMove(transform.position, manager.enemyPoint[selectedPoint].position, manager.arcHeight, manager.enemyLegDuration);

        manager.ShowKugoIdle(this);

        manager.audioManager.PlaySFXRandomPitch("BallBounce", UnityEngine.Random.Range(0.9f, 1.2f));


        selectedPoint = UnityEngine.Random.Range(0, manager.screenPoint.Length);
        movingToPlayer = false;
        movingToScreen = true;

        CurrentLeg = Leg.None;
        moveCoroutine = null;
    }

    private IEnumerator EnemyLeg()
    {

        yield return ArcMove(transform.position, manager.playerPoint[selectedPoint].position, manager.arcHeight);

        Vector3 returnPoint = selectedPoint < manager.enemyScreenPoint.Length
            ? manager.enemyScreenPoint[selectedPoint].position
            : manager.enemyPos.position;
        yield return ArcMove(transform.position, returnPoint, manager.arcHeight);

        roundsGone += 1;
        int enemyMissChance = roundsGone * ((int)speed) / 2;
        if (enemyMissChance >= 100)
            enemyMissChance = 100;

        int missedNum = UnityEngine.Random.Range(enemyMissChance, 101);

        if (missedNum == enemyMissChance)
        {
            // Enemy missed — this ball's rally segment is over (counts as a successful point, not a miss).
            moveCoroutine = null;
            CurrentLeg = Leg.None;
            OnPlayerHit?.Invoke(this);
            yield break;
        }

        manager.ShowKugoKeyFrame(selectedPoint);

        manager.audioManager.PlaySFX("PaddleThwackEnemy");
        movingToEnemy = false;
        movingToScreen = false;
        movingToPlayer = true;
        speed += .2f;

        CurrentLeg = Leg.None;
        moveCoroutine = null;
    }

    private IEnumerator ScreenLeg()
    {
        yield return ArcMove(transform.position, manager.screenPoint[selectedPoint].position, manager.arcHeight);

        movingToEnemy = false;
        movingToPlayer = false;
        movingToScreen = false;

        CurrentLeg = Leg.None;
        moveCoroutine = null;

        OnMissed?.Invoke(this);
    }

    /// <summary>Called by PaddleTracker when the player successfully swings at this ball.</summary>
    public void Hit()
    {
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        selectedPoint = UnityEngine.Random.Range(0, manager.playerPoint.Length);
        movingToEnemy = true;
        movingToPlayer = false;
        movingToScreen = false;

        TryStartLeg(Leg.Enemy);
    }

    public void ResetSpeed(float baseSpeed)
    {
        speed = baseSpeed;
        roundsGone = 0;
    }
}