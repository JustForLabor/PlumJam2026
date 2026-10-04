using Game.Meta;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// MetaConfig 강화 목록의 줄 이름을 "Element 0" 대신 "기본 데미지 (BaseDamage)"처럼 보여 준다.
    /// displayName이 비면 id 이름만. 펼치기·자식 그리기는 Unity 기본 그대로(값·직렬화는 건드리지 않음).
    /// </summary>
    [CustomPropertyDrawer(typeof(UpgradeDefinition))]
    public sealed class UpgradeDefinitionDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var rowLabel = new GUIContent(RowName(property), label.tooltip);
            EditorGUI.PropertyField(position, property, rowLabel, true);
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUI.GetPropertyHeight(property, label, true);

        private static string RowName(SerializedProperty property)
        {
            SerializedProperty id = property.FindPropertyRelative("id");
            SerializedProperty displayName = property.FindPropertyRelative("displayName");
            string idName = IdName(id);
            string shown = displayName != null ? displayName.stringValue : null;
            return string.IsNullOrEmpty(shown) ? idName : $"{shown} ({idName})";
        }

        // enum에 없는 정수 값이 들어 있으면(enumValueIndex = -1) 숫자를 그대로 보여 준다.
        private static string IdName(SerializedProperty id)
        {
            if (id == null) return "(id 없음)";
            int index = id.enumValueIndex;
            return index >= 0 && index < id.enumNames.Length ? id.enumNames[index] : $"id {id.intValue}";
        }
    }
}
