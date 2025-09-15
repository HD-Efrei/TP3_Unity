using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(LineRenderer))]
public class BezierCurve : MonoBehaviour
{
    public enum BezierType { Quadratic, Cubic }

    [Header("Type")]
    public BezierType type = BezierType.Quadratic;

    [Header("Control Points")]
    public Transform p0;
    public Transform p1;
    public Transform p2;
    public Transform p3;

    [Header("Display")]
    [Range(2, 512)] public int segments = 64;
    public bool clampToXZ = false;
    public bool drawGizmos = true;
    public Color gizmoColor = new Color(1f, 1f, 1f, 0.6f);
    public Color handlesColor = new Color(1f, 0.5f, 0.2f, 0.9f);

    LineRenderer lr;

    void Reset()
    {
        lr = GetComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.widthMultiplier = 0.05f;
        lr.positionCount = segments;

        if (!p0 && transform.childCount == 0)
        {
            p0 = CreatePoint("P0", new Vector3(-2, 0, -2));
            p1 = CreatePoint("P1", new Vector3(-1, 1, 0));
            p2 = CreatePoint("P2", new Vector3(1, 1, 0));
            p3 = CreatePoint("P3", new Vector3(2, 0, 2));
        }
        else
        {
            if (!p0 && transform.childCount >= 1) p0 = transform.GetChild(0);
            if (!p1 && transform.childCount >= 2) p1 = transform.GetChild(1);
            if (!p2 && transform.childCount >= 3) p2 = transform.GetChild(2);
            if (!p3 && transform.childCount >= 4) p3 = transform.GetChild(3);
        }

        Rebuild();
    }

    Transform CreatePoint(string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    void OnEnable() => Rebuild();
    void OnValidate() => Rebuild();

    public void Rebuild()
    {
        if (!lr) lr = GetComponent<LineRenderer>();
        if (!lr) return;

        segments = Mathf.Max(2, segments);
        lr.positionCount = segments;

        for (int i = 0; i < segments; i++)
        {
            float t = (segments == 1) ? 0f : (float)i / (segments - 1);
            lr.SetPosition(i, Evaluate01(t));
        }
    }

    public Vector3 Evaluate01(float t)
    {
        t = Mathf.Clamp01(t);
        Vector3 a = p0 ? p0.position : transform.position;
        Vector3 b = p1 ? p1.position : a;
        Vector3 c = p2 ? p2.position : b;
        Vector3 d = p3 ? p3.position : c;

        if (clampToXZ) { a.y = b.y = c.y = d.y = 0f; }

        return (type == BezierType.Quadratic)
            ? EvalQuad(a, b, c, t)
            : EvalCubic(a, b, c, d, t);
    }

    public Vector3 Tangent01(float t)
    {
        t = Mathf.Clamp01(t);
        Vector3 a = p0 ? p0.position : transform.position;
        Vector3 b = p1 ? p1.position : a;
        Vector3 c = p2 ? p2.position : b;
        Vector3 d = p3 ? p3.position : c;

        Vector3 v = (type == BezierType.Quadratic)
            ? DerivQuad(a, b, c, t)
            : DerivCubic(a, b, c, d, t);

        if (clampToXZ) v.y = 0f;
        return v.normalized;
    }

    public static Vector3 EvalQuad(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float u = 1f - t;
        return u * u * p0 + 2f * u * t * p1 + t * t * p2;
    }
    public static Vector3 EvalCubic(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t, uu = u * u, tt = t * t;
        return uu * u * p0 + 3f * uu * t * p1 + 3f * u * tt * p2 + tt * t * p3;
    }
    public static Vector3 DerivQuad(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float u = 1f - t;
        return 2f * u * (p1 - p0) + 2f * t * (p2 - p1);
    }
    public static Vector3 DerivCubic(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2);
    }

    void OnDrawGizmos()
    {
        if (!drawGizmos) return;

        Vector3 a = p0 ? p0.position : transform.position;
        Vector3 b = p1 ? p1.position : a;
        Vector3 c = p2 ? p2.position : b;
        Vector3 d = p3 ? p3.position : c;

        Gizmos.color = handlesColor;
        if (type == BezierType.Quadratic) { Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); }
        else { Gizmos.DrawLine(a, b); Gizmos.DrawLine(c, d); }

        Gizmos.color = gizmoColor;
        const int N = 32;
        Vector3 prev = a;
        for (int i = 1; i <= N; i++)
        {
            float tt = i / (float)N;
            Vector3 p = Evaluate01(tt);
            Gizmos.DrawLine(prev, p);
            prev = p;
        }

        float r = 0.07f;
        Gizmos.color = Color.yellow; Gizmos.DrawSphere(a, r);
        Gizmos.color = Color.cyan; Gizmos.DrawSphere(b, r);
        Gizmos.color = Color.magenta; Gizmos.DrawSphere(c, r);
        if (type == BezierType.Cubic) { Gizmos.color = Color.green; Gizmos.DrawSphere(d, r); }
    }
}
