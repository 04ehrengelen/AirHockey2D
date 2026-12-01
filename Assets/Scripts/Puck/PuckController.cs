using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PuckController : MonoBehaviour
{
    [Header("Puck Settings")]
    public float startSpeed = 4f;
    public float maxSpeed = 9f;

    [Header("Random Spawn")]
    public float minSpawnX = 0.8f;
    public float maxSpawnX = 2.5f;
    public float minSpawnY = -1.5f;
    public float maxSpawnY = 1.5f;

    [Header("Anti Stuck Settings")]
    public float horizontalMovementTimeout = 2.5f;
    public float minimumVerticalSpeed = 0.35f;

    [Header("Corner Recovery")]
    public float stuckCheckInterval = 1.5f;
    public float minimumMovementDistance = 0.08f;

    [Header("AI Corner Detection")]
    public Transform aiPaddle;
    public float cornerDistance = 0.8f;
    public float wallDistance = 0.7f;
    public float escapeForce = 5f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private TrailRenderer trailRenderer;
    private ArcadeSfxManager sfxManager;
    private GameJuiceController juiceController;

    private bool isStopped = false;
    private bool isResetting = false;
    private Coroutine relaunchCoroutine;

    private float horizontalTimer;
    private float stuckTimer;

    private Vector2 lastCheckedPosition;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        SetupTrail();
    }

    private void Start()
    {
        sfxManager = FindObjectOfType<ArcadeSfxManager>();
        juiceController = FindObjectOfType<GameJuiceController>();
        ResetAndLaunch();
        lastCheckedPosition = rb.position;
    }

    public bool IsResetting()
    {
        return isResetting || isStopped;
    }

    public void HideAndRelaunchAfterDelay(float delay)
    {
        if (relaunchCoroutine != null)
            StopCoroutine(relaunchCoroutine);
        relaunchCoroutine = StartCoroutine(GoalResetRoutine(delay));
    }

    private IEnumerator GoalResetRoutine(float delay)
    {
        isResetting = true;
        isStopped = true;

        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = false;

        if (spriteRenderer != null)
            spriteRenderer.enabled = false;

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
        }

        yield return new WaitForSeconds(delay);

        relaunchCoroutine = null;
        ResetAndLaunch();
    }

    public void ResetAndLaunch()
    {
        isResetting = false;
        isStopped = false;

        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;

        horizontalTimer = 0f;
        stuckTimer = 0f;

        bool spawnOnPlayerSide = Random.value < 0.5f;

        float spawnX = Random.Range(minSpawnX, maxSpawnX);

        if (spawnOnPlayerSide)
            spawnX = -spawnX;

        float spawnY = Random.Range(minSpawnY, maxSpawnY);

        Vector2 spawnPosition = new Vector2(spawnX, spawnY);

        transform.position = spawnPosition;
        rb.position = spawnPosition;
        rb.simulated = true;

        if (spriteRenderer != null)
            spriteRenderer.enabled = true;

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = true;
        }

        float directionX = spawnOnPlayerSide ? 1f : -1f;
        float directionY = Random.Range(-0.5f, 0.5f);

        Vector2 direction =
            new Vector2(directionX, directionY).normalized;

        rb.velocity = direction * startSpeed;

        lastCheckedPosition = spawnPosition;

        Debug.Log(
            "Puck spawn: " +
            (spawnOnPlayerSide ? "Player Side" : "AI Side")
        );
    }

    public void StopPuck()
    {
        if (relaunchCoroutine != null)
        {
            StopCoroutine(relaunchCoroutine);
            relaunchCoroutine = null;
        }

        isResetting = false;
        isStopped = true;

        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;

        rb.simulated = false;

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
        }

        Debug.Log("Permainan selesai. Puck benar-benar dihentikan.");
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isStopped || isResetting)
            return;

        if (sfxManager == null)
            sfxManager = FindObjectOfType<ArcadeSfxManager>();
        if (juiceController == null)
            juiceController = FindObjectOfType<GameJuiceController>();

        float impactSpeed = collision.relativeVelocity.magnitude;
        Vector2 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : rb.position;

        bool hitPaddle = collision.gameObject.GetComponent<HandTrackingReceiver>() != null ||
                         collision.gameObject.GetComponent<HandTrackingReceiverP2>() != null ||
                         collision.gameObject.GetComponent<AIController>() != null;

        if (sfxManager != null)
        {
            if (hitPaddle)
                sfxManager.PlayPaddleHit(impactSpeed);
            else
                sfxManager.PlayWallHit(impactSpeed);
        }

        if (juiceController != null && impactSpeed > 1.5f)
            juiceController.SpawnHitSparks(hitPoint, impactSpeed);
    }

    private void SetupTrail()
    {
        trailRenderer = GetComponent<TrailRenderer>();
        if (trailRenderer == null)
            trailRenderer = gameObject.AddComponent<TrailRenderer>();

        trailRenderer.time = 0.16f;
        trailRenderer.startWidth = 0.28f;
        trailRenderer.endWidth = 0.02f;
        trailRenderer.minVertexDistance = 0.04f;
        trailRenderer.sortingOrder = 3;

        if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            trailRenderer.sharedMaterial = spriteRenderer.sharedMaterial;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.95f, 0.98f, 1f), 0f),
                new GradientColorKey(new Color(0f, 0.90f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.42f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        trailRenderer.colorGradient = grad;
    }

    private void FixedUpdate()
    {
        if (isStopped)
            return;

        if (rb.velocity.magnitude > maxSpeed)
        {
            rb.velocity = rb.velocity.normalized * maxSpeed;
        }

        CheckAICornerTrap();
        CheckHorizontalMovement();
        CheckStuckMovement();
    }

    // Mendeteksi puck yang terus bergerak horizontal
    private void CheckHorizontalMovement()
    {
        Vector2 velocity = rb.velocity;

        if (Mathf.Abs(velocity.x) > 0.5f &&
            Mathf.Abs(velocity.y) < minimumVerticalSpeed)
        {
            horizontalTimer += Time.fixedDeltaTime;

            if (horizontalTimer >= horizontalMovementTimeout)
            {
                AddVerticalDirection();

                horizontalTimer = 0f;

                Debug.Log("Puck mendapatkan arah pantulan otomatis.");
            }
        }
        else
        {
            horizontalTimer = 0f;
        }
    }

    // Mendeteksi puck yang berhenti atau tersangkut
    private void CheckStuckMovement()
    {
        stuckTimer += Time.fixedDeltaTime;

        if (stuckTimer >= stuckCheckInterval)
        {
            float distance = Vector2.Distance(
                rb.position,
                lastCheckedPosition
            );

            if (distance < minimumMovementDistance)
            {
                RecoverFromStuck();
            }

            lastCheckedPosition = rb.position;
            stuckTimer = 0f;
        }
    }

    // Memberikan arah diagonal ketika gerakan terlalu horizontal
    private void AddVerticalDirection()
    {
        float verticalDirection;

        if (Mathf.Abs(rb.position.y) > 0.2f)
        {
            verticalDirection = rb.position.y > 0f ? -1f : 1f;
        }
        else
        {
            verticalDirection = Random.value < 0.5f ? -1f : 1f;
        }

        float horizontalDirection = Mathf.Sign(rb.velocity.x);

        Vector2 newDirection = new Vector2(
            horizontalDirection,
            verticalDirection * 0.45f
        ).normalized;

        rb.velocity = newDirection *
            Mathf.Max(rb.velocity.magnitude, startSpeed);
    }

    private void CheckAICornerTrap()
    {
        if (aiPaddle == null)
            return;

        float distanceToAI = Vector2.Distance(
            rb.position,
            aiPaddle.position
        );

        bool nearRightWall = rb.position.x > 3.5f;

        bool nearTopWall = rb.position.y > 1.7f;
        bool nearBottomWall = rb.position.y < -1.7f;

        bool nearCorner = nearTopWall || nearBottomWall;

        if (distanceToAI < cornerDistance &&
            nearRightWall && nearCorner)
        {
            float escapeY = nearTopWall ? -1f : 1f;

            Vector2 escapeDirection = new Vector2(
                -1f,
                escapeY
            ).normalized;

            rb.velocity = escapeDirection * escapeForce;

            Debug.Log("Puck terjepit AI di sudut! Escape aktif.");

            horizontalTimer = 0f;
            stuckTimer = 0f;
            lastCheckedPosition = rb.position;
        }
    }

    // Mendorong puck keluar dari posisi yang tersangkut
    private void RecoverFromStuck()
    {
        Vector2 directionToCenter = -rb.position;

        if (directionToCenter.sqrMagnitude < 0.01f)
        {
            directionToCenter = Random.insideUnitCircle;
        }

        directionToCenter.y +=
            Random.value < 0.5f ? -0.5f : 0.5f;

        directionToCenter.Normalize();

        rb.velocity = directionToCenter *
            Mathf.Max(rb.velocity.magnitude, startSpeed);

        horizontalTimer = 0f;

        Debug.Log("Puck tersangkut! Posisi gerak dipulihkan otomatis.");
    }
}