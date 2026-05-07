using UnityEngine;

public class ModelRotator : MonoBehaviour
{
    [SerializeField] private float speed = 50f;

    void Update()
    {
        transform.Rotate(Vector3.up, speed * Time.deltaTime, Space.World);
    }
}