using UnityEngine;

public class FishLife : MonoBehaviour
{
    private float createdTime;

    private void Awake()
    {
        createdTime = Time.time;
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
        return Time.time - createdTime >= cooldown;
    }

    private void Update()
    {
        // Destroy if the fish slips through the terrain
        if (transform.position.y < 0)
        {
            Destroy(gameObject);
        }
    }
}