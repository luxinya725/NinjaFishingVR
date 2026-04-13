using UnityEngine;

public partial class Bait
{
    internal void TryPlaceCaughtFishOnBoat()
    {
        if (caughtFish == null)
        {
            return;
        }

        if (!TryGetBoatReleasePosition(out Vector3 releasePosition))
        {
            return;
        }

        Transform fishTransform = caughtFish.transform;
        fishTransform.SetParent(null, worldPositionStays: true);
        fishTransform.position = releasePosition;
        if (caughtFishBoatLandingPoint != null)
        {
            fishTransform.rotation = caughtFishBoatLandingPoint.rotation;
        }

        Rigidbody fishBody = caughtFish.GetComponent<Rigidbody>();
        if (fishBody != null)
        {
            ConfigureFishBodyForBoatCollisionDrop(fishBody);
            fishBody.linearVelocity = Vector3.down * Mathf.Max(0f, boatReleaseDownwardSpeed);
        }

        caughtFish = null;
        caughtFishAttachedToBobber = false;
        hooked = false;
    }

    internal void ReleaseCaughtFish()
    {
        if (caughtFish != null)
        {
            Destroy(caughtFish.gameObject);
            caughtFish = null;
        }

        caughtFishAttachedToBobber = false;
        hooked = false;
    }

    private void AttachCaughtFishToBobber()
    {
        if (caughtFish == null)
        {
            caughtFishAttachedToBobber = false;
            hooked = false;
            return;
        }

        Transform fishTransform = caughtFish.transform;
        fishTransform.SetParent(transform, worldPositionStays: false);
        fishTransform.localPosition = Vector3.zero;
        fishTransform.localRotation = Quaternion.identity;

        Rigidbody fishBody = caughtFish.GetComponent<Rigidbody>();
        if (fishBody != null)
        {
            fishBody.linearVelocity = Vector3.zero;
            fishBody.angularVelocity = Vector3.zero;
            fishBody.isKinematic = true;
            fishBody.useGravity = false;
        }

        caughtFish.OnCaught();
        caughtFishAttachedToBobber = true;
    }

    private void HandleCaughtFishReleaseInput()
    {
        if (!caughtFishAttachedToBobber || caughtFish == null)
        {
            return;
        }

        if (!ReadReleasePressed())
        {
            return;
        }

        // Manual release should always release the fish, even if a boat raycast misses.
        ReleaseCaughtFishFromBobber(requireBoatLandingPoint: false);
    }

    private void ReleaseCaughtFishFromBobber(bool requireBoatLandingPoint)
    {
        if (caughtFish == null)
        {
            caughtFishAttachedToBobber = false;
            hooked = false;
            return;
        }

        EnsureFishHasSolidColliderForBoatCollision();
        bool hasBoatReleasePosition = TryGetBoatReleasePosition(out Vector3 releasePosition);
        if (requireBoatLandingPoint && !hasBoatReleasePosition)
        {
            // For auto-release flows, keep the fish attached if no landing point exists.
            hooked = true;
            caughtFishAttachedToBobber = true;
            return;
        }

        Transform fishTransform = caughtFish.transform;
        fishTransform.SetParent(null, worldPositionStays: true);

        if (hasBoatReleasePosition)
        {
            fishTransform.position = releasePosition;
            if (caughtFishBoatLandingPoint != null)
            {
                fishTransform.rotation = caughtFishBoatLandingPoint.rotation;
            }
        }

        Rigidbody fishBody = caughtFish.GetComponent<Rigidbody>();
        if (fishBody != null)
        {
            ConfigureFishBodyForBoatCollisionDrop(fishBody);

            // if (hasBoatReleasePosition)
            // {
            //     fishBody.linearVelocity = Vector3.down * Mathf.Max(0f, boatReleaseDownwardSpeed);
            // }
            // else
            // {
            // }
            fishBody.linearVelocity = Vector3.zero;
        }

        caughtFishAttachedToBobber = false;
        hooked = false;
        caughtFish = null;

        nextAttractionRefreshTime = Time.time + Mathf.Max(0f, attractionRefreshInterval);
    }

    private void ConfigureFishBodyForBoatCollisionDrop(Rigidbody fishBody)
    {
        if (fishBody == null)
        {
            return;
        }

        fishBody.isKinematic = false;
        fishBody.useGravity = true;
        fishBody.detectCollisions = true;
        fishBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        fishBody.interpolation = RigidbodyInterpolation.Interpolate;
        fishBody.constraints &= ~(RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ);
        fishBody.linearVelocity = Vector3.zero;
        fishBody.angularVelocity = Vector3.zero;
        fishBody.WakeUp();
    }
}
