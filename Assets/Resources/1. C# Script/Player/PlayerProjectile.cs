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
        Vector3 move = new Vector3(direction.x, 0f, direction.y) * speed * Time.deltaTime;
        transform.position += move;

        despawnTimer -= Time.deltaTime;
        if(despawnTimer <= 0f) ReturnToPool();
    }

    void OnTriggerEnter(Collider other){
        if(other.CompareTag("Player")) return;

        IEnemy target = other.GetComponent<IEnemy>();
        if(target != null){
            target.TakeDamage(currentDamage);
            ReturnToPool();
            return;
        }

        if(other.CompareTag("Wall")) ReturnToPool();
    }

    void ReturnToPool() => ProjectilePool.Instance.Release(this);
}