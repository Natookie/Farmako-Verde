#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(IntRange))]
public class IntRangeDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label){
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty minProp = property.FindPropertyRelative("min");
        SerializedProperty maxProp = property.FindPropertyRelative("max");

        float labelWidth = EditorGUIUtility.labelWidth;
        float fieldWidth = 40f;
        float spacing = 4f;

        Rect labelRect = new Rect(position.x, position.y, labelWidth, position.height);
        Rect minRect = new Rect(position.x + labelWidth, position.y, fieldWidth, position.height);
        Rect sliderRect = new Rect(
            minRect.xMax + spacing,
            position.y,
            position.width - labelWidth - fieldWidth * 2 - spacing * 3,
            position.height);
        Rect maxRect = new Rect(
            sliderRect.xMax + spacing,
            position.y,
            fieldWidth,
            position.height);

        EditorGUI.LabelField(labelRect, label);

        int min = Mathf.Max(0, EditorGUI.IntField(minRect, minProp.intValue));
        int max = Mathf.Max(0, EditorGUI.IntField(maxRect, maxProp.intValue));

        // MinMaxSlider uses floats — convert, slider, then round back
        float fMin = min;
        float fMax = max;
        float sliderMin = min;
        float sliderMax = Mathf.Max(max, min + 1);

        EditorGUI.MinMaxSlider(sliderRect, ref fMin, ref fMax, sliderMin, sliderMax);

        min = Mathf.RoundToInt(fMin);
        max = Mathf.RoundToInt(fMax);

        minProp.intValue = min;
        maxProp.intValue = max;

        EditorGUI.EndProperty();
    }
}
#endif