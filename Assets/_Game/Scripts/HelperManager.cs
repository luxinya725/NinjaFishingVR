using UnityEditor.ShortcutManagement;
using UnityEngine;

public class HelperManager : MonoBehaviour
{
    [SerializeField] private Transform boat;
    [SerializeField] private Rigidbody fishingRod;
    [SerializeField] private Rigidbody bobber;
    [SerializeField] private Rigidbody katana;

    private Vector3 rodStartPos;
    private Quaternion rodStartRot;

    private Vector3 katanaStartPos;
    private Quaternion katanaStartRot;

    [SerializeField] private float resetDistance = 5f;

    [SerializeField] private float checkInterval = 4f;
    private float timer;

    void Start()
    {
        rodStartPos = fishingRod.position;
        rodStartRot = fishingRod.rotation;

        katanaStartPos = katana.position;
        katanaStartRot = katana.rotation;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= checkInterval)
        {
            timer = 0f;
            if (Vector3.Distance(boat.position, fishingRod.position) > resetDistance)
            {
                fishingRod.position = rodStartPos;
                fishingRod.rotation = rodStartRot;
                fishingRod.linearVelocity = Vector3.zero;
                fishingRod.angularVelocity = Vector3.zero;
                bobber.position = fishingRod.transform.Find("RodTip").position;
            }
            if (Vector3.Distance(boat.position, katana.position) > resetDistance)
            {
                katana.position = katanaStartPos;
                katana.rotation = katanaStartRot;
                katana.linearVelocity = Vector3.zero;
                katana.angularVelocity = Vector3.zero;
            }
        }
    }
}
