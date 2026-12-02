using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Core.Editor
{
    /// <summary>
    /// Draws a <see cref="SubclassPickerAttribute"/> field: a dropdown that creates an instance of the chosen
    /// concrete subclass, followed by that instance's own fields.
    /// </summary>
    [CustomPropertyDrawer(typeof(SubclassPickerAttribute))]
    public class SubclassPickerDrawer : PropertyDrawer
    {
        private const string NoneLabel = "<None>";

        private static readonly Dictionary<Type, Type[]> SubclassCache = new Dictionary<Type, Type[]>();

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.PropertyField(position, property, label, true);
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            Type baseType = GetBaseType(property);
            Type[] types = GetSubclasses(baseType);
            object current = property.managedReferenceValue;
            Type currentType = current?.GetType();

            // The dropdown sits on the foldout's line, to the right of the label.
            float lineHeight = EditorGUIUtility.singleLineHeight;
            Rect pickerRect = new Rect(position.x + EditorGUIUtility.labelWidth + 2f, position.y,
                position.width - EditorGUIUtility.labelWidth - 2f, lineHeight);

            string currentName = currentType != null ? ObjectNames.NicifyVariableName(currentType.Name) : NoneLabel;
            if (EditorGUI.DropdownButton(pickerRect, new GUIContent(currentName), FocusType.Keyboard))
            {
                ShowMenu(property, types, currentType);
            }

            GUIContent foldoutLabel = new GUIContent(currentType != null ? $"{label.text}: {currentName}" : label.text);
            EditorGUI.PropertyField(position, property, foldoutLabel, true);

            EditorGUI.EndProperty();
        }

        private static void ShowMenu(SerializedProperty property, Type[] types, Type currentType)
        {
            GenericMenu menu = new GenericMenu();
            SerializedObject serializedObject = property.serializedObject;
            string path = property.propertyPath;

            menu.AddItem(new GUIContent(NoneLabel), currentType == null, () => Assign(serializedObject, path, null));
            foreach (Type type in types)
            {
                Type chosen = type;
                menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(type.Name)), type == currentType,
                    () => Assign(serializedObject, path, chosen));
            }

            menu.ShowAsContext();
        }

        private static void Assign(SerializedObject serializedObject, string path, Type type)
        {
            serializedObject.Update();
            SerializedProperty property = serializedObject.FindProperty(path);
            if (property == null)
            {
                return;
            }

            property.managedReferenceValue = type != null ? Activator.CreateInstance(type) : null;
            property.isExpanded = type != null;
            serializedObject.ApplyModifiedProperties();
        }

        private static Type GetBaseType(SerializedProperty property)
        {
            // managedReferenceFieldTypename is "AssemblyName Namespace.TypeName".
            string[] parts = property.managedReferenceFieldTypename.Split(' ');
            if (parts.Length != 2)
            {
                return typeof(object);
            }

            return Type.GetType($"{parts[1]}, {parts[0]}") ?? typeof(object);
        }

        private static Type[] GetSubclasses(Type baseType)
        {
            if (SubclassCache.TryGetValue(baseType, out Type[] cached))
            {
                return cached;
            }

            Type[] types = TypeCache.GetTypesDerivedFrom(baseType)
                .Where(type => !type.IsAbstract && !type.IsGenericType && !typeof(UnityEngine.Object).IsAssignableFrom(type)
                    && type.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(type => type.Name)
                .ToArray();
            SubclassCache[baseType] = types;
            return types;
        }
    }
}
