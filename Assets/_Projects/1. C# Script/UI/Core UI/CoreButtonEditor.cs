using UnityEngine;
using UnityEditor;
using Nova;

[CustomEditor(typeof(CoreButton))]
public class CoreButtonEditor : Editor
{
    private SerializedProperty containerBlock;
    private SerializedProperty baseBlock;
    private SerializedProperty baseIconBlock;
    private SerializedProperty baseTextBlock;
    private SerializedProperty animator;
    private SerializedProperty clipMask;

    private SerializedProperty animate;
    private SerializedProperty syncIconWithText;
    private SerializedProperty showColor;

    private SerializedProperty useToggleSprite;
    private SerializedProperty toggleNormalSprite;
    private SerializedProperty toggleSelectedSprite;

    private SerializedProperty useHoverSprite;
    private SerializedProperty hoverSprite;
    private SerializedProperty unhoverSprite;

    private SerializedProperty playClickSfx;
    private SerializedProperty playHoverSfx;
    private SerializedProperty clickSfxId;
    private SerializedProperty hoverSfxId;

    private SerializedProperty onClick;
    private SerializedProperty onHover;
    private SerializedProperty onUnhover;

    private SerializedProperty baseColors;
    private SerializedProperty textColors;
    private SerializedProperty iconColors;
    private SerializedProperty selectedColors;
    private SerializedProperty selectedTextColors;
    private SerializedProperty selectedIconColors;

    private SerializedProperty disabledTint;
    private SerializedProperty disabledTintDuration;

    private SerializedProperty colorDuration;
    private SerializedProperty hoverDuration;
    private SerializedProperty clickDuration;

    private SerializedProperty scaleOnHover;
    private SerializedProperty moveOnHover;
    private SerializedProperty shakeOnHover;
    private SerializedProperty hoverScaleTo;
    private SerializedProperty hoverMoveTo;
    private SerializedProperty hoverShake;

    private SerializedProperty scaleOnClick;
    private SerializedProperty moveOnClick;
    private SerializedProperty shakeOnClick;
    private SerializedProperty clickScaleTo;
    private SerializedProperty clickMoveTo;
    private SerializedProperty clickShake;

    private SerializedProperty defaultIcon;

    private void OnEnable(){
        containerBlock = serializedObject.FindProperty("containerBlock");
        baseBlock = serializedObject.FindProperty("baseBlock");
        baseIconBlock = serializedObject.FindProperty("baseIconBlock");
        baseTextBlock = serializedObject.FindProperty("baseTextBlock");
        animator = serializedObject.FindProperty("animator");
        clipMask = serializedObject.FindProperty("clipMask");

        animate = serializedObject.FindProperty("animate");
        syncIconWithText = serializedObject.FindProperty("syncIconWithText");
        showColor = serializedObject.FindProperty("showColor");

        useToggleSprite = serializedObject.FindProperty("useToggleSprite");
        toggleNormalSprite = serializedObject.FindProperty("toggleNormalSprite");
        toggleSelectedSprite = serializedObject.FindProperty("toggleSelectedSprite");

        useHoverSprite = serializedObject.FindProperty("useHoverSprite");
        hoverSprite = serializedObject.FindProperty("hoverSprite");
        unhoverSprite = serializedObject.FindProperty("unhoverSprite");

        playClickSfx = serializedObject.FindProperty("playClickSfx");
        playHoverSfx = serializedObject.FindProperty("playHoverSfx");
        clickSfxId = serializedObject.FindProperty("clickSfxId");
        hoverSfxId = serializedObject.FindProperty("hoverSfxId");

        onClick = serializedObject.FindProperty("onClick");
        onHover = serializedObject.FindProperty("onHover");
        onUnhover = serializedObject.FindProperty("onUnhover");

        baseColors = serializedObject.FindProperty("baseColors");
        textColors = serializedObject.FindProperty("textColors");
        iconColors = serializedObject.FindProperty("iconColors");
        selectedColors = serializedObject.FindProperty("selectedColors");
        selectedTextColors = serializedObject.FindProperty("selectedTextColors");
        selectedIconColors = serializedObject.FindProperty("selectedIconColors");

        disabledTint = serializedObject.FindProperty("disabledTint");
        disabledTintDuration = serializedObject.FindProperty("disabledTintDuration");

        colorDuration = serializedObject.FindProperty("colorDuration");
        hoverDuration = serializedObject.FindProperty("hoverDuration");
        clickDuration = serializedObject.FindProperty("clickDuration");

        scaleOnHover = serializedObject.FindProperty("scaleOnHover");
        moveOnHover = serializedObject.FindProperty("moveOnHover");
        shakeOnHover = serializedObject.FindProperty("shakeOnHover");
        hoverScaleTo = serializedObject.FindProperty("hoverScaleTo");
        hoverMoveTo = serializedObject.FindProperty("hoverMoveTo");
        hoverShake = serializedObject.FindProperty("hoverShake");

        scaleOnClick = serializedObject.FindProperty("scaleOnClick");
        moveOnClick = serializedObject.FindProperty("moveOnClick");
        shakeOnClick = serializedObject.FindProperty("shakeOnClick");
        clickScaleTo = serializedObject.FindProperty("clickScaleTo");
        clickMoveTo = serializedObject.FindProperty("clickMoveTo");
        clickShake = serializedObject.FindProperty("clickShake");

        defaultIcon = serializedObject.FindProperty("defaultIcon");
    }

