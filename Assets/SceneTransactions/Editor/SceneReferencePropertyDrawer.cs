using System.IO;
using UnityEditor;
using UnityEngine;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// Draws a <see cref="SceneReference"/> as a scene asset slot, with a warning when the scene can't be loaded by name.
    /// </summary>
    [CustomPropertyDrawer(typeof(SceneReference))]
    public class SceneReferencePropertyDrawer : PropertyDrawer
    {
        private const string GuidFieldName = "_sceneGuid";
        private const string NameFieldName = "_sceneName";

        /// <inheritdoc />
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var line = EditorGUIUtility.singleLineHeight;
            return Warning(property) == null ? line : line * 2 + EditorGUIUtility.standardVerticalSpacing;
        }

        /// <inheritdoc />
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var guid = property.FindPropertyRelative(GuidFieldName);
            var name = property.FindPropertyRelative(NameFieldName);

            EditorGUI.BeginProperty(position, label, property);

            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var current = AssetDatabase.LoadAssetAtPath<SceneAsset>(AssetDatabase.GUIDToAssetPath(guid.stringValue));

            // Only write when the user picks something, so multi-object editing and references built in code are left alone.
            EditorGUI.showMixedValue = guid.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            var picked = (SceneAsset)EditorGUI.ObjectField(line, label, current, typeof(SceneAsset), false);

            if (EditorGUI.EndChangeCheck())
            {
                var path = AssetDatabase.GetAssetPath(picked);
                guid.stringValue = picked != null ? AssetDatabase.AssetPathToGUID(path) : string.Empty;
                name.stringValue = picked != null ? Path.GetFileNameWithoutExtension(path) : string.Empty;
            }

            EditorGUI.showMixedValue = false;

            var warning = Warning(property);

            if (warning != null)
            {
                line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                EditorGUI.HelpBox(EditorGUI.IndentedRect(line), warning, MessageType.Warning);
            }

            EditorGUI.EndProperty();
        }

        private static string Warning(SerializedProperty property)
        {
            var guid = property.FindPropertyRelative(GuidFieldName).stringValue;

            if (string.IsNullOrEmpty(guid))
            {
                return null;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(AssetDatabase.GUIDToAssetPath(guid)) == null)
            {
                return "Scene asset is missing.";
            }

            // EditorBuildSettings.scenes is the active build profile's scene list.
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.guid.ToString() == guid)
                {
                    return scene.enabled ? null : "Scene is disabled in the build profile.";
                }
            }

            return "Scene is not in the build profile.";
        }
    }
}
