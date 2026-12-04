using UnityEngine;
using NaughtyAttributes;

public class CameraRelativeBillboard : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float smoothTime = 0.05f;
    [SerializeField] private bool lockX = true;
    [SerializeField] private bool lockZ = true;

    [Header("QUICK DEBUG")]
    [ReadOnly] public float targetYaw;

    private float yawVelocity;
    private SpriteRenderer sr;

    void Start(){
        sr = GetComponent<SpriteRenderer>();
        if(sr != null) sr.sortingOrder = 0;
    }

    void OnEnable(){
        if(CameraBasis.Camera == null && Camera.main != null)
            CameraBasis.SetCamera(Camera.main.transform);
    }

    void LateUpdate(){
        CameraBasis.Refresh();
        targetYaw = CameraBasis.Yaw;

        float currentY = transform.eulerAngles.y;
        float smoothedY = Mathf.SmoothDampAngle(currentY, targetYaw, ref yawVelocity, smoothTime);

        float x = lockX ? 0f : transform.eulerAngles.x;
        float z = lockZ ? 0f : transform.eulerAngles.z;
        transform.rotation = Quaternion.Euler(x, smoothedY, z);
    }
}