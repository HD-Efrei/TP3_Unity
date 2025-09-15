using System.Collections;
using UnityEngine;

public class MonsterAI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] Animator anim;
    [SerializeField] Transform model;

    [Header("Patrol (wander)")]
    [SerializeField] float patrolRadius = 6f;
    [SerializeField] bool useAggroZoneRadius = true;
    [SerializeField] float stepMin = 1.0f;
    [SerializeField] float stepMax = 3.0f;
    [SerializeField] float pauseMin = 0.6f;
    [SerializeField] float pauseMax = 1.8f;
    [SerializeField] float borderPush = 0.75f;
    [SerializeField, Range(0f, 1f)] float centerBias = 0.35f;

    [Header("Locomotion")]
    [SerializeField] float walkSpeed = 1.6f;
    [SerializeField] float runSpeed = 3.2f;
    [SerializeField] float turnSpeed = 540f;
    [SerializeField] float stoppingDistance = 1.5f;

    [Header("Combat")]
    [SerializeField] int attackDamage = 10;
    [SerializeField] float attackRange = 1.7f;
    [SerializeField] float attackCooldown = 1.0f;

    [Header("Attack Timing")]
    [SerializeField] string attackStateName = "Attack";
    [Range(0f, 1f)][SerializeField] float hitTimeNormalized = 0.3f;

    Transform target;
    Health targetHp;
    Health selfHp;

    Coroutine patrolLoop;
    Coroutine attackLoop;
    Coroutine hitCo;

    int AggroHash, AttackHash, AttackStateHash, DieHash;

    Vector3 homePos, curPatrolDest;
    bool hasDest;

    [SerializeField] CapsuleCollider cap;
    [SerializeField] LayerMask groundMask;
    [SerializeField] float footClearance = 0.02f;


    float FootOffsetFromPivot()
    {
        return cap ? (cap.height * 0.5f - cap.center.y) : 0f;
    }

    bool TryGetGroundY(Vector3 pos, out float y)
    {
        // 1) Si un Terrain existe, on l'utilise (ignore totalement les arbres peints)
        if (Terrain.activeTerrain)
        {
            var t = Terrain.activeTerrain;
            y = t.SampleHeight(pos) + t.GetPosition().y;
            return true;
        }

        // 2) Sinon, raycast vers le bas et filtre les hits
        var origin = pos + Vector3.up * 10f;
        var hits = Physics.RaycastAll(origin, Vector3.down, 50f, groundMask,
                                      QueryTriggerInteraction.Ignore);

        float best = float.NegativeInfinity;
        foreach (var h in hits)
        {
            // ignore soi-même
            if (h.collider.transform.IsChildOf(transform)) continue;

            // on n'accepte que le terrain, ou une surface “plancher”
            bool isTerrain = h.collider is TerrainCollider;
            bool isFloorish = h.normal.y > 0.6f; // > ~53°
            if (!isTerrain && !isFloorish) continue;

            if (h.point.y > best) best = h.point.y;
        }

        if (best > float.NegativeInfinity) { y = best; return true; }

        y = pos.y;  // fallback
        return false;
    }

    void SnapToGround(ref Vector3 p)
    {
        if (TryGetGroundY(p, out float gy))
            p.y = gy + FootOffsetFromPivot() + footClearance;
    }


    void Awake()
    {
        if (!anim) anim = GetComponent<Animator>();
        AggroHash = Animator.StringToHash("Aggro");
        AttackHash = Animator.StringToHash("Attack");
        AttackStateHash = Animator.StringToHash("Base Layer." + attackStateName);
        DieHash = Animator.StringToHash("Die");

        selfHp = GetComponent<Health>();
        selfHp?.OnDeath.AddListener(OnSelfDeath);

        homePos = transform.position;


        var p = transform.position;
        SnapToGround(ref p);
        transform.position = p;
        homePos = p;


        if (useAggroZoneRadius)
        {
            var sc = GetComponentInChildren<SphereCollider>();
            if (sc && sc.isTrigger) patrolRadius = sc.radius;
        }
    }

    void OnEnable()
    {
        if (!target && patrolLoop == null) patrolLoop = StartCoroutine(PatrolRoutine());
    }

    // Aggro
    public void SetTarget(Transform t)
    {
        if (!t || (selfHp && selfHp.IsDead)) return;
        if (target == t) return;

        if (patrolLoop != null) { StopCoroutine(patrolLoop); patrolLoop = null; hasDest = false; }

        if (targetHp) targetHp.OnDeath.RemoveListener(OnTargetDeath);
        target = t;
        targetHp = t.GetComponentInParent<Health>();
        if (targetHp && targetHp.IsDead) { target = null; targetHp = null; return; }
        targetHp?.OnDeath.AddListener(OnTargetDeath);

        anim.SetBool(AggroHash, true);
        if (attackLoop == null) attackLoop = StartCoroutine(AttackRoutine());
    }

    public void ClearTarget(Transform t)
    {
        if (t != target) return;

        if (targetHp) targetHp.OnDeath.RemoveListener(OnTargetDeath);
        target = null; targetHp = null;

        anim.SetBool(AggroHash, false);

        if (attackLoop != null) { StopCoroutine(attackLoop); attackLoop = null; }
        if (hitCo != null) { StopCoroutine(hitCo); hitCo = null; }
        if (patrolLoop == null && isActiveAndEnabled) patrolLoop = StartCoroutine(PatrolRoutine());
    }

    void OnTargetDeath() => ClearTarget(target);

    void OnSelfDeath()
    {
        if (patrolLoop != null) { StopCoroutine(patrolLoop); patrolLoop = null; }
        if (attackLoop != null) { StopCoroutine(attackLoop); attackLoop = null; }
        if (hitCo != null) { StopCoroutine(hitCo); hitCo = null; }

        anim.ResetTrigger(AttackHash);
        anim.SetBool(AggroHash, false);
        anim.SetTrigger(DieHash);

        var aggro = transform.Find("AggroZone");
        if (aggro) aggro.gameObject.SetActive(false);
        if (TryGetComponent<Collider>(out var col)) col.enabled = false;
        if (TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true;

        enabled = false;
    }

    // Patrouille
    IEnumerator PatrolRoutine()
    {
        while (!target && !(selfHp && selfHp.IsDead))
        {
            if (!hasDest)
            {
                curPatrolDest = PickStepDestination(transform.position);
                hasDest = true;

                SmoothSetSpeed(0f);
                yield return new WaitForSeconds(Random.Range(pauseMin, pauseMax));
            }

            MoveTowards(curPatrolDest, walkSpeed);
            SmoothSetSpeed(0.5f);

            if ((transform.position - curPatrolDest).sqrMagnitude < 0.18f * 0.18f)
                hasDest = false;

            yield return null;
        }
        patrolLoop = null;
    }

    Vector3 PickStepDestination(Vector3 from)
    {
        var stepDir = Random.insideUnitCircle.normalized;
        var stepLen = Random.Range(stepMin, stepMax);
        Vector3 dest = from + new Vector3(stepDir.x, 0f, stepDir.y) * stepLen;

        Vector3 off = dest - homePos; off.y = 0f;
        float dist = off.magnitude;
        float border = Mathf.Max(0f, patrolRadius - borderPush);

        if (dist > border)
        {
            Vector3 towardCenter = (homePos - dest).normalized;
            dest = Vector3.Lerp(dest, dest + towardCenter * stepMax, centerBias);
        }

        Vector3 fromHome = dest - homePos; fromHome.y = 0f;
        if (fromHome.magnitude > patrolRadius)
            dest = homePos + fromHome.normalized * patrolRadius;

        SnapToGround(ref dest);
        return dest;
    }

    IEnumerator AttackRoutine()
    {
        var wait = new WaitForSeconds(attackCooldown);

        while (target && !(selfHp && selfHp.IsDead))
        {
            if (targetHp && targetHp.IsDead) { ClearTarget(target); break; }

            Vector3 to = target.position - transform.position; to.y = 0f;
            float dist = to.magnitude;

            FaceTowards(to);

            if (dist > (stoppingDistance + 0.05f))
            {
                MoveTowards(target.position, runSpeed);
                SmoothSetSpeed(1f);
                yield return null;
                continue;
            }

            SmoothSetSpeed(0f);
            anim.ResetTrigger(AttackHash);
            anim.SetTrigger(AttackHash);

            if (hitCo != null) StopCoroutine(hitCo);
            hitCo = StartCoroutine(HitAtAttackTime());

            yield return wait;
        }
        attackLoop = null;
    }

    IEnumerator HitAtAttackTime()
    {
        if (!anim) yield break;
        const int layer = 0;

        float start = Time.time;
        while (true)
        {
            if ((selfHp && selfHp.IsDead) || (targetHp && targetHp.IsDead)) yield break;
            var info = anim.GetCurrentAnimatorStateInfo(layer);
            if (info.fullPathHash == AttackStateHash || info.IsName("Base Layer." + attackStateName))
                break;
            if (Time.time - start > 1f) yield break;
            yield return null;
        }

        while (anim.GetCurrentAnimatorStateInfo(layer).normalizedTime < hitTimeNormalized)
        {
            if ((selfHp && selfHp.IsDead) || (targetHp && targetHp.IsDead)) yield break;
            yield return null;
        }

        DealDamage();
    }

    public void DealDamage()
    {
        if (selfHp && selfHp.IsDead) return;
        if (!targetHp || targetHp.IsDead) return;

        Vector3 to = target.position - transform.position; to.y = 0f;
        if (to.magnitude <= attackRange) targetHp.TakeDamage(attackDamage);
    }

    void FaceTowards(Vector3 to, float speedDeg = -1f)
    {
        if (to.sqrMagnitude < 0.0001f) return;
        Quaternion look = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
        float s = (speedDeg > 0f) ? speedDeg : turnSpeed;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, s * Time.deltaTime);
    }

    void MoveTowards(Vector3 worldTarget, float speed)
    {
        Vector3 to = worldTarget - transform.position; to.y = 0f;
        if (to.sqrMagnitude < 0.000001f) return;

        FaceTowards(to);
        Vector3 newPos = transform.position + to.normalized * speed * Time.deltaTime;

        SnapToGround(ref newPos);
        transform.position = newPos;
    }


    void SmoothSetSpeed(float target, float rate = 5f)
    {
        float cur = anim.GetFloat("Speed");
        anim.SetFloat("Speed", Mathf.MoveTowards(cur, target, rate * Time.deltaTime));
    }
}
