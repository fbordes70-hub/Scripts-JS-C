using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D_Min : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] private float moveSpeed = 7f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashDuration = 0.10f;
    [SerializeField] private float dashCooldown = 0.8f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.12f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Optional")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Animator animator;

    // Dash state
    private bool isDashing;
    private float lastDashTime;
    private float dashDir = 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        animator = GetComponentInChildren<Animator>();
    }

    private void FixedUpdate()
    {
        // ----- DASH overrides movement -----
        if (isDashing)
        {
            Vector2 dv = rb.linearVelocity; // Unity 6+
            dv.x = dashDir * dashSpeed;
            rb.linearVelocity = dv;

            // grounded update (optionnel)
            if (animator != null)
                animator.SetBool("IsGrounded", IsGrounded());

            return; // IMPORTANT: sinon ton move normal écrase le dash, cut anim/loop 
        }

        // ----- MOVE -----
        Vector2 v = rb.linearVelocity; // Unity 6+
        v.x = moveInput.x * moveSpeed;
        rb.linearVelocity = v;

        // ----- FLIP -----
        if (spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
            spriteRenderer.flipX = moveInput.x < 0f;

        // ----- ANIMATOR -----
        if (animator != null)
        {
            animator.SetFloat("moveSpeed", Mathf.Abs(v.x));
            animator.SetBool("IsGrounded", IsGrounded());
        }
    }

    // INPUT SYSTEM — Move (Vector2)
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    // INPUT SYSTEM — Jump (Button)
    public void OnJump(InputValue value)
    {
        if (!value.isPressed) return;
        if (!IsGrounded()) return;

        Vector2 v = rb.linearVelocity;
        v.y = 0f;
        rb.linearVelocity = v;

        rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
    }

    // INPUT SYSTEM — Dash (Button)
    public void OnDash(InputValue value)
    {
        if (!value.isPressed) return;
        if (isDashing) return;
        if (Time.time < lastDashTime + dashCooldown) return;

        // Choix direction : input si présent, sinon facing
        if (Mathf.Abs(moveInput.x) > 0.01f) dashDir = Mathf.Sign(moveInput.x);
        else
        {
            // si pas d'input, dash dans la direction regardée
            if (spriteRenderer != null) dashDir = spriteRenderer.flipX ? -1f : 1f;
            else dashDir = 1f;
        }

        lastDashTime = Time.time;

        if (animator != null)
            animator.SetTrigger("Dash");

        StartCoroutine(DashRoutine());
    }

    private IEnumerator DashRoutine()
    {
        isDashing = true;

        // Optionnel : couper l'inertie verticale? (OUTDATED : t'a corrigé ça, mais bon, on sait jamais)
        // Vector2 v = rb.linearVelocity;
        // rb.linearVelocity = new Vector2(v.x, v.y);

        float end = Time.time + dashDuration;
        while (Time.time < end)
            yield return new WaitForFixedUpdate();

        isDashing = false;
    }

    private bool IsGrounded()
    {
        if (groundCheck == null) return false;

        return Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
#endif
}