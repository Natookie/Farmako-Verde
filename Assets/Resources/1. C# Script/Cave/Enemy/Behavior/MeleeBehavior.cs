using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "Melee Behavior", menuName = "Procedural/Enemy/Melee")]
public class MeleeBehavior : EnemyBehavior
{
    public float attackWindup = 0.3f;
    public float attackDamage = 10f;

    public override bool OnInRange(Enemy enemy, Transform player, float deltaTime){
        if(!enemy.IsAttackReady()) return false;
        if(enemy.IsMidAttack()) return false;

        enemy.StartCoroutine(MeleeAttack(enemy, player));
        return true;
    }

    IEnumerator MeleeAttack(Enemy enemy, Transform player){
        enemy.BeginAttack();

        float t = 0f;
        while(t < attackWindup){
            t += Time.deltaTime;
            yield return null;
        }

        if(player != null){
            float dist = Vector2.Distance(enemy.transform.position, player.position);
            if(dist <= attackRange + 0.5f){
                var damageable = player.GetComponent<IDamageable>();
                damageable?.TakeDamage(attackDamage);
            }
        }

        enemy.EndAttack(attackCooldown);
    }
}