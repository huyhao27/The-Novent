using System;
using System.Collections.Generic;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Novent.Editor.UI
{
    /// <summary>Fills private serialized fields. A renamed field fails here instead of at Play.</summary>
    internal static class UiFields
    {
        /// <param name="values">Field name, value, field name, value…</param>
        public static T Set<T>(T target, params object[] values) where T : Object
        {
            using var serialized = new SerializedObject(target);
            for (var i = 0; i < values.Length; i += 2)
            {
                Write(Find(serialized, (string)values[i]), values[i + 1]);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return target;
        }

        private static SerializedProperty Find(SerializedObject serialized, string field)
        {
            return serialized.FindProperty(field)
                ?? throw new MissingFieldException($"{serialized.targetObject.GetType().Name} has no serialized field {field}.");
        }

        private static void Write(SerializedProperty property, object value)
        {
            switch (value)
            {
                case null:
                    property.objectReferenceValue = null;
                    break;
                case Object reference:
                    property.objectReferenceValue = reference;
                    // Unity drops a reference of the wrong type without a word.
                    if (property.objectReferenceValue == null)
                    {
                        throw new ArgumentException($"{property.propertyPath} cannot hold {reference.name} ({reference.GetType().Name}).");
                    }
                    break;
                case string text:
                    property.stringValue = text;
                    break;
                case bool flag:
                    property.boolValue = flag;
                    break;
                case float number:
                    property.floatValue = number;
                    break;
                case int number:
                    property.intValue = number;
                    break;
                case Enum choice:
                    property.intValue = Convert.ToInt32(choice);
                    break;
                case IReadOnlyList<Object> list:
                    property.arraySize = list.Count;
                    for (var i = 0; i < list.Count; i++)
                    {
                        Write(property.GetArrayElementAtIndex(i), list[i]);
                    }
                    break;
                default:
                    throw new ArgumentException($"{property.propertyPath}: {value.GetType().Name} is not supported.");
            }
        }
    }
}
