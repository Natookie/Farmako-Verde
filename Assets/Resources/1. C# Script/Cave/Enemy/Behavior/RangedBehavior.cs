using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "Ranged Behavior", menuName = "Procedural/Enemy/Ranged")]
public class RangedBehavior : EnemyBehavior
{
    public GameObject projectilePrefab;
    public float projectileSpeed = 8f;
    public float projectileDamage = 10f;
    public float fireWindup = 0.3f;
    public float optimalRange = 6f;
    public float retreatRange = 3f;

    public override bool OnInRange(Enemy enemy, Transform player, float deltaTime){
        float dist = Vector2.Distance(enemy.transform.position, player.position);

        if(dist < retreatRange){
            Vector2 away = ((Vector2)enemy.transform.position - (Vector2)player.position).normalized;
            enemy.transform.position += (Vector3)(away * enemy.Data.moveSpeed * deltaTime);
            return true;
        }

        if(!enemy.IsAttackReady()) return false;
        if(enemy.IsMidAttack()) return false;

        enemy.StartCoroutine(FireAttack(enemy, player));
        return true;
    }

    IEnumerator FireAttack(Enemy enemy, Transform player){
        enemy.BeginAttack();

        float t = 0f;
        while(t < fireWindup){
            t += Time.deltaTime;
            yield return null;
        }

        if(player == null){
            enemy.EndAttack(attackCooldown);
            yield break;
        }

        if(projectilePrefab != null){
            Vector2 dir = ((Vector2)player.position - (Vector2)enemy.transform.position).normalized;
            GameObject proj = Object.Instantiate(projectilePrefab, enemy.transform.position, Quaternion.identity);
            EnemyProjectile ep = proj.GetComponent<EnemyProjectile>();
            if(ep != null) ep.Setup(dir, projectileSpeed, projectileDamage);
        }

        enemy.EndAttack(attackCooldown);
    }
}