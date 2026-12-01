using UnityEngine;

public static class CameraBasis
{
    private static Transform cachedCamera;
    private static Vector3 forward = Vector3.forward;
    private static Vector3 right = Vector3.right;
    private static float yaw;

    public static Transform Camera => cachedCamera;
    public static Vector3 Forward => forward;
    public static Vector3 Right => right;
    public static float Yaw => yaw;

    public static void SetCamera(Transform cameraTransform){
        cachedCamera = cameraTransform;
        Refresh();
    }

    public static void Refresh(){
        if(cachedCamera == null){
            forward = Vector3.forward;
            right = Vector3.right;
            yaw = 0f;
            return;
        }

        forward = cachedCamera.forward;
        forward.y = 0f;
        if(forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        else forward.Normalize();

        right = cachedCamera.right;
        right.y = 0f;
        if(right.sqrMagnitude < 0.0001f) right = Vector3.right;
        else right.Normalize();

        yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
    }

    public static Vector3 ToLocal(Vector3 worldDirection){
        worldDirection.y = 0f;
        if(worldDirection.sqrMagnitude < 0.0001f) return Vector3.zero;
        worldDirection.Normalize();
        float x = Vector3.Dot(worldDirection, right);
        float z = Vector3.Dot(worldDirection, forward);
        return new Vector3(x, 0f, z);
    }

    public static Vector3 ToWorld(Vector3 localDirection){
        return forward * localDirection.z + right * localDirection.x;
    }

    public static float AngleOf(Vector3 worldDirection){
        Vector3 local = ToLocal(worldDirection);
        return Mathf.Atan2(local.z, local.x) * Mathf.Rad2Deg;
    }
}