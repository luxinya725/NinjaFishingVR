using UnityEngine;

public class BobberRotation : MonoBehaviour
{
    public Transform rodTip;
    public RodLine rodLine;

    Quaternion targetRotation;

    [SerializeField] float groundDistance = 0.05f;
    [SerializeField] LayerMask groundLayer;

    bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, groundDistance, groundLayer);
    }

    public void UpdateRotation()
    {
        if (IsGrounded()) {
            targetRotation = Quaternion.Euler(0f, 0f, 0f);
        } else {
            Vector3 dir = rodLine.secondLastPos - rodLine.lastPos;
            targetRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        }
        transform.rotation = targetRotation; //Quaternion.Slerp(transform.rotation, targetRotation, 60f * Time.deltaTime);
    }
}
