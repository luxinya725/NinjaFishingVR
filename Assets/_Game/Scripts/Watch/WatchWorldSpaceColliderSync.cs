using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[ExecuteAlways]
[RequireComponent(typeof(UIDocument))]
public class WatchWorldSpaceColliderSync : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private BoxCollider panelCollider;
    [SerializeField] private XRBaseInteractable panelInteractable;
    [SerializeField] private XRPokeFilter pokeFilter;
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
        SyncNow();
    }

    private void OnEnable()
    {
        SyncNow();
    }

    public void SyncNow()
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

        if (panelInteractable == null)
        {
            panelInteractable = GetComponent<XRBaseInteractable>();
        }

        if (pokeFilter == null)
        {
            pokeFilter = GetComponent<XRPokeFilter>();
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
        AssignInteractableCollider(panelInteractable, panelCollider);
        AssignPokeFilter(pokeFilter, panelInteractable, panelCollider);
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

    private void AssignInteractableCollider(XRBaseInteractable interactable, Collider collider)
    {
        if (interactable == null || collider == null)
        {
            return;
        }

        interactable.colliders.RemoveAll(existingCollider => existingCollider == null);
        if (!interactable.colliders.Contains(collider))
        {
            interactable.colliders.Add(collider);
        }
    }

    private void AssignPokeFilter(XRPokeFilter filter, XRBaseInteractable interactable, Collider collider)
    {
        if (filter == null)
        {
            return;
        }

        if (interactable != null && filter.pokeInteractable != interactable)
        {
            filter.pokeInteractable = interactable;
        }

        if (collider != null && filter.pokeCollider != collider)
        {
            filter.pokeCollider = collider;
        }
    }
}
