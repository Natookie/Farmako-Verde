using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "Charger Behavior", menuName = "Procedural/Enemy/Charger")]
public class ChargerBehavior : EnemyBehavior
{
    [Header("CHARGE")]
    public float windupTime = 0.5f;
    public float dashSpeed = 12f;
    public float dashDuration = 1f;
    public float returnSpeed = 6f;
    public float returnTimeout = 3f;
    public float recoveryTime = 0.6f;
    public float contactRadius = 1.5f;
    public float contactDamageMultiplier = 1.5f;
    public float arriveThreshold = 0.25f;

    [Header("TRIGGER")]
    public float triggerRange = 7f;
    public float minRange = 2f;

    public override bool OnInRange(Enemy enemy, Transform player, float deltaTime){
        if(!enemy.IsAttackReady()) return false;
        if(enemy.IsMidAttack()) return false;
        if(player == null) return false;

        float dist = Enemy.FlatDistance(enemy.transform.position, player.position);
        if(dist > triggerRange) return false;

        enemy.StartCoroutine(ChargeSequence(enemy, player));
        return true;
    }

    IEnumerator ChargeSequence(Enemy enemy, Transform player){
        enemy.BeginAttack();

        Vector3 startPos = enemy.transform.position;

        float t = 0f;
        while(t < windupTime){
            t += Time.deltaTime;
            if(player == null){
                enemy.EndAttack(recoveryTime);
                yield break;
            }

            float dist = Enemy.FlatDistance(enemy.transform.position, player.position);
            if(dist < minRange)
                enemy.Retreat(player.position, enemy.Data.moveSpeed);

            yield return null;
        }

        Vector3 lockedTarget = player.position;
        lockedTarget.y = enemy.transform.position.y;

        Vector3 chargeDir = lockedTarget - enemy.transform.position;
        chargeDir.y = 0f;
        float targetDistance = chargeDir.magnitude;
        if(targetDistance < 0.0001f){
            enemy.EndAttack(recoveryTime);
            yield break;
        }
        chargeDir.Normalize();

        Collider enemyCol = enemy.GetComponent<Collider>();
        bool wasTrigger = false;
        if(enemyCol != null){
            wasTrigger = enemyCol.isTrigger;
            enemyCol.isTrigger = true;
        }

        bool hasHit = false;
        float dashTimer = 0f;
        float travelled = 0f;

        while(travelled < targetDistance && dashTimer < dashDuration){
            float step = dashSpeed * Time.deltaTime;
            dashTimer += Time.deltaTime;
            travelled += step;

            enemy.ApplyDash(chargeDir, dashSpeed);

            if(!hasHit){
                hasHit = TryContactDamage(enemy, contactDamageMultiplier);
                if(hasHit) break;
            }

            yield return null;
        }

        enemy.ApplyDash(Vector3.zero, 0f);

        if(enemyCol != null) enemyCol.isTrigger = wasTrigger;

        float returnTimer = 0f;
        while(returnTimer < returnTimeout){
            returnTimer += Time.deltaTime;

            Vector3 toStart = startPos - enemy.transform.position;
            toStart.y = 0f;

            if(toStart.magnitude <= arriveThreshold) break;

            enemy.MoveToPoint(startPos, returnSpeed);
            yield return null;
        }

        enemy.ApplyDash(Vector3.zero, 0f);
        enemy.EndAttack(attackCooldown + recoveryTime);
    }

    bool TryContactDamage(Enemy enemy, float damageMultiplier){
        if(enemy.Player == null) return false;

        float dist = Enemy.FlatDistance(enemy.transform.position, enemy.Player.position);
        if(dist > contactRadius) return false;

        IDamageable damageable = enemy.Player.GetComponentInParent<IDamageable>();
        if(damageable == null) return false;

        damageable.TakeDamage(enemy.Damage * damageMultiplier);
        return true;
    }
}