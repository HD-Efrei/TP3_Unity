using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] Image fill;
    [SerializeField] Health health;

    void Awake()
    {
        if (!health) health = GetComponentInParent<Health>();
    }

    void OnEnable()
    {
        if (health != null)
        {
            health.OnHealthChangedEvent.AddListener(SetFill);
            SetFill(health.CurrentHP, health.MaxHP);
        }
    }

    void OnDisable()
    {
        if (health != null)
            health.OnHealthChangedEvent.RemoveListener(SetFill);
    }

    public void SetFill(int current, int max)
    {
        fill.fillAmount = (max > 0) ? (float)current / max : 0f;
    }
}
