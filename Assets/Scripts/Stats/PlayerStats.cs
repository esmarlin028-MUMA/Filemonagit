using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerStats : MonoBehaviour
{
    private int health = 100;
    private int energy = 100;
    private int sanity = 100;
    private int anxiety;
    private int frustration;
    private int suspicion;
    private int money = 300;

    public int Health => health;
    public int MaxHealth { get; private set; } = 100;
    public int Energy => energy;
    public int Sanity => sanity;
    public int Anxiety => anxiety;
    public int Frustration => frustration;
    public int Money => money;

    // Gameplay only. Suspicion is never broadcast to the HUD.
    public int Suspicion => suspicion;
    internal event Action<int> SuspicionChanged;

    public event Action<int> OnHealthChanged;
    public event Action<int> OnEnergyChanged;
    public event Action<int> OnSanityChanged;
    public event Action<int> OnAnxietyChanged;
    public event Action<int> OnFrustrationChanged;
    public event Action<int> OnMoneyChanged;

    public void ModifyHealth(int delta) => Change(ref health, delta, OnHealthChanged, MaxHealth);

    internal void SetSacrifice(bool active)
    {
        MaxHealth = active ? 75 : 100;
        ModifyHealth(0);
    }
    public void ModifyEnergy(int delta) => Change(ref energy, delta, OnEnergyChanged);
    public void ModifySanity(int delta) => Change(ref sanity, delta, OnSanityChanged);
    public void ModifyAnxiety(int delta) => Change(ref anxiety, delta, OnAnxietyChanged);
    public void ModifyFrustration(int delta) => Change(ref frustration, delta, OnFrustrationChanged);
    public void ModifySuspicion(int delta) => Change(ref suspicion, delta, SuspicionChanged);
    public void ModifyMoney(int delta) => Change(ref money, delta, OnMoneyChanged, int.MaxValue);

    private static void Change(ref int value, int delta, Action<int> changed, int maximum = 100)
    {
        // Widen before adding so even extreme deltas cannot wrap around.
        int next = (int)Math.Max(0L, Math.Min((long)value + delta, maximum));
        if (next == value)
            return;

        value = next;
        changed?.Invoke(value);
    }
}