    public override void OnInspectorGUI(){
        serializedObject.Update();

        var button = (CoreButton)target;

        DrawReferences(button);
        DrawQuickEdit(button);
        DrawState(button);
        DrawSprites(button);
        DrawAudio(button);
        DrawEvents(button);
        DrawColors(button);
        DrawDisabled(button);
        DrawAnimation(button);

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawReferences(CoreButton button){
        EditorGUILayout.LabelField("REFERENCES", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(containerBlock);
        EditorGUILayout.PropertyField(baseBlock);
        EditorGUILayout.PropertyField(baseIconBlock);
        EditorGUILayout.PropertyField(baseTextBlock);
        EditorGUILayout.PropertyField(animator);
        EditorGUILayout.PropertyField(clipMask);

        EditorGUILayout.Space(4f);

        if(GUILayout.Button("Initialize References")){
            Undo.RecordObject(button, "Initialize CoreButton");
            button.Init();
            EditorUtility.SetDirty(button);
        }

        if(GUILayout.Button("Add Animator")){
            Undo.RecordObject(button, "Add CoreButton Animator");
            button.AddAnimator();
            EditorUtility.SetDirty(button);
        }

        EditorGUILayout.Space(8f);
    }

    private void DrawQuickEdit(CoreButton button){
        bool hasText = button.BaseTextBlock != null;
        bool hasIcon = button.BaseIconBlock != null;

        if(!hasText && !hasIcon) return;

        EditorGUILayout.LabelField("QUICK EDIT", EditorStyles.boldLabel);

        if(hasText){
            EditorGUI.BeginChangeCheck();
            string newText = EditorGUILayout.TextField("Text", button.BaseTextBlock.Text);
            if(EditorGUI.EndChangeCheck()){
                Undo.RecordObject(button.BaseTextBlock, "Edit CoreButton Text");
                button.BaseTextBlock.Text = newText;
                EditorUtility.SetDirty(button.BaseTextBlock);
            }
        }

        if(hasIcon){
            EditorGUI.BeginChangeCheck();
            Sprite newIcon = (Sprite)EditorGUILayout.ObjectField("Icon", button.Icon, typeof(Sprite), false);
            if(EditorGUI.EndChangeCheck()){
                Undo.RecordObject(button, "Edit CoreButton Icon");
                button.Icon = newIcon;
                EditorUtility.SetDirty(button);
            }
        }

        EditorGUILayout.Space(8f);
    }

    private void DrawState(CoreButton button){
        EditorGUILayout.LabelField("STATE", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(animate);

        bool hasText = button.BaseTextBlock != null;
        bool hasIcon = button.BaseIconBlock != null;

        if(hasText && hasIcon && animate.boolValue){
            EditorGUILayout.PropertyField(syncIconWithText);
        }
        else if(hasIcon && !hasText && animate.boolValue){
            EditorGUILayout.HelpBox("No text block: icon colors always use the icon color set.", MessageType.Info);
        }

        EditorGUILayout.Space(8f);
    }

    private void DrawSprites(CoreButton button){
        EditorGUILayout.LabelField("SPRITES", EditorStyles.boldLabel);

        EditorGUILayout.PropertyField(useToggleSprite);
        if(useToggleSprite.boolValue){
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(toggleNormalSprite);
            EditorGUILayout.PropertyField(toggleSelectedSprite);
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.PropertyField(useHoverSprite);
        if(useHoverSprite.boolValue){
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(hoverSprite);
            EditorGUILayout.PropertyField(unhoverSprite);
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space(8f);
    }

    private void DrawAudio(CoreButton button){
        EditorGUILayout.LabelField("AUDIO", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(playClickSfx);
        if(playClickSfx.boolValue) EditorGUILayout.PropertyField(clickSfxId);
        EditorGUILayout.PropertyField(playHoverSfx);
        if(playHoverSfx.boolValue) EditorGUILayout.PropertyField(hoverSfxId);
        EditorGUILayout.Space(8f);
    }

    private void DrawEvents(CoreButton button){
        EditorGUILayout.LabelField("EVENTS", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(onClick);
        EditorGUILayout.PropertyField(onHover);
        EditorGUILayout.PropertyField(onUnhover);
        EditorGUILayout.Space(8f);
    }

    private void DrawColors(CoreButton button){
        bool hasBlock = button.BaseBlock != null;
        bool hasText = button.BaseTextBlock != null;
        bool hasIcon = button.BaseIconBlock != null;

        EditorGUILayout.LabelField("COLORS", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(showColor);

        if(!animate.boolValue){
            EditorGUILayout.HelpBox("Animation is disabled; colors are set instantly.", MessageType.Info);
        }

        if(showColor.boolValue){
            if(hasBlock) EditorGUILayout.PropertyField(baseColors, new GUIContent("Base Block"), true);
            if(hasText) EditorGUILayout.PropertyField(textColors, new GUIContent("Text"), true);
            if(hasIcon){
                if(!hasText)
                    EditorGUILayout.PropertyField(iconColors, new GUIContent("Icon"), true);
                else if(!syncIconWithText.boolValue)
                    EditorGUILayout.PropertyField(iconColors, new GUIContent("Icon"), true);
            }

            EditorGUILayout.Space(4f);

            if(hasBlock) EditorGUILayout.PropertyField(selectedColors, new GUIContent("Selected Block"), true);
            if(hasText) EditorGUILayout.PropertyField(selectedTextColors, new GUIContent("Selected Text"), true);
            if(hasIcon){
                if(!hasText)
                    EditorGUILayout.PropertyField(selectedIconColors, new GUIContent("Selected Icon"), true);
                else if(!syncIconWithText.boolValue)
                    EditorGUILayout.PropertyField(selectedIconColors, new GUIContent("Selected Icon"), true);
            }
        }

        if(GUILayout.Button("Reset All Colors To Opaque White")){
            Undo.RecordObject(button, "Reset CoreButton Colors");
            button.ResetColorsToOpaque();
            EditorUtility.SetDirty(button);
        }

        EditorGUILayout.Space(8f);
    }

    private void DrawDisabled(CoreButton button){
        EditorGUILayout.LabelField("DISABLED", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(disabledTint);
        EditorGUILayout.PropertyField(disabledTintDuration);
        EditorGUILayout.Space(8f);
    }

    private void DrawAnimation(CoreButton button){
        if(!animate.boolValue) return;

        EditorGUILayout.LabelField("ANIMATION", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(colorDuration);
        EditorGUILayout.PropertyField(hoverDuration);
        EditorGUILayout.PropertyField(clickDuration);

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Hover", EditorStyles.miniBoldLabel);

        EditorGUILayout.PropertyField(scaleOnHover);
        if(scaleOnHover.boolValue) EditorGUILayout.PropertyField(hoverScaleTo, new GUIContent("Hover Scale"));

        EditorGUILayout.PropertyField(moveOnHover);
        if(moveOnHover.boolValue) EditorGUILayout.PropertyField(hoverMoveTo, new GUIContent("Hover Move"));

        EditorGUILayout.PropertyField(shakeOnHover);
        if(shakeOnHover.boolValue) EditorGUILayout.PropertyField(hoverShake);

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Click", EditorStyles.miniBoldLabel);

        EditorGUILayout.PropertyField(scaleOnClick);
        if(scaleOnClick.boolValue) EditorGUILayout.PropertyField(clickScaleTo, new GUIContent("Click Scale"));

        EditorGUILayout.PropertyField(moveOnClick);
        if(moveOnClick.boolValue) EditorGUILayout.PropertyField(clickMoveTo, new GUIContent("Click Move"));

        EditorGUILayout.PropertyField(shakeOnClick);
        if(shakeOnClick.boolValue) EditorGUILayout.PropertyField(clickShake);
    }
}