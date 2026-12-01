using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EnemyHitbox3DProxy : MonoBehaviour
{
    private IDamageable target;

    void Awake(){
        target = GetComponentInParent<IDamageable>();
        if(target == null) Debug.LogError($"{name}: no IDamageable found on parent.");
    }

    public void ApplyDamage(float amount){
        if(target == null) return;
        target.TakeDamage(amount);
    }
}