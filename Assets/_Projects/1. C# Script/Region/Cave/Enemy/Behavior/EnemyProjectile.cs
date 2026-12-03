using UnityEngine;
using NaughtyAttributes;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private float speed = 10f;

    [Header("REFERENCES")]
    [SerializeField] private Rigidbody rb;

    #pragma warning disable CS0414
    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public float currentDamage;
    [ShowIf("enableDebugInfo")] public Vector2 direction;
    #pragma warning restore CS0414

    [HideInInspector] public GameObject sourcePrefab;

    private float despawnTimer;

    public void Setup(Vector2 dir, float projectileSpeed, float dmg){
        direction = dir.normalized;
        speed = projectileSpeed;
        currentDamage = dmg;
        despawnTimer = lifetime;

        if(rb != null) rb.linearVelocity = Vector3.zero;
    }

    void FixedUpdate(){
        rb.linearVelocity = new Vector3(direction.x, 0f, direction.y) * speed;
    }

    void Update(){
        despawnTimer -= Time.deltaTime;
        if(despawnTimer <= 0f) ReturnToPool();
    }

    void OnTriggerEnter(Collider other){
        if(other.CompareTag("Enemy")) return;

        IDamageable damageable = other.GetComponent<IDamageable>();
        if(damageable != null){
            damageable.TakeDamage(currentDamage);
            ReturnToPool();
            return;
        }

        // if(other.CompareTag("Wall")) ReturnToPool();
    }

    void OnCollisionEnter(Collision collision){
        if(collision.collider.CompareTag("Enemy")) return;
        ReturnToPool();
    }

    void ReturnToPool() => EnemyProjectilePool.Instance.Release(this);
}