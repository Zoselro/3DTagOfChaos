using System;
using UnityEngine;

// Request1202Plan.md #29 - trigger volume at the bottom of a sky stair (HeavenOfBakery Stairs_N).
// Raises Entered with the entering body (player root when it has a Rigidbody). Listeners decide who matters.
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public sealed class StairEntryMarker : MonoBehaviour
{
    // Built-in "Ignore Raycast" layer: still receives trigger events from player layers,
    // but stays out of Physics.DefaultRaycastLayers queries (camera, ground checks, AI).
    public const int TriggerLayer = 2;

    public static event Action<GameObject> Entered;

    private void Reset() => EnsureTrigger();

    private void Awake() => EnsureTrigger();

    private void EnsureTrigger()
    {
        var box = GetComponent<BoxCollider>();
        if (box != null) box.isTrigger = true;
        gameObject.layer = TriggerLayer;
    }

    private void OnTriggerEnter(Collider other)
    {
        Action<GameObject> handler = Entered;
        if (handler == null) return;
        Rigidbody body = other.attachedRigidbody;
        handler(body != null ? body.gameObject : other.gameObject);
    }
}
