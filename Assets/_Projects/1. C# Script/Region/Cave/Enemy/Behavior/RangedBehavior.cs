using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "Ranged Behavior", menuName = "Procedural/Enemy/Ranged")]
public class RangedBehavior : EnemyBehavior
{
    public GameObject projectilePrefab;
    public float projectileSpeed = 8f;
    public float fireWindup = 0.3f;
    public float optimalRange = 6f;
    public float retreatRange = 3f;

    public override bool OnInRange(Enemy enemy, Transform player, float deltaTime){
        float dist = Enemy.FlatDistance(enemy.transform.position, player.position);

        if(dist < retreatRange){
            enemy.Retreat(player.position, enemy.Data.moveSpeed);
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

        if(projectilePrefab == null){
            Debug.LogWarning("RangedBehavior: projectilePrefab is not assigned!");
            enemy.EndAttack(attackCooldown);
            yield break;
        }

        Vector3 dir3 = player.position - enemy.transform.position;
        dir3.y = 0f;
        Vector2 dir = dir3.sqrMagnitude > 0.0001f ? new Vector2(dir3.x, dir3.z).normalized : Vector2.up;

        GameObject proj = Object.Instantiate(projectilePrefab, enemy.transform.position, Quaternion.identity);
        EnemyProjectile ep = proj.GetComponent<EnemyProjectile>();
        if(ep != null) ep.Setup(dir, projectileSpeed, enemy.Damage);
        else Debug.LogWarning("RangedBehavior: EnemyProjectile component not found on prefab!");

        enemy.EndAttack(attackCooldown);
    }
}