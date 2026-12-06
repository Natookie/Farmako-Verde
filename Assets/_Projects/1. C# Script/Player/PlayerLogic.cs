using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInputHandler))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerStamina))]
[RequireComponent(typeof(PlayerInteractor))]
public class PlayerLogic : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private PlayerUI playerUI;

    private PlayerInputHandler input;
    private PlayerMovement movement;
    private PlayerStamina stamina;
    private PlayerInteractor interactor;
    private PlayerCombat combat;

    void Awake(){
        input = GetComponent<PlayerInputHandler>();
        movement = GetComponent<PlayerMovement>();
        stamina = GetComponent<PlayerStamina>();
        interactor = GetComponent<PlayerInteractor>();
        combat = GetComponent<PlayerCombat>();

        stamina.OnStaminaChanged += (s, m) => playerUI.UpdateStamina(s, m);
        combat.OnHealthChanged += (s, m) => playerUI.UpdateHealth(s, m);
    }

    void Update(){
        input.Poll();
        HandlePanels();
        HandleHotbar();
        HandleCameraFreeze();

        movement.SetInput(input.movementInput);
        movement.Tick(Time.deltaTime);

        if(input.dashPressed && stamina.CanDash() && !movement.isDashing){
            stamina.ConsumeDash();
            movement.TryStartDash(GetDashDirection());
        }

        if(input.interactPressed) interactor.TryInteract();

        if(movement.IsSprinting) stamina.DrainSprint(Time.deltaTime);
        else stamina.TickRegen(Time.deltaTime);

        if(movement.IsSprinting && stamina.IsEmpty()) movement.StopSprint();
    }

    void FixedUpdate() => movement.ApplyMovement();

    void HandlePanels(){
        if(input.escapePressed) PanelManager.Instance.CloseCurrentPanel();
        if(input.inventoryPressed) PanelManager.Instance.ToggleInventory();
    }

    void HandleHotbar(){
        if(input.toolIndexPressed >= 0) InventoryUI.Instance.SelectTool(input.toolIndexPressed);
        if(input.flexSlotPressed >= 0) InventoryUI.Instance.SelectFlex(input.flexSlotPressed);
        if(input.tabPressed) InventoryUI.Instance.CycleTool(1);
        if(input.scrollDelta != 0) InventoryUI.Instance.CycleFlex(input.scrollDelta);
    }

    void HandleCameraFreeze(){
        if(!input.altPressed) return;
        if(CameraController.Instance.OrbitalCamera == null 
            || CameraController.Instance.OrbitalCamera.MoveMode == CinemachineMouseDeadZone.CameraMoveMode.RightMouseDrag) 
            return;
            
        CameraController.Instance.OrbitalCamera.SetOrbitFrozen(!CameraController.Instance.OrbitalCamera.isFrozen);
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
}