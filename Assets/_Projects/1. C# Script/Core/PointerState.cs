using UnityEngine;
using UnityEngine.InputSystem;
using Nova;
using NovaSamples.UIControls;
using System.Collections.Generic;

public static class PointerState
{
    private static Camera cachedUICamera;
    private static readonly List<UIBlockHit> hitBuffer = new List<UIBlockHit>(8);

    private static Camera GetUICamera(){
        if(cachedUICamera != null) return cachedUICamera;

        InputManager inputManager = Object.FindFirstObjectByType<InputManager>();
        if(inputManager != null && inputManager.Cam != null){
            cachedUICamera = inputManager.Cam;
            return cachedUICamera;
        }

        cachedUICamera = Camera.main;
        return cachedUICamera;
    }

    public static bool IsPointerOverUI(){
        if(Mouse.current == null) return false;

        Camera cam = GetUICamera();
        if(cam == null) return false;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        return Interaction.Raycast(ray, out _);
    }

    public static bool IsPointerOverInteractiveUI(){
        if(Mouse.current == null) return false;

        Camera cam = GetUICamera();
        if(cam == null) return false;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

        hitBuffer.Clear();
        Interaction.RaycastAll(ray, hitBuffer);

        for(int i = 0; i < hitBuffer.Count; i++){
            UIBlock block = hitBuffer[i].UIBlock;
            if(block == null) continue;

            if(block.GetComponentInParent<Interactable>() != null) return true;
        }

        return false;
    }

    public static bool IsPointerOverBlock(UIBlock target){
        if(Mouse.current == null) return false;
        if(target == null) return false;

        Camera cam = GetUICamera();
        if(cam == null) return false;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

        hitBuffer.Clear();
        Interaction.RaycastAll(ray, hitBuffer);

        for(int i = 0; i < hitBuffer.Count; i++){
            UIBlock block = hitBuffer[i].UIBlock;
            if(block == null) continue;

            Transform t = block.transform;
            while(t != null){
                if(t == target.transform) return true;
                t = t.parent;
            }
        }

        return false;
    }

    public static bool TryRaycastUI(out UIBlockHit hit){
        hit = default;
        if(Mouse.current == null) return false;

        Camera cam = GetUICamera();
        if(cam == null) return false;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        return Interaction.Raycast(ray, out hit);
    }

    public static void ResetCache() => cachedUICamera = null;
}