using UnityEngine;
using System.Collections;
using NaughtyAttributes;

[RequireComponent(typeof(SpriteRenderer))]
public class EnemyEffect : MonoBehaviour
{
    [Header("MATERIAL")]
    [SerializeField] private Material sourceMaterial;
    [SerializeField] private string colorProperty = "_SpriteColor";
    [SerializeField] private string opacityProperty = "_Opacity";

    [Header("HIT FLASH")]
    [SerializeField] private Color hitColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private float flashInDuration = 0.05f;
    [SerializeField] private float flashHoldDuration = 0.05f;
    [SerializeField] private float flashOutDuration = 0.1f;

    [Header("DEATH KNOCKBACK")]
    [SerializeField] private float deathKnockbackForce = 12f;
    [SerializeField] private float deathBounceDamping = 0.8f;
    [SerializeField] private int maxBounces = 5;

    [Header("DEATH VISUAL")]
    [SerializeField] private Color deathColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    [SerializeField] private float deathFadeDuration = 0.6f;
    [SerializeField] private Vector2 deathWaitRange = new Vector2(1.5f, 3f);

    [Header("REFERENCES")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody body;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isDead;

    private Enemy enemy;
    private Material runtimeMaterial;
    private Color baseColor;
    private float baseOpacity = 1f;
    private Coroutine flashRoutine;
    private int bounceCount;

    void Awake(){
        if(spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if(body == null) body = GetComponentInParent<Rigidbody>();
        if(enemy == null) enemy = GetComponentInParent<Enemy>();

        baseColor = spriteRenderer != null ? spriteRenderer.color : Color.white;

        if(sourceMaterial != null){
            runtimeMaterial = new Material(sourceMaterial);
            if(spriteRenderer != null) spriteRenderer.material = runtimeMaterial;

            if(runtimeMaterial.HasProperty(colorProperty))
                baseColor = runtimeMaterial.GetColor(colorProperty);

            if(runtimeMaterial.HasProperty(opacityProperty))
                baseOpacity = runtimeMaterial.GetFloat(opacityProperty);
        }
        else{
            Debug.LogWarning($"{name}: sourceMaterial is not assigned. EnemyEffect won't render.", this);
        }

        if(enemy != null){
            enemy.OnHit += HandleHit;
            enemy.OnDeath += HandleDeath;
        }
    }

    void OnDestroy(){
        if(enemy != null){
            enemy.OnHit -= HandleHit;
            enemy.OnDeath -= HandleDeath;
        }

        if(runtimeMaterial != null){
            Destroy(runtimeMaterial);
            runtimeMaterial = null;
        }
    }

    void HandleHit(){
        if(isDead) return;
        if(runtimeMaterial == null) return;

        if(flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine(){
        Color currentColor = GetColor();
        float t = 0f;

        while(t < 1f){
            t += Time.deltaTime / Mathf.Max(0.01f, flashInDuration);
            SetColor(Color.Lerp(currentColor, hitColor, Mathf.Clamp01(t)));
            yield return null;
        }

        SetColor(hitColor);
        yield return new WaitForSeconds(flashHoldDuration);

        t = 0f;
        Color from = GetColor();

        while(t < 1f){
            t += Time.deltaTime / Mathf.Max(0.01f, flashOutDuration);
            SetColor(Color.Lerp(from, baseColor, Mathf.Clamp01(t)));
            yield return null;
        }

        SetColor(baseColor);
        flashRoutine = null;
    }

    void HandleDeath(){
        if(isDead) return;
        isDead = true;

        if(flashRoutine != null){
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        SetColor(baseColor);

        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine(){
        ApplyDeathKnockback();

        Color from = GetColor();
        float t = 0f;

        while(t < 1f){
            t += Time.deltaTime / 0.15f;
            SetColor(Color.Lerp(from, deathColor, Mathf.Clamp01(t)));
            yield return null;
        }

        SetColor(deathColor);

        yield return new WaitForSeconds(Random.Range(deathWaitRange.x, deathWaitRange.y));

        t = 0f;
        float fadeFrom = GetOpacity();

        while(t < 1f){
            t += Time.deltaTime / Mathf.Max(0.01f, deathFadeDuration);
            SetOpacity(Mathf.Lerp(fadeFrom, 0f, Mathf.Clamp01(t)));
            yield return null;
        }

        SetOpacity(0f);

        Destroy(enemy != null ? enemy.gameObject : gameObject);
    }

    void ApplyDeathKnockback(){
        if(body == null) return;

        Vector3 dir = Vector3.zero;

        if(enemy != null && enemy.Player != null){
            dir = enemy.transform.position - enemy.Player.position;
            dir.y = 0f;
        }

        if(dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitSphere;
        dir.y = 0f;
        dir.Normalize();

        body.linearVelocity = Vector3.zero;
        body.AddForce(dir * deathKnockbackForce, ForceMode.Impulse);
    }

    void OnCollisionEnter(Collision collision){
        if(!isDead) return;
        if(bounceCount >= maxBounces) return;

        bounceCount++;

        if(body == null) return;

        Vector3 vel = body.linearVelocity;
        vel.y = Mathf.Abs(vel.y) * deathBounceDamping;
        body.linearVelocity = new Vector3(vel.x * deathBounceDamping, vel.y, vel.z * deathBounceDamping);
    }

    #region MATERIAL HELPERS
    Color GetColor(){
        if(runtimeMaterial != null && runtimeMaterial.HasProperty(colorProperty))
            return runtimeMaterial.GetColor(colorProperty);
        return baseColor;
    }

    void SetColor(Color c){
        if(runtimeMaterial != null && runtimeMaterial.HasProperty(colorProperty))
            runtimeMaterial.SetColor(colorProperty, c);
    }

    float GetOpacity(){
        if(runtimeMaterial != null && runtimeMaterial.HasProperty(opacityProperty))
            return runtimeMaterial.GetFloat(opacityProperty);
        return baseOpacity;
    }

    void SetOpacity(float v){
        if(runtimeMaterial != null && runtimeMaterial.HasProperty(opacityProperty))
            runtimeMaterial.SetFloat(opacityProperty, v);
    }
    #endregion
}