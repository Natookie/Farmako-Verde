using UnityEngine;

public class TransformSpeedSource : MonoBehaviour, ISpeedProvider
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothing = 0.2f;

    private Vector3 lastPosition;
    private float smoothedSpeed;

    public float FlatSpeed => smoothedSpeed;

    void Awake(){
        if(target == null) target = transform;
        lastPosition = target.position;
    }

    void Update(){
        Vector3 current = target.position;
        Vector3 delta = current - lastPosition;
        delta.y = 0f;

        float instantSpeed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;

        smoothedSpeed = smoothing > 0f
            ? Mathf.Lerp(smoothedSpeed, instantSpeed, 1f - Mathf.Exp(-Time.deltaTime / smoothing))
            : instantSpeed;

        lastPosition = current;
    }
}