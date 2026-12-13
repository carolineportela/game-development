using System.Collections;
using UnityEngine;

namespace SugarRushGirl
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(SpriteRenderer))]
    public class PlayerController : MonoBehaviour
    {
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int VelYHash = Animator.StringToHash("VelY");
        static readonly int GroundedHash = Animator.StringToHash("Grounded");
        static readonly int ClimbingHash = Animator.StringToHash("Climbing");
        static readonly int ClimbSpeedHash = Animator.StringToHash("ClimbSpeed");
        static readonly int HurtHash = Animator.StringToHash("Hurt");

        public static PlayerController Instance { get; private set; }
        public static bool GodMode { get; set; }

        [Header("Movement")]
        [SerializeField] float walkSpeed = 5f;
        [SerializeField] float runSpeed = 8.5f;
        [SerializeField] float acceleration = 70f;
        [SerializeField] float airAcceleration = 45f;

        [Header("Jump")]
        [SerializeField] float jumpForce = 13f;
        [SerializeField] float doubleJumpForce = 11.5f;
        [SerializeField] float coyoteTime = 0.1f;
        [SerializeField] float jumpBufferTime = 0.12f;
        [SerializeField, Range(0f, 1f)] float jumpCutMultiplier = 0.5f;

        [Header("Climbing")]
        [SerializeField] float climbSpeed = 4f;
        [SerializeField] LayerMask ladderLayer;

        [Header("Ground Detection")]
        [SerializeField] Transform groundCheck;
        [SerializeField] Vector2 groundCheckSize = new Vector2(0.42f, 0.08f);
        [SerializeField] LayerMask groundLayers;

        [Header("Soft Landing")]
        [SerializeField] float maxFallSpeed = 18f;
        [SerializeField] float landingRayLength = 1f;
        [SerializeField, Range(0.5f, 1f)] float landingDamping = 0.85f;

        [Header("Damage")]
        [SerializeField] float invincibleTime = 1.6f;
        [SerializeField] Vector2 knockback = new Vector2(6f, 9f);

        static readonly Vector2 LadderProbeSize = new Vector2(0.3f, 0.8f);
        const float GroundedVelocityTolerance = 0.1f;
        const float JumpGraceTime = 0.1f;
        const float HurtLockTime = 0.35f;
        const float BlinkInterval = 0.1f;

        public int Facing { get; private set; } = 1;
        public bool IsClimbing => climbing;
        public bool IsInvincible { get; private set; }

        Rigidbody2D rb;
        Animator anim;
        SpriteRenderer sr;
        Collider2D bodyCollider;
        LevelInfo level;
        MovingPlatform platform;

        float inputX, inputY;
        bool runHeld;
        bool grounded, canDoubleJump, climbing, onLadder, jumpCut;
        bool controlsEnabled = true;
        float coyoteCounter, jumpBufferCounter, justJumpedTimer, hurtLock;
        float defaultGravity, lowestAirVelocity;
        Vector3 startPosition;
        int enemyLayer;

        void Awake()
        {
            Instance = this;
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<Animator>();
            sr = GetComponent<SpriteRenderer>();
            bodyCollider = GetComponent<Collider2D>();
            defaultGravity = rb.gravityScale;
            startPosition = transform.position;
            enemyLayer = LayerMask.NameToLayer(Layers.Enemy);
            Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, false);
        }

        void Start() => level = LevelInfo.Current;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (Time.timeScale == 0f) return;

            if (controlsEnabled) ReadInput();
            else inputX = inputY = 0f;

            jumpBufferCounter -= Time.deltaTime;
            coyoteCounter = grounded ? coyoteTime : coyoteCounter - Time.deltaTime;

            if (jumpBufferCounter > 0f && controlsEnabled) TryJump();

            if (inputX > 0.01f) Facing = 1;
            else if (inputX < -0.01f) Facing = -1;
            sr.flipX = Facing < 0;

            if (level != null && transform.position.y < level.KillY) FellOff();

            UpdateAnimator();
        }

        void ReadInput()
        {
            if (SimulatedInput.Active)
            {
                inputX = SimulatedInput.X;
                inputY = SimulatedInput.Y;
                runHeld = SimulatedInput.Run;
                if (SimulatedInput.ConsumeJump()) jumpBufferCounter = jumpBufferTime;
            }
            else
            {
                inputX = Input.GetAxisRaw("Horizontal");
                inputY = Input.GetAxisRaw("Vertical");
                runHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (Input.GetButtonDown("Jump")) jumpBufferCounter = jumpBufferTime;
                if (Input.GetButtonUp("Jump") && rb.linearVelocity.y > 0f && !climbing) jumpCut = true;
            }

            bool wantsToClimb = Mathf.Abs(inputY) > 0.1f && !(grounded && inputY < 0f);
            if (onLadder && wantsToClimb && !climbing && hurtLock <= 0f) StartClimb();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            justJumpedTimer -= dt;
            CheckGround();
            onLadder = Physics2D.OverlapBox(rb.position, LadderProbeSize, 0f, ladderLayer);

            if (hurtLock > 0f)
            {
                hurtLock -= dt;
                return;
            }

            if (climbing && UpdateClimb()) return;

            Vector2 v = rb.linearVelocity;
            Vector2 platformVelocity = platform != null ? platform.Velocity : Vector2.zero;
            float targetSpeed = inputX * (runHeld ? runSpeed : walkSpeed) + platformVelocity.x;
            v.x = Mathf.MoveTowards(v.x, targetSpeed, (grounded ? acceleration : airAcceleration) * dt);

            if (platform != null && justJumpedTimer <= 0f) v.y = platformVelocity.y;

            if (jumpCut)
            {
                if (v.y > 0f) v.y *= jumpCutMultiplier;
                jumpCut = false;
            }

            if (!grounded) v.y = ApplyAirPhysics(v.y);
            rb.linearVelocity = v;
        }

        float ApplyAirPhysics(float vy)
        {
            lowestAirVelocity = Mathf.Min(lowestAirVelocity, vy);
            if (vy < -8f)
            {
                RaycastHit2D hit = Physics2D.Raycast(groundCheck.position, Vector2.down, landingRayLength, groundLayers);
                if (hit.collider != null) vy *= landingDamping;
            }
            return Mathf.Max(vy, -maxFallSpeed);
        }

        void CheckGround()
        {
            bool wasGrounded = grounded;
            Collider2D hit = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayers);
            platform = hit != null ? hit.GetComponent<MovingPlatform>() : null;
            float relativeVy = rb.linearVelocity.y - (platform != null ? platform.Velocity.y : 0f);
            grounded = hit != null && relativeVy <= GroundedVelocityTolerance && justJumpedTimer <= 0f;
            if (!grounded) platform = null;

            if (!grounded) return;
            canDoubleJump = true;
            if (!wasGrounded) OnLand();
        }

        void OnLand()
        {
            if (lowestAirVelocity < -9f) SparkleFX.Dust(groundCheck.position, 5);
            lowestAirVelocity = 0f;
        }

        void TryJump()
        {
            if (climbing)
            {
                StopClimb(false);
                DoJump(jumpForce * 0.85f, Sfx.Jump);
            }
            else if (coyoteCounter > 0f)
            {
                coyoteCounter = 0f;
                DoJump(jumpForce, Sfx.Jump);
            }
            else if (canDoubleJump && GameManager.Instance.HasDoubleJump)
            {
                canDoubleJump = false;
                DoJump(doubleJumpForce, Sfx.DoubleJump);
                SparkleFX.Burst(groundCheck.position, new Color(1f, 0.6f, 0.85f), 6);
            }
        }

        void DoJump(float force, string sfx)
        {
            jumpBufferCounter = 0f;
            justJumpedTimer = JumpGraceTime;
            grounded = false;
            platform = null;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
            AudioManager.Instance.Play(sfx);
        }

        public void Bounce(float force)
        {
            StopClimb(false);
            justJumpedTimer = JumpGraceTime;
            canDoubleJump = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
            AudioManager.Instance.Play(Sfx.Bounce);
        }

        bool UpdateClimb()
        {
            if (!onLadder)
            {
                StopClimb(inputY > 0f);
                return false;
            }

            rb.linearVelocity = new Vector2(inputX * walkSpeed * 0.5f, inputY * climbSpeed);
            if (grounded && inputY < 0f) StopClimb(false);
            return true;
        }

        void StartClimb()
        {
            climbing = true;
            canDoubleJump = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            Vector3 p = transform.position;
            transform.position = new Vector3(Mathf.Floor(p.x) + 0.5f, p.y, p.z);
        }

        void StopClimb(bool hopAtTop)
        {
            if (!climbing) return;
            climbing = false;
            rb.gravityScale = defaultGravity;
            if (hopAtTop) rb.linearVelocity = new Vector2(rb.linearVelocity.x, 5f);
        }

        public void TakeDamage(Vector2 source)
        {
            if (IsInvincible || !controlsEnabled || GodMode) return;

            GameManager.Instance.LoseLife();
            AudioManager.Instance.Play(Sfx.Hurt, 0f);
            anim.SetTrigger(HurtHash);
            StopClimb(false);
            CameraFollow.Shake(0.25f, 0.18f);

            if (GameManager.Instance.Lives <= 0)
            {
                StartCoroutine(DieRoutine());
                return;
            }

            float dir = Mathf.Sign(transform.position.x - source.x);
            if (Mathf.Approximately(dir, 0f)) dir = -Facing;
            rb.linearVelocity = new Vector2(dir * knockback.x, knockback.y);
            hurtLock = HurtLockTime;
            StartCoroutine(InvincibilityRoutine());
        }

        void FellOff()
        {
            if (!controlsEnabled) return;
            if (GodMode)
            {
                Respawn();
                return;
            }

            AudioManager.Instance.Play(Sfx.Fall, 0f);
            GameManager.Instance.LoseLife();
            if (GameManager.Instance.Lives <= 0)
            {
                StartCoroutine(DieRoutine());
                return;
            }
            Respawn();
            StartCoroutine(InvincibilityRoutine());
        }

        void Respawn()
        {
            var gm = GameManager.Instance;
            Teleport(gm.HasCheckpoint ? gm.CheckpointPosition : startPosition);
            StopClimb(false);
        }

        public void Teleport(Vector3 position)
        {
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            CameraFollow.SnapNow();
        }

        public void Celebrate()
        {
            controlsEnabled = false;
            StopClimb(false);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        IEnumerator InvincibilityRoutine()
        {
            IsInvincible = true;
            Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, true);
            var wait = new WaitForSeconds(BlinkInterval);
            for (float t = 0f; t < invincibleTime; t += BlinkInterval)
            {
                sr.enabled = !sr.enabled;
                yield return wait;
            }
            sr.enabled = true;
            Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, false);
            IsInvincible = false;
        }

        IEnumerator DieRoutine()
        {
            controlsEnabled = false;
            bodyCollider.enabled = false;
            rb.linearVelocity = new Vector2(0f, 10f);
            AudioManager.Instance.StopMusic();
            yield return new WaitForSeconds(1.6f);
            GameManager.Instance.GameOver();
        }

        void OnCollisionEnter2D(Collision2D collision) => HandleEnemyContact(collision);
        void OnCollisionStay2D(Collision2D collision) => HandleEnemyContact(collision);

        void HandleEnemyContact(Collision2D collision)
        {
            if (!collision.collider.CompareTag(Tags.Enemy)) return;
            if (!collision.collider.TryGetComponent(out EnemyPatrol enemy) || enemy.IsDead) return;

            if (IsStomping(collision))
            {
                enemy.Stomp();
                GameManager.Instance.AddStomp();
                canDoubleJump = true;
                justJumpedTimer = JumpGraceTime;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.8f);
            }
            else
            {
                TakeDamage(collision.transform.position);
            }
        }

        bool IsStomping(Collision2D collision)
        {
            if (rb.linearVelocity.y > 0.5f) return false;
            if (rb.position.y > collision.collider.bounds.center.y + 0.25f) return true;
            for (int i = 0; i < collision.contactCount; i++)
                if (collision.GetContact(i).normal.y > 0.5f) return true;
            return false;
        }

        void OnTriggerEnter2D(Collider2D other) => HandleHazard(other);
        void OnTriggerStay2D(Collider2D other) => HandleHazard(other);

        void HandleHazard(Collider2D other)
        {
            if (other.CompareTag(Tags.Hazard)) TakeDamage(other.ClosestPoint(transform.position));
            else if (other.CompareTag(Tags.Enemy) && other.TryGetComponent(out GhostEnemy _)) TakeDamage(other.transform.position);
        }

        void UpdateAnimator()
        {
            float platformVx = platform != null ? platform.Velocity.x : 0f;
            bool moving = Mathf.Abs(inputY) > 0.1f || Mathf.Abs(inputX) > 0.1f;
            anim.SetFloat(SpeedHash, climbing ? 0f : Mathf.Abs(rb.linearVelocity.x - platformVx));
            anim.SetFloat(VelYHash, rb.linearVelocity.y);
            anim.SetBool(GroundedHash, grounded);
            anim.SetBool(ClimbingHash, climbing);
            anim.SetFloat(ClimbSpeedHash, moving ? 1f : 0f);
        }

        void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
            Gizmos.DrawLine(groundCheck.position, groundCheck.position + Vector3.down * landingRayLength);
        }
    }
}
