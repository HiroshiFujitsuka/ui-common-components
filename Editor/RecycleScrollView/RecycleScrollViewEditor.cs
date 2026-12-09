using UnityEditor;
using UnityEngine;

namespace UICommonComponents.Editor
{
    /// <summary>
    /// RecycleScrollView のカスタムインスペクター。列数が 2 以上のとき、ループモードを Finite に固定して選択不可にする。
    /// </summary>
    [CustomEditor(typeof(RecycleScrollView))]
    public sealed class RecycleScrollViewEditor : UnityEditor.Editor
    {
        private const string ColumnCountName = "_columnCount";
        private const string LoopModeName = "_loopMode";

        /// <summary>
        /// インスペクターを描画する。列数が 2 以上の場合は Loop Mode を Finite 固定で無効表示にする。
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            SerializedProperty columnCount = serializedObject.FindProperty(ColumnCountName);
            SerializedProperty property = serializedObject.GetIterator();
            var enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (property.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.PropertyField(property);
                    }

                    continue;
                }

                if (property.name == LoopModeName && columnCount.intValue > 1)
                {
                    property.enumValueIndex = (int)RecycleScrollLoopMode.Finite;
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.PropertyField(property);
                    }

                    EditorGUILayout.HelpBox("列数が 2 以上のため、ループモードは Finite 固定です。", MessageType.Info);
                    continue;
                }

                EditorGUILayout.PropertyField(property, true);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
