using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BaitState))]
public class BaitStateDebugView : MonoBehaviour
{
    [SerializeField] private BaitState state;
    [SerializeField] private bool showOverlay = true;
    [SerializeField] private Vector2 position = new(20f, 20f);

    private void Reset()
    {
        state = GetComponent<BaitState>();
    }

    private void OnGUI()
    {
        if (!showOverlay || state == null)
        {
            return;
        }

        float x = position.x;
        float y = position.y;
        const float lineHeight = 20f;

        GUI.Label(new Rect(x, y, 400f, lineHeight), $"Phase: {state.Phase}");
        y += lineHeight;
        GUI.Label(new Rect(x, y, 400f, lineHeight), $"In Water: {state.IsInWater}");
        y += lineHeight;
        GUI.Label(new Rect(x, y, 400f, lineHeight), $"Has Fish: {state.HasFish}");
        y += lineHeight;
        GUI.Label(new Rect(x, y, 400f, lineHeight), $"Last Result: {state.LastHookResult}");
    }
}