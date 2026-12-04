using System.Collections;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PaddleTracker : MonoBehaviour
{
    private float distanceFromCamera = 0.8f;
    public GameObject ball;
    [SerializeField] private BallManager enemyProjectile;
    [SerializeField] private int baseScoreGain = 100;
    private AudioManager audioManager;
    private bool isClickable;
    private bool isOnCooldown;

    [Header("Tilt Settings")]
    [SerializeField] private float maxTiltAngle = 25f;
    [SerializeField] private float tiltSensitivity = 15f;
    [SerializeField] private float tiltLerpSpeed = 10f;
    [SerializeField] private float idleThreshold = 0.05f;
    [SerializeField] private float idleTimeBeforeReturn = 0.15f;
    [SerializeField] private float returnDuration = 0.3f;

    [Header("Hit Animation")]
    [Tooltip("Child mesh/visual transform. Animated separately so it doesn't fight with the mouse-tracking/tilt logic on this object's own transform.")]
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
    private Vector3 visualRestPosition;
    private Quaternion visualRestRotation;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;

        enemyProjectile = FindFirstObjectByType<BallManager>();
        audioManager = FindFirstObjectByType<AudioManager>();

        baseRotation = transform.localRotation;
        previousMouseWorldPos = transform.position;

        if (paddleVisual != null)
        {
            visualRestPosition = paddleVisual.localPosition;
            visualRestRotation = paddleVisual.localRotation;
        }
    }

    // Update is called once per frame
    void Update()
    {
        // paddle tracks mouse position
        Vector3 mouseScreenPos = Input.mousePosition;

        mouseScreenPos.z = distanceFromCamera;

        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);

        transform.position = mouseWorldPos;

        UpdateTilt(mouseWorldPos);

        if (isClickable == false && Input.GetMouseButtonDown(0) && isOnCooldown == false)
        {
            //starts cooldown period if swung with no ball in range
            StartCoroutine(ClickCooldown());
            PlayHitAnimation();
        }
        else if (isClickable == false && Input.GetMouseButtonDown(0) && isOnCooldown == true)
        {
            Debug.Log("On cooldown!");
            // have a message display in game or visual to indicate paddle swings on cooldown
        }
        else if (isClickable == true && enemyProjectile.movingToScreen == true && Input.GetMouseButtonDown(0) && isOnCooldown == false)
        {
            // gets new random position on the table player side. the moving to enemy bool triggers the MoveTowardsEnemy method
            audioManager.PlaySFX("PaddleThwack");
            enemyProjectile.selectedPoint = Random.Range(0, enemyProjectile.playerPoint.Length);
            Debug.Log("clicked");
            isClickable = false;
            enemyProjectile.targetPoint = enemyProjectile.playerPoint[enemyProjectile.selectedPoint];
            enemyProjectile.movingToEnemy = true;
            enemyProjectile.movingToPlayer = false;
            enemyProjectile.movingToScreen = false;

            int gained = Mathf.RoundToInt((baseScoreGain + Player.Instance.scoreGain) * Player.Instance.scoreMultiplier);
            GameManager.Instance.AddScore(gained);

            PlayHitAnimation();
        }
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

            // Tilt the handle towards the direction the cursor is moving.
            // X movement tilts around the vertical (Y) axis, Y movement tilts around the horizontal (X) axis.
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

        // Complete (not just kill) any in-flight punch so paddleVisual settles back to its
        // pre-punch local transform before we start a new one from "wherever it currently is".
        hitSequence?.Kill(true);

        hitSequence = DOTween.Sequence()
            .Append(paddleVisual.DOPunchRotation(hitRotationPunch, hitDuration, hitVibrato, hitElasticity))
            .Join(paddleVisual.DOPunchPosition(Vector3.forward * hitPositionPunch, hitDuration, hitVibrato, hitElasticity));
    }

    private void OnTriggerEnter(Collider other)
    {

        Debug.Log("within range");
        // checks if ball can be hit
        isClickable = true;

    }
    private void OnTriggerExit(Collider other)
    {
        // prevents a stale click from the previous rally firing during the next countdown
        isClickable = false;
    }
    private void OnCollisionEnter(Collision collision)
    {

    }

    private IEnumerator ClickCooldown()
    {
        isOnCooldown = true;
        yield return new WaitForSeconds(2);
        isOnCooldown = false;
    }

    private void OnDestroy()
    {
        returnTween?.Kill();
        hitSequence?.Kill();
    }
}
