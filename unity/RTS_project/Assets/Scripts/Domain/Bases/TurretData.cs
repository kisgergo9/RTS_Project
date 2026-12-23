using System;

public class TurretData
{
    private float health;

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
    }

    public void Kill()
    {
        health = 0f;
    }
}
