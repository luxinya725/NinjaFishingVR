using System.Collections.Generic;
using UnityEngine;

public class HelperManager : MonoBehaviour
{
    [System.Serializable]
    public class ResettableObject
    {
        public Rigidbody body;

        [HideInInspector] public Vector3 startPosition;
        [HideInInspector] public Quaternion startRotation;
    }

    [SerializeField] private Collider boatCollider;
    [SerializeField] private List<ResettableObject> objects = new();

    [SerializeField] private float resetDistance = 5f;
    [SerializeField] private float checkInterval = 4f;

    private float timer;

    private void Start()
    {
        foreach (ResettableObject obj in objects)
        {
            if (obj.body == null)
                continue;

            obj.startPosition = obj.body.position;
            obj.startRotation = obj.body.rotation;
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer < checkInterval)
            return;

        timer = 0f;

        foreach (ResettableObject obj in objects)
        {
            if (obj.body == null)
                continue;

            Vector3 closestPoint =
                boatCollider.ClosestPoint(obj.body.position);

            float distance =
                Vector3.Distance(obj.body.position, closestPoint);

            if (distance > resetDistance)
            {
                ResetObject(obj);
            }
        }
    }

    private void ResetObject(ResettableObject obj)
    {
        obj.body.position = obj.startPosition;
        obj.body.rotation = obj.startRotation;

        obj.body.linearVelocity = Vector3.zero;
        obj.body.angularVelocity = Vector3.zero;
    }

    public void SetObjectBody(int index, Rigidbody newBody)
    {
        // 0 = fishing rod, 1 = katana, 2 = hologram
        if (index < 0 || index >= objects.Count)
            return;

        objects[index].body = newBody;

        if (newBody != null)
        {
            objects[index].startPosition = newBody.position;
            objects[index].startRotation = newBody.rotation;
        }
    }
}