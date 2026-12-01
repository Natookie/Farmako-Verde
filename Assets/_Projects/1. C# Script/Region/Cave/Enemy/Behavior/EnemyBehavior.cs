using UnityEngine;

public abstract class EnemyBehavior : ScriptableObject
{
    [Header("BEHAVIOR SETTINGS")]
    public float attackRange = 1.5f;
    public float attackCooldown = 1f;
    public float behaviorWeight = 1f;

    public virtual bool OnInRange(Enemy enemy, Transform player, float deltaTime) => false;
    public virtual void OnChase(Enemy enemy, Transform player, float deltaTime){}
    public virtual void OnEnterRange(Enemy enemy, Transform player){}
    public virtual void OnExitRange(Enemy enemy, Transform player){}
}