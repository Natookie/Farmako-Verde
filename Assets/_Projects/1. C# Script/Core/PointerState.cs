using UnityEngine;
using UnityEngine.InputSystem;
using Nova;
using NovaSamples.UIControls;
using System.Collections.Generic;

public static class PointerState
{
    private static Camera cachedUICamera;
    private static readonly List<UIBlockHit> hitBuffer = new List<UIBlockHit>(8);
    private static readonly Dictionary<UIBlock, bool> interactableCache = new Dictionary<UIBlock, bool>();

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

            if(HasInteractable(block)) return true;
        }

        return false;
    }

    private static bool HasInteractable(UIBlock block){
        if(interactableCache.TryGetValue(block, out bool cached)) return cached;

        bool has = block.GetComponentInParent<Interactable>() != null;
        interactableCache[block] = has;
        return has;
    }

    public static bool TryRaycastUI(out UIBlockHit hit){
        hit = default;
        if(Mouse.current == null) return false;

        Camera cam = GetUICamera();
        if(cam == null) return false;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        return Interaction.Raycast(ray, out hit);
    }

    public static void ResetCache(){
        cachedUICamera = null;
        interactableCache.Clear();
    }
}