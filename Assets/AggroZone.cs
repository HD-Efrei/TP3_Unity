using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class AggroZone : MonoBehaviour
{
    [Header("Logic")]
    [SerializeField] private MonsterAI owner;
    [SerializeField] private string targetTag = "Player";

    [Header("Runtime Visual")]
    [SerializeField] private bool showRuntimeVisual = true;
    [SerializeField] private bool ringOnly = true;
    [SerializeField] private Color visualColor = new Color(1f, 0f, 0f, 0.2f);
    [SerializeField, Range(0.01f, 0.3f)] private float ringThickness = 0.08f;
    [SerializeField, Range(8, 128)] private int ringSegments = 64;
    [SerializeField] private Material runtimeMaterial;

    SphereCollider sc;
    Transform visual;
    LineRenderer ring;

    void Reset()
    {
        if (!owner) owner = GetComponentInParent<MonsterAI>();
        sc = GetComponent<SphereCollider>();
        sc.isTrigger = true;
        if (sc.radius <= 0f) sc.radius = 5f;
        gameObject.name = "AggroZone";
    }

    void Awake()
    {
        if (!owner) owner = GetComponentInParent<MonsterAI>();
        sc = GetComponent<SphereCollider>();
    }

    void OnEnable()
    {
        if (showRuntimeVisual) EnsureVisual();
        UpdateVisual();
    }

    void LateUpdate()
    {
        if (showRuntimeVisual) UpdateVisual();
    }

    void OnDisable()
    {
        if (visual) visual.gameObject.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!owner || !owner.isActiveAndEnabled) return;
        if (!string.IsNullOrEmpty(targetTag) && !other.CompareTag(targetTag)) return;
        owner.SetTarget(other.transform);
    }

    void OnTriggerExit(Collider other)
    {
        if (!owner) return;
        if (!string.IsNullOrEmpty(targetTag) && !other.CompareTag(targetTag)) return;
        owner.ClearTarget(other.transform);
    }

    void EnsureVisual()
    {
        if (!sc) sc = GetComponent<SphereCollider>();

        if (ringOnly)
        {
            var go = visual ? visual.gameObject : null;
            if (!go)
            {
                go = new GameObject("AggroRing");
                go.transform.SetParent(transform, false);
                ring = go.AddComponent<LineRenderer>();
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.receiveShadows = false;
                ring.textureMode = LineTextureMode.Stretch;

                if (!runtimeMaterial)
                {
                    runtimeMaterial = new Material(Shader.Find("Sprites/Default"));
                }
                ring.sharedMaterial = runtimeMaterial;
                ring.startColor = ring.endColor = visualColor;
                ring.startWidth = ring.endWidth = ringThickness;

                ring.positionCount = ringSegments;
                for (int i = 0; i < ringSegments; i++)
                {
                    float t = (i / (float)ringSegments) * Mathf.PI * 2f;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f));
                }
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            visual = go.transform;
        }
        else
        {
            if (!visual)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "AggroBubble";
                go.transform.SetParent(transform, false);
                Destroy(go.GetComponent<Collider>());

                var mr = go.GetComponent<MeshRenderer>();
                if (!runtimeMaterial)
                {
                    var sh = Shader.Find("Legacy Shaders/Transparent/Diffuse");
                    if (!sh) sh = Shader.Find("Sprites/Default");
                    runtimeMaterial = new Material(sh);
                }
                mr.sharedMaterial = runtimeMaterial;
                var c = visualColor; mr.sharedMaterial.color = c;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                visual = go.transform;
            }
        }

        visual.gameObject.SetActive(true);
    }

    void UpdateVisual()
    {
        if (!visual || !sc) return;

        Vector3 worldCenter = transform.TransformPoint(sc.center);
        Vector3 s = transform.lossyScale;
        float worldRadius = sc.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));

        visual.position = worldCenter;

        float parentMax = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        float localScale = (parentMax > 0f) ? (worldRadius * 2f / parentMax) : 0f;
        visual.localScale = new Vector3(localScale, localScale, localScale);

        if (ringOnly && ring)
        {
            ring.startColor = ring.endColor = visualColor;
            ring.startWidth = ring.endWidth = ringThickness;
        }
        else if (!ringOnly)
        {
            var mr = visual.GetComponent<MeshRenderer>();
            if (mr && mr.sharedMaterial) mr.sharedMaterial.color = visualColor;
        }
    }
}
