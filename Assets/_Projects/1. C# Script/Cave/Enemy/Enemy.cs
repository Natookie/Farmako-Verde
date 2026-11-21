using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour, IEnemy
{
    [Header("QUICK DEBUG")]
    [SerializeField] private bool showDebug;
    [SerializeField] private Color gizmoColor = Color.red;
    [ShowIf("showDebug"), ReadOnly] State state = State.Idle;

    private EnemyData data;
    public EnemyData Data => data;

    private float currentHealth;
    private Vector3 spawnPoint;
    private Transform player;
    private Rigidbody rb;

    private Pathfinder pathfinder = new Pathfinder();
    private List<Vector2Int> currentPath;
    private int pathIndex;
    private float pathRefreshTimer;
    private Vector2Int lastGoalTile = new Vector2Int(int.MinValue, int.MinValue);
    private const float PATH_REFRESH_RATE = 0.3f;

    private enum State { Idle, Chase, Return }

    private bool midAttack;
    private float attackCooldownTimer;

    void Awake(){
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public void Setup(EnemyData enemyData, float difficultyMultiplier, GameObject p){
        data = enemyData;
        currentHealth = data.health * difficultyMultiplier;
        spawnPoint = transform.position;
        if(p != null) player = p.transform;
    }

    void Update(){
        if(data == null) return;
        if(player == null) return;

        attackCooldownTimer -= Time.deltaTime;
        float distToPlayer = FlatDistance(transform.position, player.position);
        float distFromSpawn = FlatDistance(transform.position, spawnPoint);

        switch(state){
            case State.Idle:
                if(distToPlayer <= data.aggroRange) state = State.Chase;
                break;
            case State.Chase:
                if(distFromSpawn > data.leashRange) state = State.Return;
                else if(distToPlayer > data.aggroRange * 1.5f) state = State.Return;
                break;
            case State.Return:
                if(distFromSpawn < 0.5f) state = State.Idle;
                else if(distToPlayer <= data.aggroRange * 0.8f && distFromSpawn < data.leashRange * 0.5f) state = State.Chase;
                break;
        }

        switch(state){
            case State.Chase: UpdateChase(distToPlayer); break;
            case State.Return: UpdateReturn(); break;
            case State.Idle: rb.linearVelocity = Vector3.zero; break;
        }
    }

    void UpdateChase(float distToPlayer){
        if(distToPlayer <= data.attackRange){
            TryBehaviorsInRange();
            rb.linearVelocity = Vector3.zero;
            return;
        }

        MoveTowards(player.position, data.moveSpeed);
        foreach(var b in data.behaviors) b.OnChase(this, player, Time.deltaTime);
    }

    void UpdateReturn(){
        float distFromSpawn = FlatDistance(transform.position, spawnPoint);
        if(distFromSpawn < 0.5f){
            rb.linearVelocity = Vector3.zero;
            currentPath = null;
            pathIndex = 0;
            lastGoalTile = new Vector2Int(int.MinValue, int.MinValue);
            return;
        }

        MoveTowards(spawnPoint, data.moveSpeed);
    }

    void TryBehaviorsInRange(){
        if(midAttack) return;

        foreach(var b in data.behaviors)
            if(b.OnInRange(this, player, Time.deltaTime)) return;
    }

    void MoveTowards(Vector3 target, float speed){
        if(GridManager.Instance == null || GridManager.Instance.GetWalkable().Count == 0){
            Vector3 dir = (target - transform.position).normalized;
            dir.y = 0f;
            rb.linearVelocity = dir * speed;
            return;
        }

        Vector2Int myTile = GridManager.Instance.WorldToTile(transform.position);
        Vector2Int targetTile = GridManager.Instance.WorldToTile(target);

        pathRefreshTimer -= Time.deltaTime;

        bool goalChanged = (targetTile - lastGoalTile).sqrMagnitude > 2;
        bool needRepath = currentPath == null
                        || pathIndex >= currentPath.Count
                        || goalChanged
                        || pathRefreshTimer <= 0f;

        if(needRepath){
            currentPath = pathfinder.FindPath(myTile, targetTile, GridManager.Instance.GetWalkable());
            pathIndex = 0;
            lastGoalTile = targetTile;
            pathRefreshTimer = PATH_REFRESH_RATE;

            if(currentPath != null && currentPath.Count > 0 && currentPath[0] == myTile)
                pathIndex = 1;
        }

        if(currentPath == null || currentPath.Count == 0 || pathIndex >= currentPath.Count){
            rb.linearVelocity = Vector3.zero;
            return;
        }

        Vector3 waypoint = GridManager.Instance.TileToWorld(currentPath[pathIndex]);
        float distToWaypoint = FlatDistance(transform.position, waypoint);

        if(distToWaypoint < 0.2f){
            pathIndex++;
            if(pathIndex >= currentPath.Count){
                rb.linearVelocity = Vector3.zero;
                return;
            }
            waypoint = GridManager.Instance.TileToWorld(currentPath[pathIndex]);
        }

        Vector3 dir2 = (waypoint - transform.position).normalized;
        dir2.y = 0f;
        rb.linearVelocity = dir2 * speed;
    }

    static float FlatDistance(Vector3 a, Vector3 b){
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    public bool IsAttackReady() => attackCooldownTimer <= 0f && !midAttack;
    public bool IsMidAttack() => midAttack;
    public void BeginAttack() => midAttack = true;
    public void EndAttack(float cooldown){
        midAttack = false;
        attackCooldownTimer = cooldown;
    }

    public void TakeDamage(float amount){
        currentHealth -= amount;
        if(currentHealth <= 0f) Die();
    }

    void Die(){
        if(data.lootTable != null) data.lootTable.RollAndSpawn(transform.position);
        Destroy(gameObject);
    }

    void OnDrawGizmosSelected(){
        if(data == null) return;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, data.aggroRange);

        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, data.attackRange);

        Gizmos.color = new Color(0f, 0.5f, 1f, 0.3f);
        Vector3 sp = Application.isPlaying ? spawnPoint : transform.position;
        Gizmos.DrawWireSphere(sp, data.leashRange);
    }
}