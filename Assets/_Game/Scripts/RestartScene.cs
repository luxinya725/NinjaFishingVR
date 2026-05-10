using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class RestartScene : MonoBehaviour
{
    [SerializeField] private InputActionReference restartAction;
    [SerializeField] private Transform respawnPoint;
    private XROrigin xrOrigin;

    private void Awake()
    {
        xrOrigin = FindAnyObjectByType<XROrigin>();
        ResetPosition();
    }

    private void OnEnable()
    {
        restartAction.action.performed += OnRestart;
        restartAction.action.Enable();
    }

    private void OnDisable()
    {
        restartAction.action.performed -= OnRestart;
        restartAction.action.Disable();
    }

    private void OnRestart(InputAction.CallbackContext ctx)
    {
        Restart();
    }

    private void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        ResetPosition();
    }
    private void ResetPosition()
    {
        xrOrigin.MoveCameraToWorldLocation(respawnPoint.position);
        xrOrigin.MatchOriginUpCameraForward(respawnPoint.up, respawnPoint.forward);
    }
}