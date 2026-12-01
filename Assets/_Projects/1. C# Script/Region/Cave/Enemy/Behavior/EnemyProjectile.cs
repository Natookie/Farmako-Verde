using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 5f;

    private Vector2 direction;
    private float speed;
    private float damage;

    public void Setup(Vector2 dir, float spd, float dmg){
        direction = dir.normalized;
        speed = spd;
        damage = dmg;
        Destroy(gameObject, lifetime);
    }

    void Update(){
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other){
        if(other.CompareTag("Player")){
            var damageable = other.GetComponent<IDamageable>();
            damageable?.TakeDamage(damage);
            Destroy(gameObject);
        }
        else if(other.CompareTag("Wall")) Destroy(gameObject);
    }
}