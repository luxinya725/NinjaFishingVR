using UnityEngine;

public class CoolerAnimation : MonoBehaviour
{
    [SerializeField] private GameObject lid;

    public void Show()
    {
        lid.SetActive(true);
    }

    public void Hide()
    {
        lid.SetActive(false);
    }
}