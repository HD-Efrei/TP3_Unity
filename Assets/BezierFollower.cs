using UnityEngine;

public class BezierFollower : MonoBehaviour
{
    [SerializeField] BezierCurve curve;
    [SerializeField, Min(0.01f)] float duration = 2f;
    [SerializeField] bool loop = true;
    [SerializeField] bool orientToTangent = true;

    float t;

    void OnEnable() { t = 0f; }

    void Update()
    {
        if (!curve) return;

        t += Time.deltaTime / duration;
        if (loop) t %= 1f;
        else t = Mathf.Min(1f, t);

        Vector3 pos = curve.Evaluate01(t);
        transform.position = pos;

        if (orientToTangent)
        {
            Vector3 dir = curve.Tangent01(t);
            if (dir.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }
}
