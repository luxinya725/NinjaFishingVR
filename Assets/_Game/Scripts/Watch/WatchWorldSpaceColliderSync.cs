using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

[ExecuteAlways]
[RequireComponent(typeof(UIDocument))]
public class WatchWorldSpaceColliderSync : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private BoxCollider panelCollider;
    [SerializeField] private float pixelsPerWorldUnit = 100f;
    [SerializeField] private float colliderDepth = 0.01f;

    private void Reset()
    {
        ResolveReferences();
        SyncCollider();
    }

    private void OnValidate()
    {
        ResolveReferences();
        SyncCollider();
    }

    private void Awake()
    {
        ResolveReferences();
        SyncCollider();
    }

    private void ResolveReferences()
    {
        if (uiDocument == null)
        {
            uiDocument = GetComponent<UIDocument>();
        }

        if (panelCollider == null)
        {
            panelCollider = GetComponent<BoxCollider>();
            if (panelCollider == null)
            {
                panelCollider = gameObject.AddComponent<BoxCollider>();
            }
        }
    }

    private void SyncCollider()
    {
        if (uiDocument == null || panelCollider == null || pixelsPerWorldUnit <= 0f)
        {
            return;
        }

        Vector2 panelSize = ReadWorldSpacePanelSize(uiDocument);
        if (panelSize.x <= 0f || panelSize.y <= 0f)
        {
            return;
        }

        panelCollider.size = new Vector3(
            panelSize.x / pixelsPerWorldUnit,
            panelSize.y / pixelsPerWorldUnit,
            Mathf.Max(0.001f, colliderDepth)
        );
        panelCollider.center = Vector3.zero;
        AssignWorldSpaceCollider(uiDocument, panelCollider);
    }

    private Vector2 ReadWorldSpacePanelSize(UIDocument document)
    {
        float width = ReadFloatMember(document, "worldSpaceWidth", "m_WorldSpaceWidth");
        float height = ReadFloatMember(document, "worldSpaceHeight", "m_WorldSpaceHeight");
        return new Vector2(width, height);
    }

    private float ReadFloatMember(object target, string propertyName, string fieldName)
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        PropertyInfo property = target.GetType().GetProperty(propertyName, Flags);
        if (property != null && property.GetValue(target) is float propertyValue)
        {
            return propertyValue;
        }

        FieldInfo field = target.GetType().GetField(fieldName, Flags);
        if (field != null && field.GetValue(target) is float fieldValue)
        {
            return fieldValue;
        }

        return 0f;
    }

    private void AssignWorldSpaceCollider(UIDocument document, BoxCollider collider)
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        PropertyInfo property = document.GetType().GetProperty("worldSpaceCollider", Flags);
        if (property != null && property.CanWrite)
        {
            property.SetValue(document, collider);
            return;
        }

        FieldInfo field = document.GetType().GetField("m_WorldSpaceCollider", Flags);
        field?.SetValue(document, collider);
    }
}
