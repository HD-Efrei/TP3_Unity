using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] Animator anim;
    [SerializeField] Transform view;

    [Header("Attack")]
    [SerializeField] int damage = 15;
    [SerializeField] float attackRange = 1.8f;
    [SerializeField] float attackAngle = 120f;
    [SerializeField] float cooldown = 0.45f;
    [SerializeField] LayerMask targetMask = ~0;
    [SerializeField, Range(0f, 1f)] float hitTimeNormalized = 0.30f;

    [Header("Debug")]
    [SerializeField] bool debug = true;

    float nextTime;
    bool hitDone;
    int AttackHash;
    bool canAttack = true;

    Health selfHp;

    void Awake()
    {
        if (!anim) anim = GetComponentInChildren<Animator>();
        if (!view) view = transform;
        AttackHash = Animator.StringToHash("Attack");

        selfHp = GetComponentInParent<Health>();
        if (selfHp) selfHp.OnDeath.AddListener(OnSelfDeath);
    }

    void OnDestroy()
    {
        if (selfHp) selfHp.OnDeath.RemoveListener(OnSelfDeath);
    }

    void OnSelfDeath()
    {
        canAttack = false;
        if (anim) anim.ResetTrigger(AttackHash);
        enabled = false;
    }

    void Update()
    {
        if (!canAttack || anim == null) return;

        bool pressed = (Keyboard.current != null)
            ? Keyboard.current.eKey.wasPressedThisFrame
            : Input.GetKeyDown(KeyCode.E);

        if (pressed && Time.time >= nextTime)
        {
            nextTime = Time.time + cooldown;
            anim.ResetTrigger(AttackHash);
            anim.SetTrigger(AttackHash);
            hitDone = false;
            if (debug) Debug.Log("[PlayerAttack] E press -> Trigger Attack");
        }

        var st = anim.GetCurrentAnimatorStateInfo(0);
        if (st.IsTag("Attack"))
        {
            float t = st.normalizedTime % 1f;
            if (!hitDone && t >= hitTimeNormalized)
            {
                if (debug) Debug.Log($"[PlayerAttack] Hit at t={t:0.00}");
                Hit();
                hitDone = true;
            }
        }
        else
        {
            hitDone = false;
        }
    }

    public void Hit()
    {
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 fwd = view ? view.forward : transform.forward;
        fwd.y = 0f; fwd.Normalize();

        Vector3 sphereCenter = origin + fwd * (attackRange * 0.5f);
        float sphereRadius = attackRange * 0.6f;

        var hits = Physics.OverlapSphere(
            sphereCenter, sphereRadius, targetMask, QueryTriggerInteraction.Ignore);

        if (debug) Debug.Log($"[PlayerAttack] Targets found = {hits.Length}");

        foreach (var c in hits)
        {
            if (c.transform.root == transform.root) continue;

            var hp = c.GetComponentInParent<Health>();
            if (!hp || hp == selfHp) continue;

            Vector3 to = hp.transform.position - origin; to.y = 0f;
            if (Vector3.Angle(fwd, to) <= attackAngle * 0.5f)
                hp.TakeDamage(damage);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 fwd = (view ? view.forward : transform.forward); fwd.y = 0; fwd.Normalize();
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin + fwd * (attackRange * 0.5f), attackRange * 0.6f);
    }
#endif
}
