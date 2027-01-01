using UnityEngine;
using UnityEngine.InputSystem;
using System;

[RequireComponent(typeof(PlayerInputHandler))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerStamina))]
[RequireComponent(typeof(PlayerInteractor))]
[RequireComponent(typeof(PlayerExp))]
public class PlayerLogic : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private PlayerUI playerUI;
    [SerializeField] private HUDUI hudUI;
    [Space(10)]
    [SerializeField] private GameObject playerLight;

    private PlayerInputHandler input;
    private PlayerMovement movement;
    private PlayerStamina stamina;
    private PlayerInteractor interactor;
    private PlayerCombat combat;
    private PlayerExp exp;

    void Awake(){
        input = GetComponent<PlayerInputHandler>();
        movement = GetComponent<PlayerMovement>();
        stamina = GetComponent<PlayerStamina>();
        interactor = GetComponent<PlayerInteractor>();
        combat = GetComponent<PlayerCombat>();
        exp = GetComponent<PlayerExp>();

        stamina.OnStaminaChanged += (s, m) => playerUI.UpdateStamina(s, m);
        combat.OnHealthChanged += (h, m, k) => playerUI.UpdateHealth(h, m, k);
        exp.OnExpChanged += (c, r, k) => playerUI.UpdateExp(c, r, k);
        exp.OnLevelChanged += l => playerUI.UpdateLevel(l);
        movement.OnLanded += (distance, point) => {
            VfxManager.Instance.PlayDirtPuff(point);
        };
    }

    void Update(){
        input.Poll();

        bool panelWasOpen = PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen;

        HandlePanels();
        HandleHotbar();
        HandleCameraControl();

        if(input.questTogglePressed && hudUI != null) hudUI.ToggleQuestContent();

        movement.SetInput(input.movementInput);
        movement.Tick(Time.deltaTime);

        if(input.dashPressed && stamina.CanDash() && !movement.isDashing){
            stamina.ConsumeDash();
            movement.TryStartDash(GetDashDirection());
        }

        if(input.interactPressed && !panelWasOpen) interactor.TryInteract();

        if(movement.IsSprinting) stamina.DrainSprint(Time.deltaTime);
        else stamina.TickRegen(Time.deltaTime);

        if(movement.IsSprinting && stamina.IsEmpty()) movement.StopSprint();
    }

    void FixedUpdate() => movement.ApplyMovement();

    void HandlePanels(){
        if(input.escapePressed) PanelManager.Instance.CloseCurrentPanel();
        if(input.interactPressed) PanelManager.Instance.CloseCurrentPanel();
        if(input.inventoryPressed) PanelManager.Instance.ToggleInventory();
    }

    void HandleHotbar(){
        if(input.toolIndexPressed >= 0) InventoryUI.Instance.SelectTool(input.toolIndexPressed);
        if(input.flexSlotPressed >= 0) InventoryUI.Instance.SelectFlex(input.flexSlotPressed);
        if(input.tabPressed) InventoryUI.Instance.CycleTool(1);
        if(input.scrollDelta != 0) InventoryUI.Instance.CycleFlex(input.scrollDelta);
    }

    void HandleCameraControl(){
        if(!input.altPressed) return;

        CinemachineOrbitCameraControl cam = CameraController.Instance.OrbitalCamera;
        if(cam == null) return;

        switch(cam.MoveMode){
            case CinemachineOrbitCameraControl.CameraMoveMode.DeadZone:
                cam.SetOrbitFrozen(!cam.isFrozen);
                break;

            case CinemachineOrbitCameraControl.CameraMoveMode.RightMouseDrag:
                cam.ToggleCursorLocked();
                break;
        }
    }

    Vector3 GetDashDirection(){
        if(input.movementInput != Vector2.zero)
            return new Vector3(input.movementInput.x, 0f, input.movementInput.y).normalized;
        Vector3 mp = Mouse.current.position.ReadValue();
        mp.z = 0f;
        Vector3 wp = Camera.main.ScreenToWorldPoint(mp);
        Vector3 dir = wp - transform.position;
        dir.y = 0f;
        return dir.normalized;
    }

    public bool IsInvincible() => movement.IsInvincible;
    public bool IsTpsMode(){
        CinemachineOrbitCameraControl cam = CameraController.Instance != null
            ? CameraController.Instance.OrbitalCamera
            : null;

        return cam != null && cam.isCursorLocked;
    }
}