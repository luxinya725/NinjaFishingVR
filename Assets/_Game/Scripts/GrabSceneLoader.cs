using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class XRLoadSceneOnSelect : MonoBehaviour
{
    [Header("Scene To Load")]
    public SceneReference sceneToLoad;

    XRBaseInteractable interactable;
    bool loading = false;

    void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
    }

    void OnEnable()
    {
        interactable.activated.AddListener(OnActivate);
    }

    void OnDisable()
    {
        interactable.activated.RemoveListener(OnActivate);
    }

    void OnActivate(ActivateEventArgs args)
    {
        if (loading) return;
        loading = true;

        SceneManager.LoadScene(sceneToLoad.SceneName, LoadSceneMode.Single);
    }
}