using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Assigns [SerializeField] private fields from editor tooling, so scene/data generation never forces
    /// runtime code to expose public setters.
    /// </summary>
    internal static class SerializedField
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static void Set(object target, string fieldName, object value)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));

            Type type = target is Component component ? component.GetType() : target.GetType();
            FieldInfo field = FindField(type, fieldName);
            if (field == null)
            {
                Debug.LogError($"[Souls] Field '{fieldName}' not found on {type.Name}");
                return;
            }

            if (field.FieldType.IsArray && value is Array array && field.FieldType.GetElementType() != array.GetType().GetElementType())
            {
                Array typed = Array.CreateInstance(field.FieldType.GetElementType(), array.Length);
                array.CopyTo(typed, 0);
                value = typed;
            }

            field.SetValue(target, value);
        }

        public static void SetComponent(GameObject gameObject, string componentName, string fieldName, object value)
        {
            Component component = FindComponent(gameObject, componentName);
            if (component == null)
            {
                Debug.LogError($"[Souls] Component '{componentName}' missing on {gameObject.name}");
                return;
            }
            Set(component, fieldName, value);
        }

        public static Component FindComponent(GameObject gameObject, string typeName)
        {
            Component[] components = gameObject.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != null && components[i].GetType().Name == typeName) return components[i];
            }
            return null;
        }

        static FieldInfo FindField(Type type, string fieldName)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(fieldName, Flags);
                if (field != null) return field;
            }
            return null;
        }
    }
}
