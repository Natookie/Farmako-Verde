using UnityEngine;
using NaughtyAttributes;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class PlayerProjectile : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private float speed = 10f;

    [Header("DEATH EFFECT")]
    [SerializeField] private float deathDuration = 0.15f;
    [SerializeField] private AnimationCurve deathScale = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    [SerializeField] private AnimationCurve deathAlpha = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("REFERENCES")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private SpriteRenderer spriteRenderer;

    #pragma warning disable CS0414
    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public float currentDamage;
    [ShowIf("enableDebugInfo")] public bool isCrit;
    [ShowIf("enableDebugInfo")] public Vector2 direction;
    #pragma warning restore CS0414

    private float despawnTimer;
    private bool dying;
    private Vector3 baseScale;
    private Coroutine deathRoutine;

    void Awake(){
        if(rb == null) rb = GetComponent<Rigidbody>();
        if(spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    public void Setup(Vector2 dir, float dmg, bool crit){
        direction = dir.normalized;
        currentDamage = dmg;
        isCrit = crit;
        despawnTimer = lifetime;
        dying = false;

        if(deathRoutine != null){
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }

        transform.localScale = baseScale;

        if(spriteRenderer != null){
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        if(rb != null) rb.linearVelocity = Vector3.zero;
    }

    void FixedUpdate(){
        if(dying){
            if(rb != null) rb.linearVelocity = Vector3.zero;
            return;
        }

        if(rb != null)
            rb.linearVelocity = new Vector3(direction.x, 0f, direction.y) * speed;
    }

    void Update(){
        if(dying) return;

        despawnTimer -= Time.deltaTime;
        if(despawnTimer <= 0f) BeginDeath();
    }

    void OnTriggerEnter(Collider other){
        if(dying) return;
        if(other.CompareTag("Player")) return;

        EnemyHitbox3DProxy proxy = other.GetComponent<EnemyHitbox3DProxy>();
        if(proxy != null){
            proxy.ApplyDamage(currentDamage);
            BeginDeath();
            return;
        }
    }

    void OnCollisionEnter(Collision collision){
        if(dying) return;
        if(collision.collider.CompareTag("Player")) return;
        BeginDeath();
    }

    void BeginDeath(){
        if(dying) return;
        dying = true;

        if(rb != null) rb.linearVelocity = Vector3.zero;

        if(deathRoutine != null) StopCoroutine(deathRoutine);
        deathRoutine = StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine(){
        float t = 0f;

        while(t < 1f){
            t += Time.deltaTime / Mathf.Max(0.01f, deathDuration);
            float e = Mathf.Clamp01(t);

            transform.localScale = baseScale * deathScale.Evaluate(e);

            if(spriteRenderer != null){
                Color c = spriteRenderer.color;
                c.a = deathAlpha.Evaluate(e);
                spriteRenderer.color = c;
            }

            yield return null;
        }

        deathRoutine = null;

        if(UniversalPool.Instance != null)
            UniversalPool.Instance.Release(this);
    }

    void OnDisable(){
        if(deathRoutine != null){
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }

        dying = false;
        transform.localScale = baseScale;

        if(spriteRenderer != null){
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }
    }
}