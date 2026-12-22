using System;
using System.Collections;
using UnityEditor;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Editor-only helper for assigning private [SerializeField] fields from code.
    /// This lets the setup tool build prefabs and scenes while the runtime scripts
    /// keep their fields encapsulated.
    /// </summary>
    public static class SerializedHelper
    {
        /// <summary>Sets one serialized field on a component or asset.</summary>
        public static void Set(UnityEngine.Object target, string fieldName, object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[EndlessRunner] Field '{fieldName}' not found on {target.GetType().Name}.", target);
                return;
            }

            Assign(property, value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets several serialized fields in a single SerializedObject pass.</summary>
        public static void SetMany(UnityEngine.Object target, params (string field, object value)[] values)
        {
            SerializedObject so = new SerializedObject(target);
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty property = so.FindProperty(values[i].field);
                if (property == null)
                {
                    Debug.LogError($"[EndlessRunner] Field '{values[i].field}' not found on {target.GetType().Name}.", target);
                    continue;
                }

                Assign(property, values[i].value);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Replaces an array of UnityEngine.Object references.</summary>
        public static void SetObjectArray(UnityEngine.Object target, string fieldName, IList values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null || !property.isArray)
            {
                Debug.LogError($"[EndlessRunner] Array field '{fieldName}' not found on {target.GetType().Name}.", target);
                return;
            }

            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i] as UnityEngine.Object;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case null:
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        property.objectReferenceValue = null;
                    }
                    break;

                case bool boolValue:
                    property.boolValue = boolValue;
                    break;

                case int intValue:
                    property.intValue = intValue;
                    break;

                case float floatValue:
                    property.floatValue = floatValue;
                    break;

                case string stringValue:
                    property.stringValue = stringValue;
                    break;

                case LayerMask mask:
                    property.intValue = mask.value;
                    break;

                case Vector2 vector2:
                    property.vector2Value = vector2;
                    break;

                case Vector3 vector3:
                    property.vector3Value = vector3;
                    break;

                case Color color:
                    property.colorValue = color;
                    break;

                case Enum enumValue:
                    property.enumValueIndex = Convert.ToInt32(enumValue);
                    break;

                case UnityEngine.Object objectValue:
                    property.objectReferenceValue = objectValue;
                    break;

                default:
                    Debug.LogError($"[EndlessRunner] Unsupported value type '{value.GetType().Name}' for field '{property.name}'.");
                    break;
            }
        }
    }
}
