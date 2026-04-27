using UnityEngine;

public static class FishPhysicsUtility
{
    public static void SetFishKinematic(FishCompetitor fish)
    {
        if (fish == null) return;

        Rigidbody rb = fish.GetComponent<Rigidbody>();
        Collider[] colliders = fish.GetComponentsInChildren<Collider>();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null) continue;
            colliders[i].isTrigger = true;
        }
    }

    public static void SetFishDynamic(FishCompetitor fish)
    {
        if (fish == null) return;

        Rigidbody rb = fish.GetComponent<Rigidbody>();
        Collider[] colliders = fish.GetComponentsInChildren<Collider>();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null) continue;
            colliders[i].isTrigger = false;
        }

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.detectCollisions = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }
}