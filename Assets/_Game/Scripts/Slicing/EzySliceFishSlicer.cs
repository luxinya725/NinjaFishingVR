using UnityEngine;
using EzySlice;
using System;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class EzySliceFishSlicer : MonoBehaviour
{
  [Header("Blade References")]
  public Transform swordTip;
  public Transform swordBase;

  [Header("Slice Settings")]
  public Material crossSectionMaterial;
  public float minSliceSpeed = 0.2f;
  public float explosionForce = 3f;
  public float upwardForce = 1f;
  public float destroyAfterSeconds = 4f;
  // How long to wait after FishLife object is spawned before it can be sliced in seconds
  public float sliceCooldown = 0.5f;

  private Vector3 lastTipPosition;
  private Vector3 lastBasePosition;
  private Vector3 currentTipPosition;
  private Vector3 currentBasePosition;
  private Vector3 previousMidpoint;
  private Vector3 currentMidpoint;
  private Vector3 swingDirection;
  private float swingSpeed = 0f;

  private readonly HashSet<int> slicedRoots = new HashSet<int>();

  private readonly float minSliceSoundSpeed = 4f;
  [SerializeField] private AudioVariation swooshAudio;
  [SerializeField] private AudioVariation splatAudio;

  private XRGrabInteractable grabInteractable;

  private void Start()
  {
    grabInteractable = GetComponent<XRGrabInteractable>();
    if (swordTip == null)
      swordTip = transform;

    if (swordBase == null)
      swordBase = transform;

    lastTipPosition = swordTip.position;
    lastBasePosition = swordBase.position;
  }

  private void Update()
  {
    currentTipPosition = swordTip.position;
    currentBasePosition = swordBase.position;
    previousMidpoint = (lastTipPosition + lastBasePosition) * 0.5f;
    currentMidpoint = (currentTipPosition + currentBasePosition) * 0.5f;
    swingDirection = currentMidpoint - previousMidpoint;
    swingSpeed = swingDirection.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
  }

  private void LateUpdate()
  {
    lastTipPosition = swordTip.position;
    lastBasePosition = swordBase.position;

    if (swingSpeed > minSliceSoundSpeed)
    {
      // OneShotAudioManager.instance.PlayVariation(swooshAudio, transform.position, swingSpeed);
    }
  }

  private void OnTriggerEnter(Collider other)
  {
    TrySlice(other);
  }

  private void OnTriggerStay(Collider other)
  {
    TrySlice(other);
  }

  private void TrySlice(Collider other)
  {
    if (!grabInteractable.isSelected) { return; }
    HologramProjector.FishType parsed_fish_type = HologramProjector.FishType.None;

    if (other == null)
      return;

    GameObject rootObject = other.attachedRigidbody != null
        ? other.attachedRigidbody.gameObject
        : other.transform.root.gameObject;

    if (!rootObject.CompareTag("Fish"))
      return;

    // Make sure it's a caught fish
    FishCompetitor fish = rootObject.GetComponent<FishCompetitor>();
    if (fish != null && !fish.IsSliceable)
    {
      return;
    }
    else if (fish != null)
    {
      parsed_fish_type = (HologramProjector.FishType)Enum.Parse(typeof(HologramProjector.FishType), fish.fishName);
    }

    // Make sure cooldown has been reached before enable slicing
    FishLife lifetime = rootObject.GetComponent<FishLife>();
    if (lifetime != null && !lifetime.SliceCoolDownReached(sliceCooldown)) { return; }
    else if (lifetime != null) { parsed_fish_type = lifetime.fishType; }

    int rootId = rootObject.GetInstanceID();
    if (slicedRoots.Contains(rootId))
      return;

    if (swingSpeed < minSliceSpeed)
    {
      // Debug.Log($"[EzySliceFishSlicer] Fish hit: {other.name}, speed below threshold ({swingSpeed:F3} < {minSliceSpeed:F3}), continuing for debug.");
    }

    MeshFilter meshFilter = rootObject.GetComponentInChildren<MeshFilter>();
    if (meshFilter == null)
    {
      MeshUtils.TryGetMeshFilter(rootObject, out meshFilter);
    }
    if (meshFilter == null)
    {
      Debug.LogWarning($"[EzySliceFishSlicer] Slice failed: no MeshFilter found on '{rootObject.name}'.");
      return;
    }
    HapticManager.Instance.Play(HapticManager.HapticType.Slice, "right");
    GameObject meshObject = meshFilter.gameObject;
    Vector3 bladeMidpoint = currentMidpoint;
    Vector3 hitPoint = other.ClosestPoint(bladeMidpoint);
    Vector3 slicePoint = Vector3.Lerp(bladeMidpoint, hitPoint, 0.5f);

    Vector3 bladeDirection = (currentTipPosition - currentBasePosition).normalized;
    Vector3 planeNormal = Vector3.Cross(swingDirection.normalized, bladeDirection).normalized;

    if (planeNormal.sqrMagnitude < 0.0001f)
    {
      planeNormal = transform.right;
      // Debug.LogWarning("[EzySliceFishSlicer] Plane normal was too small, falling back to transform.right.");
    }

    SlicedHull hull = meshObject.Slice(slicePoint, planeNormal, crossSectionMaterial);

    if (hull == null)
    {
      Debug.LogWarning($"[EzySliceFishSlicer] Slice failed: hull is null for '{meshObject.name}'.");
      return;
    }

    slicedRoots.Add(rootId);

    GameObject upperHull = hull.CreateUpperHull(meshObject, crossSectionMaterial);
    GameObject lowerHull = hull.CreateLowerHull(meshObject, crossSectionMaterial);

    Vector3 splitForceDirection = swingDirection.sqrMagnitude > 0.0001f
      ? swingDirection.normalized
      : transform.forward;

    SetupHull(upperHull, meshObject.transform, splitForceDirection, parsed_fish_type);
    SetupHull(lowerHull, meshObject.transform, -splitForceDirection, parsed_fish_type);

    // Success on creating hull :D count that!
    if (SliceCounter.counter != null)
    {
      SliceCounter.counter.UpdateCount(parsed_fish_type);
    }

    SlicingFishMarkerAll slicingMarker = rootObject.GetComponent<SlicingFishMarkerAll>();

    if (fish != null && Inventory.storage != null)
    {
      Debug.Log($"Fish to slice: {fish.fishName}");

      if (slicingMarker != null)
      {
        slicingMarker.ConsumeForSlicing();
      }
      else
      {
        Inventory.storage.RemoveFishRaw(fish);
      }
      Inventory.storage.AddFishSushiIngredient(fish);
    }

    OneShotAudioManager.instance.PlayVariation(splatAudio, transform.position);
    TutorialManager.NotifyFishSliced();
    if (fish != null)
    {
      fish.Slice();
    }
    else
    {
      Destroy(rootObject);
    }

    // Debug.Log($"[EzySliceFishSlicer] Fish sliced successfully: {rootObject.name}");
  }

  private void SetupHull(GameObject hullObject, Transform sourceTransform, Vector3 forceDirection, HologramProjector.FishType fishname)
  {
    if (hullObject == null)
      return;

    // Prevent freshly sliced halves from being sliced again while they are still
    // overlapping the blade trigger, which was causing recursive fragmentation.
    hullObject.tag = "Fish";

    // EzySlice creates a fresh GameObject at root, so re-apply the source mesh's
    // world transform to keep the halves where the fish was cut.
    hullObject.transform.position = sourceTransform.position;
    hullObject.transform.rotation = sourceTransform.rotation;
    hullObject.transform.localScale = sourceTransform.lossyScale;

    MeshCollider meshCollider = hullObject.GetComponent<MeshCollider>();
    if (meshCollider == null)
      meshCollider = hullObject.AddComponent<MeshCollider>();

    meshCollider.convex = true;

    Rigidbody rb = hullObject.GetComponent<Rigidbody>();
    if (rb == null)
      rb = hullObject.AddComponent<Rigidbody>();

    // rb.isKinematic = true;
    rb.linearVelocity = Vector3.zero;
    rb.angularVelocity = Vector3.zero;
    // rb.AddForce(forceDirection * explosionForce + Vector3.up * upwardForce, ForceMode.Impulse);

    var fishlife = hullObject.AddComponent<FishLife>();
    fishlife.fishType = fishname;
    // Destroy(hullObject, destroyAfterSeconds);
  }
}
