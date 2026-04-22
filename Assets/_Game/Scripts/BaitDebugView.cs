using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public class BaitDebugView : MonoBehaviour
{
    [Header("Hook Minigame Debug")]
    [Tooltip("Shows a simple runtime HUD with hook state, inside/outside, and progress for tuning.")]
    [SerializeField] private bool showHookDebugOverlay = false;
    [SerializeField] private Vector2 debugOverlayPosition = new Vector2(20f, 20f);
    [Tooltip("Shows a centered catch/escape status banner briefly after hook minigame completes.")]
    [SerializeField] private bool showHookResultIndicator = false;

    private Bait bait;
    private BaitRaceController raceController;
    private GUIStyle resultStyle;

    private void Awake()
    {
        bait = GetComponent<Bait>();
        raceController = GetComponent<BaitRaceController>();
    }

    private void OnGUI()
    {
        DrawHookResultIndicator();

        if (!showHookDebugOverlay || bait == null)
        {
            return;
        }

        float x = debugOverlayPosition.x;
        float y = debugOverlayPosition.y;
        float lineHeight = 20f;

        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, 450f, lineHeight), $"Hook Active: {bait.HookMinigameActive}");
        y += lineHeight;
        GUI.Label(new Rect(x, y, 450f, lineHeight), $"Hooked: {bait.Hooked} | Caught: {bait.FishWasCaughtInMinigame}");
        y += lineHeight;

        string zoneState = bait.LastBobberInsideCircle ? "INSIDE" : "OUTSIDE";
        GUI.Label(new Rect(x, y, 450f, lineHeight), $"Bobber Zone: {zoneState}");
        y += lineHeight;

        float hookProgress = bait.HookProgress;
        string phase = hookProgress > 0f ? "CATCH (GREEN)" : hookProgress < 0f ? "ESCAPE (RED)" : "NEUTRAL (WHITE)";
        GUI.Label(new Rect(x, y, 450f, lineHeight), $"Ring Phase: {phase}");
        y += lineHeight;

        GUI.Label(new Rect(x, y, 450f, lineHeight), $"Signed Progress: {hookProgress:0.00}");
        y += lineHeight;

        GUI.Label(new Rect(x, y, 450f, lineHeight), $"Difficulty: {bait.LastFishDifficulty:0.00}");
    }

    private void DrawHookResultIndicator()
    {
        if (!showHookResultIndicator || bait == null || !bait.HasRecentHookResult)
        {
            return;
        }

        if (resultStyle == null)
        {
            resultStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 26,
                fontStyle = FontStyle.Bold
            };
        }

        bool caught = bait.LastHookResultWasCatch;
        string text = caught ? "CATCH SUCCESS" : "FISH ESCAPED";
        Color previous = GUI.color;
        GUI.color = caught ? new Color(0.2f, 0.85f, 0.35f, 0.95f) : new Color(0.9f, 0.25f, 0.25f, 0.95f);

        float width = 340f;
        float height = 56f;
        Rect boxRect = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.12f, width, height);
        GUI.Box(boxRect, text, resultStyle);

        GUI.color = previous;
    }

#if UNITY_EDITOR
    // Gizmo drawing is only visible in Scene view.
    private void OnDrawGizmosSelected()
    {
        if (raceController == null)
        {
            raceController = GetComponent<BaitRaceController>();
        }

        Vector2 origin = transform.position;

        Handles.color = Color.red;
        Handles.DrawWireDisc(origin, Vector3.up, raceController != null ? raceController.AttractionRadius : 0f);

        Handles.color = Color.green;
        Handles.DrawWireDisc(origin, Vector3.up, raceController != null ? raceController.BiteRadius : 0f);

        Handles.color = Color.yellow;
        Vector3 circleCenter = (Application.isPlaying && bait != null) ? bait.HookCirclePosition : transform.position;
        float targetRadius = bait != null ? bait.HookTargetRadius : 0f;
        Handles.DrawWireDisc(new Vector2(circleCenter.x, circleCenter.z), Vector3.up, targetRadius);
    }
#endif
}
