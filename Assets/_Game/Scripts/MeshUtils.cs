using UnityEngine;

public static class MeshUtils
{
    public static bool TryGetMeshFilter(GameObject obj, out MeshFilter meshFilter)
    {
        meshFilter = obj.GetComponent<MeshFilter>();

        // Case 1: already has MeshFilter
        if (meshFilter != null && meshFilter.sharedMesh != null)
            return true;

        // Case 2: try SkinnedMeshRenderer fallback
        var skinned = obj.GetComponentInChildren<SkinnedMeshRenderer>();

        if (skinned == null)
            return false;

        // Bake current pose into a mesh
        Mesh bakedMesh = new Mesh();
        skinned.BakeMesh(bakedMesh);

        // Add MeshFilter if missing
        meshFilter = obj.GetComponent<MeshFilter>();
        if (meshFilter == null)
            meshFilter = obj.AddComponent<MeshFilter>();

        meshFilter.sharedMesh = bakedMesh;

        // Ensure MeshRenderer exists
        var meshRenderer = obj.GetComponent<MeshRenderer>();
        if (meshRenderer == null)
            meshRenderer = obj.AddComponent<MeshRenderer>();

        meshRenderer.sharedMaterials = skinned.sharedMaterials;

        return true;
    }
}