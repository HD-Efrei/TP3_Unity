using UnityEngine;

public class BillboardUI : MonoBehaviour
{
    Camera cam;
    void Start() { cam = Camera.main; }
    void LateUpdate()
    {
        if (!cam) { cam = Camera.main; if (!cam) return; }
        transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
    }
}
