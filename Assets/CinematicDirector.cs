using UnityEngine;
using System.Collections;

public class CinematicDirector : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] Camera cam;
    [SerializeField] BezierCurve path;
    [SerializeField] MonoBehaviour cameraController;
    [SerializeField] Transform gameplayPivot;

    [Header("Timing")]
    [SerializeField] float holdAtStart = 1.5f;
    [SerializeField] float duration = 10f;
    [SerializeField] float holdAtEnd = 0.4f;
    [SerializeField] AnimationCurve ease = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField] bool constantSpeed = true;
    [SerializeField] int samples = 300;

    [Header("Look")]
    [SerializeField] bool lookForward = true;
    [SerializeField] Transform lookAtTarget;
    [SerializeField] Vector3 lookAtOffset = new Vector3(0, 1.5f, 0);

    [Header("Gameplay lock")]
    [SerializeField] MonoBehaviour[] disableDuringCinematic;
    [SerializeField] KeyCode skipKey = KeyCode.Space;

    Vector3[] pts;
    float[] cumLen;
    float totalLen;

    void Awake()
    {
        if (!cam) cam = Camera.main;
        if (cameraController) cameraController.enabled = false;
        foreach (var mb in disableDuringCinematic) if (mb) mb.enabled = false;

        if (cam) cam.transform.SetParent(null, true);

        if (constantSpeed) BuildArcTable();
        StartCoroutine(PlayCinematic());
    }

    void BuildArcTable()
    {
        samples = Mathf.Max(16, samples);
        pts = new Vector3[samples];
        cumLen = new float[samples];

        Vector3 prev = path.Evaluate01(0f);
        pts[0] = prev;
        cumLen[0] = 0f;
        float len = 0f;

        for (int i = 1; i < samples; i++)
        {
            float t = i / (float)(samples - 1);
            Vector3 p = path.Evaluate01(t);
            len += Vector3.Distance(prev, p);
            pts[i] = p; cumLen[i] = len; prev = p;
        }
        totalLen = len;
    }

    float TAtNormalizedDistance(float u)
    {
        if (!constantSpeed || totalLen <= 0f) return u;
        float d = Mathf.Clamp01(u) * totalLen;

        int i = System.Array.BinarySearch(cumLen, d);
        if (i < 0) i = ~i;

        if (i <= 0) return 0f;
        if (i >= samples) return 1f;

        float l0 = cumLen[i - 1], l1 = cumLen[i];
        float t0 = (i - 1) / (float)(samples - 1);
        float t1 = i / (float)(samples - 1);
        float w = (d - l0) / Mathf.Max(1e-5f, (l1 - l0));
        return Mathf.Lerp(t0, t1, w);
    }

    IEnumerator PlayCinematic()
    {
        if (cam)
        {
            cam.transform.position = path.Evaluate01(0f);
            SetLook(0f);
        }

        if (holdAtStart > 0f) yield return new WaitForSeconds(holdAtStart);

        float tElapsed = 0f;
        while (tElapsed < duration)
        {
            if (Input.GetKeyDown(skipKey)) break;

            float u = Mathf.Clamp01(tElapsed / duration);
            float eased = ease.Evaluate(u);
            float t = constantSpeed ? TAtNormalizedDistance(eased) : eased;

            Vector3 pos = path.Evaluate01(t);
            cam.transform.position = pos;
            SetLook(t);

            tElapsed += Time.deltaTime;
            yield return null;
        }

        if (holdAtEnd > 0f) yield return new WaitForSeconds(holdAtEnd);

        if (cameraController && gameplayPivot && cam)
        {
            cam.transform.SetParent(gameplayPivot, true);
            cameraController.enabled = true;
        }

        foreach (var mb in disableDuringCinematic) if (mb) mb.enabled = true;

        Destroy(gameObject);
    }

    void SetLook(float t)
    {
        if (!cam) return;

        if (lookAtTarget)
        {
            cam.transform.rotation = Quaternion.LookRotation(
                (lookAtTarget.position + lookAtOffset) - cam.transform.position, Vector3.up);
        }
        else if (lookForward)
        {
            Vector3 fwd = path.Tangent01(Mathf.Clamp01(t));
            if (fwd.sqrMagnitude > 1e-6f)
                cam.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        }
    }
}
