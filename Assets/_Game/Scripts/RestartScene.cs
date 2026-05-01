using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class RestartScene : MonoBehaviour
{
    private InputAction restartAction;

    private void OnEnable()
    {
        restartAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/r");
        restartAction.performed += _ => Restart();
        restartAction.Enable();
    }

    private void OnDisable()
    {
        restartAction.Disable();
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}