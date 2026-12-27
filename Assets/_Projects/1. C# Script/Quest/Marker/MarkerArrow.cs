using UnityEngine;
using NaughtyAttributes;

public class MarkerArrow : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private Transform arrowVisual;
    [SerializeField] private Transform player;

    [Header("SETTINGS")]
    [SerializeField] private float smoothTime = 0.1f;
    [SerializeField] private Vector3 positionOffset = new Vector3(0f, 0.05f, 0f);
    [SerializeField] private float yawOffset = 0f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool hasTarget;
    [ReadOnly] public float targetYaw;
    [ReadOnly] public float smoothedYaw;

    private float yawVelocity;

    void LateUpdate(){
        if(player == null) return;

        transform.position = player.position + positionOffset;

        MarkerTarget target = MarkerManager.Instance != null
            ? MarkerManager.Instance.GetPrimaryTarget()
            : null;

        hasTarget = target != null;

        if(arrowVisual != null && arrowVisual.gameObject.activeSelf != hasTarget)
            arrowVisual.gameObject.SetActive(hasTarget);

        if(!hasTarget || arrowVisual == null) return;

        Vector3 toTarget = target.WorldPosition - transform.position;
        toTarget.y = 0f;
        if(toTarget.sqrMagnitude < 0.0001f) return;

        targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        targetYaw += yawOffset;

        smoothedYaw = Mathf.SmoothDampAngle(smoothedYaw, targetYaw, ref yawVelocity, smoothTime);
        transform.rotation = Quaternion.Euler(90f, smoothedYaw, 0f);
    }
}