using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [SerializeField] int maxHP = 100;
    public int MaxHP => maxHP;
    public int CurrentHP { get; private set; }
    public bool IsDead { get; private set; }

    public UnityEvent<int, int> OnHealthChangedEvent;
    public UnityEvent OnDeath;

    void Awake()
    {
        IsDead = false;
        CurrentHP = maxHP;
        OnHealthChangedEvent?.Invoke(CurrentHP, maxHP);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        CurrentHP = Mathf.Max(0, CurrentHP - amount);
        OnHealthChangedEvent?.Invoke(CurrentHP, maxHP);

        if (CurrentHP == 0 && !IsDead)
        {
            IsDead = true;
            OnDeath?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        CurrentHP = Mathf.Min(maxHP, CurrentHP + amount);
        OnHealthChangedEvent?.Invoke(CurrentHP, maxHP);
    }

    public void Revive(int hp)
    {
        IsDead = false;
        CurrentHP = Mathf.Clamp(hp, 1, maxHP);
        OnHealthChangedEvent?.Invoke(CurrentHP, maxHP);
    }
}
