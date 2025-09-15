using UnityEngine;
using UnityEngine.InputSystem;

public class Mouvement : MonoBehaviour
{
    [SerializeField] Rigidbody rb;

    bool isGrounded;

    [SerializeField] private Transform view;

    [SerializeField] private float walkSpeed = 3.5f;
    [SerializeField] private float runSpeed = 6.5f;

    [SerializeField] private Animator anim;

    [SerializeField] private float jumpHeight = 2f;

    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float minJumpAnimTime = 0.08f;

    float lastGroundedTime;
    float lastJumpPressedTime;
    float animLandUnlockTime;
    bool jumpQueued = false;

    [SerializeField] private Health health;
    private bool isAlive = true;

    void Awake()
    {
        if (!rb) rb = GetComponent<Rigidbody>();
        if (!health) health = GetComponent<Health>();

        lastJumpPressedTime = -999f;
        lastGroundedTime = -999f;
        if (!anim) anim = GetComponentInChildren<Animator>();
    }
    void OnEnable()
    {
        if (health) health.OnDeath.AddListener(OnDeath);
    }
    void OnDisable()
    {
        if (health) health.OnDeath.RemoveListener(OnDeath);
    }
    void OnDeath()
    {
        isAlive = false;

        if (anim)
        {
            anim.SetFloat("MoveX", 0f);
            anim.SetFloat("MoveY", 0f);
            anim.ResetTrigger("Jump");
            anim.SetBool("IsGrounded", true);
        }

        #if UNITY_6000_0_OR_NEWER
            if (rb) rb.linearVelocity = Vector3.zero;
        #else
            if (rb) rb.velocity = Vector3.zero;
        #endif

        if (rb) rb.isKinematic = true;
    }

    void Start()
    {
        if (!anim) return;
        anim.updateMode = AnimatorUpdateMode.Normal;
        anim.animatePhysics = false;
    }

    void Update()
    {
        if (!isAlive) return;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            lastJumpPressedTime = Time.time;

        float x = 0f, y = 0f;
        if (Input.GetKey(KeyCode.D)) x += 1f;
        if (Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.W)) y += 1f;
        if (Input.GetKey(KeyCode.S)) y -= 1f;

        if (anim)
        {
            anim.SetFloat("MoveX", x, 0.1f, Time.deltaTime);
            anim.SetFloat("MoveY", y, 0.1f, Time.deltaTime);
            anim.SetBool("IsGrounded", isGrounded && Time.time >= animLandUnlockTime);
        }

        bool runKey =
            (Keyboard.current != null)
                ? (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)
                : (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

        bool hasMoveKey = (x != 0f || y != 0f);
        bool isRunningNow = runKey && hasMoveKey;
        anim?.SetBool("IsRunning", isRunningNow);

        Vector3 camFwd = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        Vector3 camRight = Vector3.ProjectOnPlane(view.right, Vector3.up).normalized;

        float curSpeed = isRunningNow ? runSpeed : walkSpeed;

        Vector3 stepFwd = camFwd * curSpeed * Time.deltaTime;
        Vector3 stepRight = camRight * curSpeed * Time.deltaTime;

        if (Input.GetKey(KeyCode.W)) transform.position += stepFwd;
        if (Input.GetKey(KeyCode.S)) transform.position -= stepFwd;
        if (Input.GetKey(KeyCode.A)) transform.position -= stepRight;
        if (Input.GetKey(KeyCode.D)) transform.position += stepRight;

        bool canJump = (Time.time - lastJumpPressedTime) <= jumpBufferTime
                    && (Time.time - lastGroundedTime) <= coyoteTime
                    && !jumpQueued;

        if (canJump)
        {
            isGrounded = false;
            anim?.SetBool("IsGrounded", false);

            anim?.ResetTrigger("Jump");
            anim?.SetTrigger("Jump");

            animLandUnlockTime = Time.time + minJumpAnimTime;
            jumpQueued = true;
            lastJumpPressedTime = -999f;
        }
    }

    void FixedUpdate()
    {
        if (!isAlive) return;
        if (!jumpQueued) return;

        #if UNITY_6000_0_OR_NEWER
            var v = rb.linearVelocity; v.y = 0f; rb.linearVelocity = v;
        #else
            var v = rb.velocity; v.y = 0f; rb.velocity = v;
        #endif

        float g = Mathf.Abs(Physics.gravity.y);
        float v0 = Mathf.Sqrt(2f * g * jumpHeight);
        rb.AddForce(Vector3.up * v0, ForceMode.VelocityChange);

        jumpQueued = false;
    }

    bool IsGroundCollider(Collider c)
    {
        return c is TerrainCollider || c.CompareTag("Ground");
    }

    void OnCollisionEnter(Collision c)
    {
        if (IsGroundCollider(c.collider))
        {
            isGrounded = true;
            bool allowAnimGround = Time.time >= animLandUnlockTime;
            anim?.SetBool("IsGrounded", allowAnimGround);
            lastGroundedTime = Time.time;
        }
    }

    void OnCollisionStay(Collision c)
    {
        if (IsGroundCollider(c.collider))
        {
            isGrounded = true;
            lastGroundedTime = Time.time;
            bool allowAnimGround = Time.time >= animLandUnlockTime;
            anim?.SetBool("IsGrounded", allowAnimGround);
        }
    }

    void OnCollisionExit(Collision c)
    {
        if (IsGroundCollider(c.collider))
        {
            isGrounded = false;
            anim?.SetBool("IsGrounded", false);
        }
    }

}
