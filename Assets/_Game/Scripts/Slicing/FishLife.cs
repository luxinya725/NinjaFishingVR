using System.Runtime.Serialization;
using UnityEngine;

public class FishLife : MonoBehaviour
{
    private float createdTime;
    public HologramProjector.FishType fishType;
    private float lifetime = 15f;

    private void Awake()
    {
        createdTime = Time.unscaledTime;
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Water"))
        {
            Destroy(gameObject);
        }
    }
    public bool SliceCoolDownReached(float cooldown)
    {
        return Time.unscaledTime - createdTime >= cooldown;
    }

    private void Update()
    {
        // Destroy if the fish slips through the terrain
        if (transform.position.y < 0)
        {
            Destroy(gameObject);
        }
        // Destroy it after some time if the collider didn't >:(
        if (Time.unscaledTime - createdTime >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}