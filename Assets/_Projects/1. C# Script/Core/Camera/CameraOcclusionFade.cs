
using System.Collections.Generic;
using UnityEngine;

public class CameraOcclusionFade : MonoBehaviour
{
    [Header("REFEREMCES")]
    [SerializeField] private Camera cam;
    [SerializeField] private Transform target;

    [Header("DETECTION")]
    [SerializeField] private LayerMask obstructionMask;
    [SerializeField, Min(0.01f)] private float castRadius = 0.2f;
    [SerializeField, Min(0.1f)] private float maxDistance = 50f;

    [Header("SHADER SETTINGS")]
    [SerializeField, Range(0f, 1f)] private float fadeStrength = 0.95f;
    [SerializeField, Range(0.01f, 1f)] private float fadeRadius = 0.15f;
    [SerializeField, Range(0.001f, 0.5f)] private float fadeSoftness = 0.04f;

    [Header("FADE ADINMATION")]
    [SerializeField, Min(0.01f)] private float fadeInSpeed = 8f;
    [SerializeField, Min(0.01f)] private float fadeOutSpeed = 5f;

    private static readonly int PlayerScreenPosID = Shader.PropertyToID("_PlayerScreenPos");
    private static readonly int RadiusID = Shader.PropertyToID("_Radius");
    private static readonly int SoftnessID = Shader.PropertyToID("_Softness");
    private static readonly int FadeStrengthID = Shader.PropertyToID("_FadeStrength");

    private class FadeTarget{
        public Renderer renderer;
        public MaterialPropertyBlock propertyBlock;
        public float currentFade;
        public float targetFade;
    }

    private readonly Dictionary<Renderer, FadeTarget> fadeTargets = new();
    private readonly RaycastHit[] hits = new RaycastHit[32];

    void Awake(){
        if(cam == null) cam = Camera.main;
    }

    void LateUpdate(){
        if(cam == null || target == null) return;
        DetectObstructions();
        UpdateFadeTargets();
    }

    void DetectObstructions(){
        foreach(FadeTarget fadeTarget in fadeTargets.Values) fadeTarget.targetFade = 0f;

        Vector3 direction = target.position - cam.transform.position;
        float distance = direction.magnitude;

        if(distance <= 0.001f)
            return;

        int hitCount = Physics.SphereCastNonAlloc(
            cam.transform.position,
            castRadius,
            direction.normalized,
            hits,
            Mathf.Min(distance, maxDistance),
            obstructionMask,
            QueryTriggerInteraction.Ignore
        );

        Vector3 screenPosition =
            cam.WorldToViewportPoint(target.position);

        Vector2 playerScreenPosition = new Vector2(
            screenPosition.x,
            screenPosition.y
        );

        for (int i = 0; i < hitCount; i++){
            Collider hitCollider = hits[i].collider;

            if(hitCollider == null)
                continue;

            Renderer[] renderers =
                hitCollider.GetComponentsInChildren<Renderer>();

            foreach(Renderer renderer in renderers){
                if(renderer == null)
                    continue;

                if(!fadeTargets.TryGetValue(renderer, out FadeTarget fadeTarget)){
                    fadeTarget = new FadeTarget{
                        renderer = renderer,
                        propertyBlock = new MaterialPropertyBlock(),
                        currentFade = 0f,
                        targetFade = 0f
                    };

                    fadeTargets.Add(renderer, fadeTarget);
                }

                fadeTarget.targetFade = fadeStrength;

                renderer.GetPropertyBlock(fadeTarget.propertyBlock);

                fadeTarget.propertyBlock.SetVector(
                    PlayerScreenPosID,
                    playerScreenPosition
                );

                fadeTarget.propertyBlock.SetFloat(
                    RadiusID,
                    fadeRadius
                );

                fadeTarget.propertyBlock.SetFloat(
                    SoftnessID,
                    fadeSoftness
                );

                fadeTarget.propertyBlock.SetFloat(
                    FadeStrengthID,
                    fadeTarget.currentFade
                );

                renderer.SetPropertyBlock(fadeTarget.propertyBlock);
            }
        }
    }

    void UpdateFadeTargets(){
        List<Renderer> removeList = new();

        foreach(var pair in fadeTargets){
            Renderer renderer = pair.Key;
            FadeTarget fadeTarget = pair.Value;

            if(renderer == null){
                removeList.Add(renderer);
                continue;
            }

            float speed = fadeTarget.targetFade > fadeTarget.currentFade
                ? fadeInSpeed
                : fadeOutSpeed;

            fadeTarget.currentFade = Mathf.MoveTowards(
                fadeTarget.currentFade,
                fadeTarget.targetFade,
                speed * Time.deltaTime
            );

            renderer.GetPropertyBlock(fadeTarget.propertyBlock);

            fadeTarget.propertyBlock.SetFloat(
                FadeStrengthID,
                fadeTarget.currentFade
            );

            renderer.SetPropertyBlock(fadeTarget.propertyBlock);

            if(fadeTarget.currentFade <= 0f &&
                fadeTarget.targetFade <= 0f){
                renderer.SetPropertyBlock(null);
                removeList.Add(renderer);
            }
        }

        foreach(Renderer renderer in removeList) fadeTargets.Remove(renderer);
    }

    void OnDisable(){
        foreach(var pair in fadeTargets){
            if(pair.Key != null)
                pair.Key.SetPropertyBlock(null);
        }

        fadeTargets.Clear();
    }
}
