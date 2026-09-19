using UnityEngine;
using NaughtyAttributes;

public class PlayerProjectile : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private float speed = 10f;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public float currentDamage;
    [ShowIf("enableDebugInfo")] public bool isCrit;
    [ShowIf("enableDebugInfo")] public Vector2 direction;

    private float despawnTimer;

    public void Setup(Vector2 dir, float dmg, bool crit){
        direction = dir.normalized;
        currentDamage = dmg;
        isCrit = crit;
        despawnTimer = lifetime;
    }

    void Update(){
        transform.position += (Vector3)(direction * speed * Time.deltaTime);

        despawnTimer -= Time.deltaTime;
        if(despawnTimer <= 0f) ReturnToPool();
    }

    void OnTriggerEnter2D(Collider2D other){
        if(other.CompareTag("Player")) return;

        IDamageable target = other.GetComponent<IDamageable>();
        if(target != null){
            target.TakeDamage(currentDamage);
            ReturnToPool();
            return;
        }

        if(other.CompareTag("Wall")) ReturnToPool();
    }

    void ReturnToPool() => ProjectilePool.Instance.Release(this);
}