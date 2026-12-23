using System;

public class TurretData
{
    private float health;
    private float timeSinceDamage;

    public float Health
    {
        get { return health; }
    }

    public bool IsAlive
    {
        get { return health > 0f; }
    }

    public TurretData(float health)
    {
        this.health = health;
    }

    public void TakeDamage(float damage)
    {
        health = Math.Max(0f, health - damage);
        timeSinceDamage = 0f;
    }

    // Az élő, sérült torony a sebződés utáni várakozás leteltével gyógyul.
    public void Regenerate(float deltaTime, float perSecond, float delay, float maxHealth)
    {
        timeSinceDamage += deltaTime;

        if (IsAlive && timeSinceDamage >= delay)
        {
            health = Math.Min(maxHealth, health + perSecond * deltaTime);
        }
    }

    public void Build(float maxHealth)
    {
        health = maxHealth;
        timeSinceDamage = 0f;
    }

    public void Kill()
    {
        health = 0f;
    }
}
