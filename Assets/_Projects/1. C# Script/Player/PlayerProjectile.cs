using UnityEngine;
using NaughtyAttributes;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class PlayerProjectile : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private float speed = 10f;

    [Header("REFERENCES")]
    [SerializeField] private Rigidbody rb;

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

    void FixedUpdate(){
        rb.linearVelocity = new Vector3(direction.x, 0f, direction.y) * speed;
    }

    void Update(){
        despawnTimer -= Time.deltaTime;
        if(despawnTimer <= 0f) ReturnToPool();
    }

    void OnTriggerEnter(Collider other){
        if(other.CompareTag("Player")) return;

        EnemyHitbox3DProxy proxy = other.GetComponent<EnemyHitbox3DProxy>();
        if(proxy != null){
            proxy.ApplyDamage(currentDamage);
            ReturnToPool();
            return;
        }

        IDamageable target = other.GetComponent<IDamageable>();
        if(target != null){
            target.TakeDamage(currentDamage);
            ReturnToPool();
            return;
        }

        // if(other.CompareTag("Wall")) ReturnToPool();
    }

    void OnCollisionEnter(Collision collision){
        if(collision.collider.CompareTag("Player")) return;
        ReturnToPool();
    }

    void ReturnToPool() => ProjectilePool.Instance.Release(this);
}