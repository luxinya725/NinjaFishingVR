using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[System.Serializable]
public class SceneReference
{
    [SerializeField] Object sceneAsset;
    [SerializeField] string sceneName;

    public string SceneName => sceneName;

#if UNITY_EDITOR
    public void OnValidate()
    {
        if (sceneAsset != null)
            sceneName = sceneAsset.name;
    }
#endif
}