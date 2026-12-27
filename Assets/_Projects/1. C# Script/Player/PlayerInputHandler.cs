using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

public class PlayerInputHandler : MonoBehaviour
{
    [Header("QUICK DEBUG")]
    [ReadOnly] public Vector2 movementInput;
    [ReadOnly] public bool dashPressed;
    [ReadOnly] public bool interactPressed;
    [ReadOnly] public bool escapePressed;
    [ReadOnly] public bool inventoryPressed;
    [ReadOnly] public bool tabPressed;
    [ReadOnly] public bool altPressed;
    [ReadOnly] public bool questTogglePressed;
    [Space(10)]
    [ReadOnly] public float rawScrollY;
    [ReadOnly] public int scrollDelta;
    [ReadOnly] public int toolIndexPressed = -1;
    [ReadOnly] public int flexSlotPressed = -1;

    void Update(){
        if(IsAnyPanelOpen()) return;

        if(Keyboard.current.jKey.wasPressedThisFrame) RegionManager.Instance.GotoRegion("village");
        if(Keyboard.current.kKey.wasPressedThisFrame) RegionManager.Instance.GotoRegion("house");
        if(Keyboard.current.lKey.wasPressedThisFrame) RegionManager.Instance.GotoRegion("cave");
    }

    public void Poll(){
        dashPressed = false;
        interactPressed = false;
        escapePressed = false;
        inventoryPressed = false;
        tabPressed = false;
        altPressed = false;
        questTogglePressed = false;
        scrollDelta = 0;
        rawScrollY = 0f;
        toolIndexPressed = -1;
        flexSlotPressed = -1;

        escapePressed = Keyboard.current.escapeKey.wasPressedThisFrame;

        if(IsAnyFocused()) return;

        interactPressed = Keyboard.current.eKey.wasPressedThisFrame;
        inventoryPressed = Keyboard.current.bKey.wasPressedThisFrame;

        if(IsAnyPanelOpen()){
            movementInput = Vector2.zero;
            return;
        }

        questTogglePressed = Keyboard.current.tKey.wasPressedThisFrame;
        tabPressed = Keyboard.current.tabKey.wasPressedThisFrame;
        altPressed = Keyboard.current.leftAltKey.wasPressedThisFrame || Keyboard.current.rightAltKey.wasPressedThisFrame;

        if(Mouse.current != null){
            rawScrollY = Mouse.current.scroll.ReadValue().y;
            if(rawScrollY > 0.01f) scrollDelta = -1;
            else if(rawScrollY < -0.01f) scrollDelta = 1;
        }

        movementInput = Vector2.zero;
        if(Keyboard.current.wKey.isPressed) movementInput.y += 1f;
        if(Keyboard.current.sKey.isPressed) movementInput.y -= 1f;
        if(Keyboard.current.aKey.isPressed) movementInput.x -= 1f;
        if(Keyboard.current.dKey.isPressed) movementInput.x += 1f;

        dashPressed = Keyboard.current.leftShiftKey.wasPressedThisFrame;

        if(Keyboard.current.digit1Key.wasPressedThisFrame) toolIndexPressed = 0;
        if(Keyboard.current.digit2Key.wasPressedThisFrame) toolIndexPressed = 1;
        if(Keyboard.current.digit3Key.wasPressedThisFrame) toolIndexPressed = 2;
        if(Keyboard.current.digit4Key.wasPressedThisFrame) toolIndexPressed = 3;

        if(Keyboard.current.digit5Key.wasPressedThisFrame) flexSlotPressed = 5;
        if(Keyboard.current.digit6Key.wasPressedThisFrame) flexSlotPressed = 6;
        if(Keyboard.current.digit7Key.wasPressedThisFrame) flexSlotPressed = 7;
        if(Keyboard.current.digit8Key.wasPressedThisFrame) flexSlotPressed = 8;
        if(Keyboard.current.digit9Key.wasPressedThisFrame) flexSlotPressed = 9;
        if(Keyboard.current.digit0Key.wasPressedThisFrame) flexSlotPressed = 10;
    }

    bool IsAnyPanelOpen() => PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen;
    bool IsAnyFocused() => CoreTextField.IsAnyFocused;
}