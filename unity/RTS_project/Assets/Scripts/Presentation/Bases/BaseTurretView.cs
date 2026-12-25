using UnityEngine;

public class BaseTurretView : MonoBehaviour
{
    private const float ExplosionDuration = 2f;

    [SerializeField] private GameObject explosionPrefab;

    private bool initialized;
    private bool shownAlive;

    public void Show(TurretData turret)
    {
        bool alive = turret.IsAlive;

        if (initialized && alive == shownAlive)
        {
            return;
        }

        bool destroyed = initialized && shownAlive && !alive;

        initialized = true;
        shownAlive = alive;
        gameObject.SetActive(alive);

        if (destroyed)
        {
            Explode();
        }
    }

    private void Explode()
    {
        GameObject explosion = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        Destroy(explosion, ExplosionDuration);
    }
}
