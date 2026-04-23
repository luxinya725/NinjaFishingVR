using System.Collections.Generic;
using UnityEngine;

public class ZooSpawner : MonoBehaviour
{
    [Header("Prefab Source")]
    [SerializeField] private string prefabFolderPath = "Assets/_Game/Prefabs/Fish";

    [Header("Layout")]
    [SerializeField] private int columns = 5;
    [SerializeField] private Vector2 spacing = new Vector2(4f, 4f);
    [SerializeField] private bool centerGrid = true;

    [Header("Preview Setup")]
    [SerializeField] private bool disableScripts = true;
    [SerializeField] private bool disableAnimators = true;
    [SerializeField] private bool disablePhysics = true;
    [SerializeField] private bool disableColliders = true;

    [Header("Vertical Placement")]
    [SerializeField] private bool placeOnGround = true;
    [SerializeField] private float groundY = 0f;

    public string PrefabFolderPath => prefabFolderPath;
    public int Columns => Mathf.Max(1, columns);
    public Vector2 Spacing => spacing;
    public bool CenterGrid => centerGrid;
    public bool DisableScripts => disableScripts;
    public bool DisableAnimators => disableAnimators;
    public bool DisablePhysics => disablePhysics;
    public bool DisableColliders => disableColliders;
    public bool PlaceOnGround => placeOnGround;
    public float GroundY => groundY;

    public Vector3 GetLocalGridPosition(int index, int totalCount)
    {
        int columns = Columns;
        int row = index / columns;
        int col = index % columns;

        float x = col * spacing.x;
        float z = row * spacing.y;

        if (centerGrid)
        {
            int usedColumns = Mathf.Min(columns, totalCount);
            int rowCount = Mathf.CeilToInt(totalCount / (float)columns);

            float width = (usedColumns - 1) * spacing.x;
            float depth = (rowCount - 1) * spacing.y;

            x -= width * 0.5f;
            z -= depth * 0.5f;
        }

        return new Vector3(x, 0f, z);
    }

    public void PrepareInstance(GameObject instance)
    {
        if (disablePhysics)
        {
            foreach (var rb in instance.GetComponentsInChildren<Rigidbody>(true))
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            foreach (var rb2d in instance.GetComponentsInChildren<Rigidbody2D>(true))
            {
                rb2d.linearVelocity = Vector2.zero;
                rb2d.angularVelocity = 0f;
                rb2d.bodyType = RigidbodyType2D.Kinematic;
                rb2d.gravityScale = 0f;
            }
        }

        if (disableColliders)
        {
            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            foreach (var col2d in instance.GetComponentsInChildren<Collider2D>(true))
                col2d.enabled = false;
        }

        if (disableAnimators)
        {
            foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
        }

        if (disableScripts)
        {
            foreach (var mb in instance.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                if (mb == this) continue;
                mb.enabled = false;
            }
        }

        if (placeOnGround)
        {
            MoveToGround(instance, groundY);
        }
    }

    private static void MoveToGround(GameObject go, float targetY)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        float offset = targetY - bounds.min.y;
        go.transform.position += new Vector3(0f, offset, 0f);
    }
}