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
    private SpriteRenderer sr;

    private Pathfinder pathfinder = new Pathfinder();
    private List<Vector2Int> currentPath;
    private int pathIndex;
    private float pathRefreshTimer;
    private Vector2Int lastGoalTile = new Vector2Int(int.MinValue, int.MinValue);
    private const float PATH_REFRESH_RATE = 0.3f;
    private float noPathTimer;

    private enum State { Idle, Chase, Return }

    private bool midAttack;
    private float attackCooldownTimer;

    public Rigidbody Body => rb;
    public Transform Player => player;
    public float Damage => data != null ? data.damage : 0f;

    public event System.Action OnHit;
    public event System.Action OnDeath;

    void Awake(){
        rb = GetComponent<Rigidbody>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void Setup(EnemyData enemyData, float difficultyMultiplier, GameObject p){
        data = enemyData;
        currentHealth = data.health * difficultyMultiplier;
        spawnPoint = transform.position;
        sr.sprite = enemyData.enemySprite;
        if(p != null) player = p.transform;
    }

    void Update(){
        if(data == null) return;
        if(player == null) return;
        if(currentHealth <= 0f) return;

        attackCooldownTimer -= Time.deltaTime;

        float distToPlayer = FlatDistance(transform.position, player.position);
        float distFromSpawn = FlatDistance(transform.position, spawnPoint);

        UpdateState(distToPlayer, distFromSpawn);

        switch(state){
            case State.Chase: UpdateChase(distToPlayer); break;
            case State.Return: UpdateReturn(); break;
            case State.Idle: rb.linearVelocity = Vector3.zero; break;
        }
    }

    void UpdateState(float distToPlayer, float distFromSpawn){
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
    }

    float EffectiveAttackRange(){
        float max = data.attackRange;
        if(data.behaviors != null)
            foreach(var b in data.behaviors)
                if(b != null && b.attackRange > max) max = b.attackRange;
        return max;
    }

    void UpdateChase(float distToPlayer){
        if(midAttack){
            rb.linearVelocity = Vector3.zero;
            return;
        }

        if(distToPlayer <= EffectiveAttackRange()){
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
            noPathTimer = 0f;
            lastGoalTile = new Vector2Int(int.MinValue, int.MinValue);
            return;
        }

        MoveTowards(spawnPoint, data.moveSpeed);
    }

    void TryBehaviorsInRange(){
        if(midAttack) return;
        if(data.behaviors == null || data.behaviors.Length == 0) return;

        float totalWeight = 0f;
        for(int i = 0; i < data.behaviors.Length; i++){
            var b = data.behaviors[i];
            if(b == null) continue;
            totalWeight += Mathf.Max(0f, b.behaviorWeight);
        }

        if(totalWeight <= 0f) return;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        for(int i = 0; i < data.behaviors.Length; i++){
            var b = data.behaviors[i];
            if(b == null) continue;
            cumulative += Mathf.Max(0f, b.behaviorWeight);
            if(roll <= cumulative){
                b.OnInRange(this, player, Time.deltaTime);
                return;
            }
        }
    }

    void MoveTowards(Vector3 target, float speed){
        if(GridManager.Instance == null || GridManager.Instance.GetWalkable().Count == 0){
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if(dir.sqrMagnitude < 0.0001f){
                rb.linearVelocity = Vector3.zero;
                return;
            }
            rb.linearVelocity = dir.normalized * speed;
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
            noPathTimer += Time.deltaTime;
            if(noPathTimer > 3f && state == State.Return) state = State.Idle;
            return;
        }

        noPathTimer = 0f;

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

        Vector3 dir2 = waypoint - transform.position;
        dir2.y = 0f;
        if(dir2.sqrMagnitude < 0.0001f){
            rb.linearVelocity = Vector3.zero;
            return;
        }
        rb.linearVelocity = dir2.normalized * speed;
    }

    public void Retreat(Vector3 awayFrom, float speed){
        Vector3 dir = transform.position - awayFrom;
        dir.y = 0f;
        if(dir.sqrMagnitude < 0.0001f){
            rb.linearVelocity = Vector3.zero;
            return;
        }
        rb.linearVelocity = dir.normalized * speed;
    }

    public static float FlatDistance(Vector3 a, Vector3 b){
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    public void ApplyDash(Vector3 direction, float speed){
        Vector3 dir = direction;
        dir.y = 0f;
        if(dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        rb.linearVelocity = dir * speed;
    }

    public void MoveToPoint(Vector3 target, float speed) => MoveTowards(target, speed);
    public bool IsAttackReady() => attackCooldownTimer <= 0f && !midAttack;
    public bool IsMidAttack() => midAttack;
    public void BeginAttack() => midAttack = true;
    public void EndAttack(float cooldown){
        midAttack = false;
        attackCooldownTimer = cooldown;
    }

    public void TakeDamage(float amount){
        if(currentHealth <= 0f) return;

        currentHealth -= amount;

        if(CaveRunStats.Instance != null) CaveRunStats.Instance.AddDamageDealt(amount);
        OnHit?.Invoke();
        CameraController.Instance.Shake();

        if(currentHealth <= 0f) Die();
    }

    void Die(){
        if(data != null && data.lootTable != null) data.lootTable.RollAndSpawn(transform.position);

        if(CaveRunStats.Instance != null)
            CaveRunStats.Instance.AddEnemyKill();

        OnDeath?.Invoke();

        if(GetComponentInChildren<EnemyEffect>() == null){
            Debug.Log("Effect is missing");
            Destroy(gameObject);
        }
    }

    void OnDrawGizmosSelected(){
        if(data == null) return;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, data.aggroRange);

        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, EffectiveAttackRange());

        Gizmos.color = new Color(0f, 0.5f, 1f, 0.3f);
        Vector3 sp = Application.isPlaying ? spawnPoint : transform.position;
        Gizmos.DrawWireSphere(sp, data.leashRange);
    }
}