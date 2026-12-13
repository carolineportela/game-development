using System.Collections;
using UnityEngine;

/// <summary>
/// Controla a Lila: andar, correr, pular (com coyote time, buffer e pulo duplo),
/// escalar escadas, receber dano, cair em buracos e atualizar o Animator.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }
    /// <summary>Usado apenas pelo modo de captura automática de telas (-autoshot).</summary>
    public static bool GodMode;

    [Header("Movimento")]
    public float walkSpeed = 5f;
    public float runSpeed = 8.5f;
    public float acceleration = 70f;
    public float airAcceleration = 45f;

    [Header("Pulo")]
    public float jumpForce = 13f;
    public float doubleJumpForce = 11.5f;
    [Tooltip("Tempo extra para pular depois de sair da beirada")]
    public float coyoteTime = 0.1f;
    [Tooltip("Guarda o aperto do pulo por alguns instantes antes de tocar o chão")]
    public float jumpBufferTime = 0.12f;
    [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;

    [Header("Escalada")]
    public float climbSpeed = 4f;
    public LayerMask ladderLayer;

    [Header("Detecção de chão (zona de impacto nos pés)")]
    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.42f, 0.08f);
    public LayerMask groundLayers;

    [Header("Aterrissagem suave (Raycast2D)")]
    public float maxFallSpeed = 18f;
    public float landingRayLength = 1.0f;
    [Range(0.5f, 1f)] public float landingDamping = 0.85f;

    [Header("Dano")]
    public float invincibleTime = 1.6f;
    public Vector2 knockback = new Vector2(6f, 9f);

    public int Facing { get; private set; } = 1;
    public bool IsInvincible => invincible;

    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    Collider2D bodyCollider;
    LevelInfo level;
    MovingPlatform platform;

    float inputX, inputY;
    bool runHeld;
    bool grounded, wasGrounded;
    float coyoteCounter, jumpBufferCounter, justJumpedTimer, hurtLock;
    bool canDoubleJump, climbing, onLadder, jumpCut;
    bool controlsEnabled = true, invincible;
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
        enemyLayer = LayerMask.NameToLayer("Enemy");
        // garante que a colisão com inimigos não ficou desligada de uma cena anterior
        Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, false);
    }

    void Start()
    {
        level = LevelInfo.Current;
    }

    // ---------------- Leitura de entrada (a cada quadro) ----------------
    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (controlsEnabled)
        {
            if (SimulatedInput.Active)
            {
                // entrada simulada pelo teste automático (-autotest)
                inputX = SimulatedInput.X; inputY = SimulatedInput.Y; runHeld = SimulatedInput.Run;
                if (SimulatedInput.ConsumeJump()) jumpBufferCounter = jumpBufferTime;
            }
            else
            {
                inputX = Input.GetAxisRaw("Horizontal");   // -1 (esquerda), 0, 1 (direita)
                inputY = Input.GetAxisRaw("Vertical");
                runHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

                if (Input.GetButtonDown("Jump")) jumpBufferCounter = jumpBufferTime;
                if (Input.GetButtonUp("Jump") && rb.linearVelocity.y > 0f && !climbing) jumpCut = true;
            }

            if (onLadder && Mathf.Abs(inputY) > 0.1f && !climbing && hurtLock <= 0f && !(grounded && inputY < 0f))
                StartClimb();
        }
        else
        {
            inputX = inputY = 0f;
        }

        jumpBufferCounter -= Time.deltaTime;
        coyoteCounter = grounded ? coyoteTime : coyoteCounter - Time.deltaTime;

        if (jumpBufferCounter > 0f && controlsEnabled) TryJump();

        if (inputX > 0.01f) Facing = 1;
        else if (inputX < -0.01f) Facing = -1;
        sr.flipX = Facing < 0;

        if (level != null && transform.position.y < level.killY) FellOff();

        UpdateAnimator();
    }

    // ---------------- Física (passo fixo) ----------------
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        justJumpedTimer -= dt;
        CheckGround();
        onLadder = Physics2D.OverlapBox(rb.position, new Vector2(0.3f, 0.8f), 0f, ladderLayer);

        if (hurtLock > 0f) { hurtLock -= dt; return; }   // empurrão do dano: sem controle

        if (climbing)
        {
            if (!onLadder) { StopClimb(inputY > 0f); }
            else
            {
                rb.linearVelocity = new Vector2(inputX * walkSpeed * 0.5f, inputY * climbSpeed);
                if (grounded && inputY < 0f) StopClimb(false);
                return;
            }
        }

        Vector2 v = rb.linearVelocity;
        float target = inputX * (runHeld ? runSpeed : walkSpeed);
        Vector2 platformVel = platform != null ? platform.Velocity : Vector2.zero;
        float accel = grounded ? acceleration : airAcceleration;
        v.x = Mathf.MoveTowards(v.x, target + platformVel.x, accel * dt);

        // em cima de plataforma móvel: acompanha o movimento vertical dela
        if (platform != null && justJumpedTimer <= 0f) v.y = platformVel.y;

        // pulo variável: soltar o botão corta a subida
        if (jumpCut) { if (v.y > 0f) v.y *= jumpCutMultiplier; jumpCut = false; }

        if (!grounded)
        {
            lowestAirVelocity = Mathf.Min(lowestAirVelocity, v.y);
            // zona de amortecimento: um Raycast2D para baixo detecta o chão chegando
            // e reduz a velocidade de queda para uma aterrissagem mais suave
            if (v.y < -8f)
            {
                RaycastHit2D hit = Physics2D.Raycast(groundCheck.position, Vector2.down, landingRayLength, groundLayers);
                if (hit.collider != null) v.y *= landingDamping;
            }
            v.y = Mathf.Max(v.y, -maxFallSpeed);
        }

        rb.linearVelocity = v;
    }

    void CheckGround()
    {
        wasGrounded = grounded;
        Collider2D hit = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayers);
        platform = hit != null ? hit.GetComponent<MovingPlatform>() : null;
        float relativeVy = rb.linearVelocity.y - (platform != null ? platform.Velocity.y : 0f);
        grounded = hit != null && relativeVy <= 0.1f && justJumpedTimer <= 0f;
        if (!grounded) platform = null;

        if (grounded)
        {
            canDoubleJump = true;
            if (!wasGrounded) OnLand();
        }
    }

    void OnLand()
    {
        if (lowestAirVelocity < -9f) SparkleFX.Dust(groundCheck.position, 5);
        lowestAirVelocity = 0f;
    }

    // ---------------- Pulo ----------------
    void TryJump()
    {
        if (climbing)
        {
            StopClimb(false);
            DoJump(jumpForce * 0.85f, "jump");
        }
        else if (coyoteCounter > 0f)
        {
            coyoteCounter = 0f;
            DoJump(jumpForce, "jump");
        }
        else if (canDoubleJump && GameManager.Instance.HasDoubleJump)
        {
            canDoubleJump = false;
            DoJump(doubleJumpForce, "double_jump");
            SparkleFX.Burst(groundCheck.position, new Color(1f, 0.6f, 0.85f), 6);
        }
    }

    void DoJump(float force, string sfx)
    {
        jumpBufferCounter = 0f;
        justJumpedTimer = 0.1f;
        grounded = false;
        platform = null;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
        AudioManager.Instance.Play(sfx);
    }

    /// <summary>Chamado pela gelatina (BouncePad).</summary>
    public void Bounce(float force)
    {
        StopClimb(false);
        justJumpedTimer = 0.1f;
        canDoubleJump = true;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
        AudioManager.Instance.Play("bounce");
    }

    // ---------------- Escalada ----------------
    void StartClimb()
    {
        climbing = true;
        canDoubleJump = true;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        // centraliza na escada (as escadas ficam alinhadas à grade de 1 unidade)
        transform.position = new Vector3(Mathf.Floor(transform.position.x) + 0.5f, transform.position.y, transform.position.z);
    }

    void StopClimb(bool hopAtTop)
    {
        if (!climbing) return;
        climbing = false;
        rb.gravityScale = defaultGravity;
        if (hopAtTop) rb.linearVelocity = new Vector2(rb.linearVelocity.x, 5f);  // pulinho para subir no topo
    }

    // ---------------- Dano, queda e morte ----------------
    public void TakeDamage(Vector2 fromPosition)
    {
        if (invincible || !controlsEnabled || GodMode) return;

        GameManager.Instance.LoseLife();
        AudioManager.Instance.Play("hurt", 0f);
        anim.SetTrigger("Hurt");
        StopClimb(false);
        CameraFollow.Shake(0.25f, 0.18f);

        if (GameManager.Instance.Lives <= 0) { StartCoroutine(DieRoutine()); return; }

        float dir = Mathf.Sign(transform.position.x - fromPosition.x);
        if (Mathf.Approximately(dir, 0f)) dir = -Facing;
        rb.linearVelocity = new Vector2(dir * knockback.x, knockback.y);
        hurtLock = 0.35f;
        StartCoroutine(Invincibility());
    }

    void FellOff()
    {
        if (!controlsEnabled) return;
        if (GodMode) { Respawn(); return; }

        AudioManager.Instance.Play("fall", 0f);
        GameManager.Instance.LoseLife();
        if (GameManager.Instance.Lives <= 0) { StartCoroutine(DieRoutine()); return; }
        Respawn();
        StartCoroutine(Invincibility());
    }

    void Respawn()
    {
        var gm = GameManager.Instance;
        transform.position = gm.HasCheckpoint ? gm.CheckpointPosition : startPosition;
        rb.linearVelocity = Vector2.zero;
        StopClimb(false);
        CameraFollow.SnapNow();
    }

    /// <summary>Teletransporta a personagem (usado na captura automática de telas).</summary>
    public void Teleport(Vector3 position)
    {
        transform.position = position;
        rb.linearVelocity = Vector2.zero;
        CameraFollow.SnapNow();
    }

    IEnumerator Invincibility()
    {
        invincible = true;
        Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, true);
        float t = 0f;
        while (t < invincibleTime)
        {
            sr.enabled = !sr.enabled;   // pisca para mostrar que está invencível
            yield return new WaitForSeconds(0.1f);
            t += 0.1f;
        }
        sr.enabled = true;
        Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, false);
        invincible = false;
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

    /// <summary>Chamado ao tocar o pirulito do fim da fase.</summary>
    public void Celebrate()
    {
        controlsEnabled = false;
        StopClimb(false);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    // ---------------- Colisões ----------------
    void OnCollisionEnter2D(Collision2D c) => HandleEnemy(c);
    void OnCollisionStay2D(Collision2D c) => HandleEnemy(c);

    void HandleEnemy(Collision2D c)
    {
        if (!c.collider.CompareTag("Enemy")) return;
        var enemy = c.collider.GetComponent<EnemyPatrol>();
        if (enemy == null || enemy.IsDead) return;

        bool fromAbove = rb.position.y > c.collider.bounds.center.y + 0.25f;
        for (int i = 0; i < c.contactCount; i++)
            if (c.GetContact(i).normal.y > 0.5f) fromAbove = true;

        if (fromAbove && rb.linearVelocity.y <= 0.5f)
        {
            enemy.Stomp();
            GameManager.Instance.AddStomp();
            canDoubleJump = true;
            justJumpedTimer = 0.1f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.8f);
        }
        else
        {
            TakeDamage(c.transform.position);
        }
    }

    void OnTriggerEnter2D(Collider2D other) => HandleTrigger(other);
    void OnTriggerStay2D(Collider2D other) => HandleTrigger(other);

    void HandleTrigger(Collider2D other)
    {
        if (other.CompareTag("Hazard")) TakeDamage(other.ClosestPoint(transform.position));
        else if (other.CompareTag("Enemy") && other.GetComponent<GhostEnemy>() != null) TakeDamage(other.transform.position);
    }

    // ---------------- Animator ----------------
    void UpdateAnimator()
    {
        float platformVx = platform != null ? platform.Velocity.x : 0f;
        anim.SetFloat("Speed", climbing ? 0f : Mathf.Abs(rb.linearVelocity.x - platformVx));
        anim.SetFloat("VelY", rb.linearVelocity.y);
        anim.SetBool("Grounded", grounded);
        anim.SetBool("Climbing", climbing);
        anim.SetFloat("ClimbSpeed", (Mathf.Abs(inputY) > 0.1f || Mathf.Abs(inputX) > 0.1f) ? 1f : 0f);
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        Gizmos.DrawLine(groundCheck.position, groundCheck.position + Vector3.down * landingRayLength);
    }
}
