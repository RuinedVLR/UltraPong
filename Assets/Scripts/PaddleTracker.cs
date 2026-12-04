using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class PaddleTracker : MonoBehaviour
{
    private float distanceFromCamera = 0.8f;
    [SerializeField] private int baseScoreGain = 100;

    private AudioManager audioManager;

    private bool isOnCooldown;

    private readonly HashSet<BallInstance> ballsInRange = new();

    [Header("Tilt Settings")]
    [SerializeField] private float maxTiltAngle = 25f;
    [SerializeField] private float tiltSensitivity = 15f;
    [SerializeField] private float tiltLerpSpeed = 10f;
    [SerializeField] private float idleThreshold = 0.05f;
    [SerializeField] private float idleTimeBeforeReturn = 0.15f;
    [SerializeField] private float returnDuration = 0.3f;

    [Header("Hit Animation")]
    [SerializeField] private Transform paddleVisual;
    [SerializeField] private float hitDuration = 0.25f;
    [SerializeField] private Vector3 hitRotationPunch = new Vector3(-35f, 0f, 0f);
    [SerializeField] private float hitPositionPunch = 0.15f;
    [SerializeField] private int hitVibrato = 8;
    [SerializeField] private float hitElasticity = 0.8f;

    private Quaternion baseRotation;
    private Vector3 previousMouseWorldPos;
    private float idleTimer;
    private bool isReturning;
    private Tween returnTween;
    private DG.Tweening.Sequence hitSequence;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;

        audioManager = FindFirstObjectByType<AudioManager>();


        baseRotation = transform.localRotation;
        previousMouseWorldPos = transform.position;
    }

    void Update()
    {
        Vector3 mouseScreenPos = Input.mousePosition;
        mouseScreenPos.z = distanceFromCamera;

        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        transform.position = mouseWorldPos;

        UpdateTilt(mouseWorldPos);

        bool hasClickableBall = TryGetClickableBall(out BallInstance clickableBall);

        if (!hasClickableBall && Input.GetMouseButtonDown(0) && !isOnCooldown)
        {
            StartCoroutine(ClickCooldown());
            PlayHitAnimation();
        }
        else if (!hasClickableBall && Input.GetMouseButtonDown(0) && isOnCooldown)
        {
            Debug.Log("On cooldown!");
        }
        else if (hasClickableBall && Input.GetMouseButtonDown(0) && !isOnCooldown)
        {
            if (BallManager.Instance.TryHit(clickableBall))
            {
                audioManager.PlaySFX("PaddleThwack");
                int gained = Mathf.RoundToInt((baseScoreGain + Player.Instance.scoreGain) * Player.Instance.scoreMultiplier);
                GameManager.Instance.AddScore(gained);
                PlayHitAnimation();
            }

        }
    }

    private bool TryGetClickableBall(out BallInstance ball)
    {
        ball = null;

        foreach (var b in ballsInRange)
        {
            if (b != null && b.IsAwaitingPlayerHit)
            {
                ball = b;
                return true;
            }
        }

        return false;
    }

    private void UpdateTilt(Vector3 currentMouseWorldPos)
    {
        Vector3 delta = (currentMouseWorldPos - previousMouseWorldPos) / Time.deltaTime;
        previousMouseWorldPos = currentMouseWorldPos;

        if (delta.magnitude > idleThreshold)
        {
            idleTimer = 0f;

            if (isReturning)
            {
                returnTween?.Kill();
                isReturning = false;
            }

            float tiltY = Mathf.Clamp(delta.x * tiltSensitivity, -maxTiltAngle, maxTiltAngle);
            float tiltX = Mathf.Clamp(-delta.y * tiltSensitivity, -maxTiltAngle, maxTiltAngle);

            Quaternion targetRotation = baseRotation * Quaternion.Euler(tiltX, tiltY, 0f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, Time.deltaTime * tiltLerpSpeed);
        }
        else
        {
            idleTimer += Time.deltaTime;

            if (!isReturning && idleTimer >= idleTimeBeforeReturn)
            {
                isReturning = true;
                returnTween = transform.DOLocalRotateQuaternion(baseRotation, returnDuration)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() => isReturning = false);
            }
        }
    }

    private void PlayHitAnimation()
    {
        if (paddleVisual == null)
            return;

        hitSequence?.Kill(true);

        hitSequence = DOTween.Sequence()
            .Append(paddleVisual.DOPunchRotation(hitRotationPunch, hitDuration, hitVibrato, hitElasticity))
            .Join(paddleVisual.DOPunchPosition(Vector3.forward * hitPositionPunch, hitDuration, hitVibrato, hitElasticity));
    }

    private void OnTriggerEnter(Collider other)
    {
        BallInstance b = other.GetComponent<BallInstance>();
        if (b != null)
            ballsInRange.Add(b);
    }

    private void OnTriggerExit(Collider other)
    {
        BallInstance b = other.GetComponent<BallInstance>();
        if (b != null)
            ballsInRange.Remove(b);
    }

    private IEnumerator ClickCooldown()
    {
        isOnCooldown = true;
        yield return new WaitForSeconds(0.3f);
        isOnCooldown = false;
    }
}
