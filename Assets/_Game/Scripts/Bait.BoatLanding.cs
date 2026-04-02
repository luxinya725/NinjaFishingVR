using UnityEngine;

public partial class Bait
{
    private bool TryGetBoatReleasePosition(out Vector3 releasePosition)
    {
        releasePosition = default;

        Transform landingPoint = ResolveBoatLandingPoint();
        if (landingPoint == null)
        {
            return false;
        }

        float fishBottomOffset = GetFishBottomOffsetFromPivot();
        Vector3 rayOrigin = landingPoint.position + Vector3.up * Mathf.Max(0f, boatReleaseRayStartHeight);
        float rayDistance = Mathf.Max(0.1f, boatReleaseRayDistance);
        float surfaceOffset = Mathf.Max(0f, boatReleaseSurfaceOffset) + fishBottomOffset;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance, boatCollisionMask, QueryTriggerInteraction.Ignore))
        {
            releasePosition = hit.point + Vector3.up * surfaceOffset;
            return true;
        }

        releasePosition = landingPoint.position + Vector3.up * (Mathf.Max(0f, boatReleaseFallbackHeight) + fishBottomOffset);
        return true;
    }

    private Transform ResolveBoatLandingPoint()
    {
        if (caughtFishBoatLandingPoint != null)
        {
            return caughtFishBoatLandingPoint;
        }

        TryAutoAssignBoatLandingPoint();
        return caughtFishBoatLandingPoint;
    }

    private void TryAutoAssignBoatLandingPoint()
    {
        if (caughtFishBoatLandingPoint != null)
        {
            return;
        }

        if (fishRaceManager == null)
        {
            fishRaceManager = FindAnyObjectByType<FishRaceManager>();
        }

        if (fishRaceManager != null && fishRaceManager.spawnCenter != null)
        {
            caughtFishBoatLandingPoint = fishRaceManager.spawnCenter;
        }
    }

    private void EnsureFishHasSolidColliderForBoatCollision()
    {
        if (caughtFish == null)
        {
            return;
        }

        Collider[] existing = caughtFish.GetComponentsInChildren<Collider>(includeInactive: false);
        for (int i = 0; i < existing.Length; i++)
        {
            Collider col = existing[i];
            if (col != null && col.enabled && !col.isTrigger)
            {
                return;
            }
        }

        Renderer[] renderers = caughtFish.GetComponentsInChildren<Renderer>(includeInactive: false);
        if (renderers == null || renderers.Length == 0)
        {
            return;
        }

        bool hasBounds = false;
        Bounds combined = new Bounds(caughtFish.transform.position, Vector3.zero);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rendererComp = renderers[i];
            if (rendererComp == null || !rendererComp.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                combined = rendererComp.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(rendererComp.bounds);
            }
        }

        if (!hasBounds)
        {
            return;
        }

        CapsuleCollider capsule = caughtFish.GetComponent<CapsuleCollider>();
        if (capsule == null)
        {
            capsule = caughtFish.gameObject.AddComponent<CapsuleCollider>();
        }

        Vector3 localCenter = caughtFish.transform.InverseTransformPoint(combined.center);
        Vector3 localSize = caughtFish.transform.InverseTransformVector(combined.size);
        localSize = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));

        float radius = Mathf.Max(0.02f, Mathf.Max(localSize.x, localSize.z) * 0.5f);
        float height = Mathf.Max(radius * 2f + 0.01f, localSize.y);

        capsule.direction = 1;
        capsule.center = localCenter;
        capsule.radius = radius;
        capsule.height = height;
        capsule.isTrigger = false;
        capsule.enabled = true;
    }

    private float GetFishBottomOffsetFromPivot()
    {
        if (caughtFish == null)
        {
            return 0f;
        }

        Transform fishTransform = caughtFish.transform;
        float minWorldY = float.PositiveInfinity;
        bool found = false;

        Collider[] colliders = caughtFish.GetComponentsInChildren<Collider>(includeInactive: false);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider col = colliders[i];
            if (col == null || !col.enabled)
            {
                continue;
            }

            minWorldY = Mathf.Min(minWorldY, col.bounds.min.y);
            found = true;
        }

        if (!found)
        {
            Renderer[] renderers = caughtFish.GetComponentsInChildren<Renderer>(includeInactive: false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer rendererComp = renderers[i];
                if (rendererComp == null || !rendererComp.enabled)
                {
                    continue;
                }

                minWorldY = Mathf.Min(minWorldY, rendererComp.bounds.min.y);
                found = true;
            }
        }

        if (!found)
        {
            return 0f;
        }

        return Mathf.Max(0f, fishTransform.position.y - minWorldY);
    }
}
