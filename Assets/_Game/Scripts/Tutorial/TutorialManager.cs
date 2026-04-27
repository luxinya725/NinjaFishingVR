using System.Collections;
using UnityEngine;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;

    [Header("Game References")]
    [SerializeField] private Bait bait;
    [SerializeField] private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable rod;
    [SerializeField] private Transform tutorialCanvasRoot;

    [Header("Settings")]
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float successLingerDuration = 1.8f;
    [SerializeField] private float welcomeDuration = 2.5f;

    private int currentStep = -1;
    private bool stepComplete = false;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = tutorialPanel.GetComponent<CanvasGroup>()
                      ?? tutorialPanel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        Debug.Log("[Tutorial] Awake — CanvasGroup found, alpha set to 0");

        // Warn if any required references are missing
        if (tutorialPanel == null) Debug.LogError("[Tutorial] tutorialPanel is not assigned!");
        if (titleText == null)     Debug.LogError("[Tutorial] titleText is not assigned!");
        if (bodyText == null)      Debug.LogError("[Tutorial] bodyText is not assigned!");
        if (bait == null)          Debug.LogWarning("[Tutorial] bait is not assigned — steps 2/3/4 will never complete.");
        if (rod == null)           Debug.LogWarning("[Tutorial] rod is not assigned — step 1 will never complete.");
    }

    private IEnumerator Start()
    {
        if (rod != null)
        {
            rod.selectEntered.AddListener(_ => OnRodGrabbed());
            Debug.Log("[Tutorial] Rod grab event wired.");
        }

        // Wait one frame for XR simulator to initialize camera position
        Debug.Log("[Tutorial] Waiting one frame for XR init...");
        yield return null;
        Debug.Log("[Tutorial] XR init done. Starting tutorial.");

        AdvanceTo(0);
        yield return new WaitForSeconds(welcomeDuration);
        AdvanceTo(1);
    }

    private void Update()
    {
        if (stepComplete) return;

        switch (currentStep)
        {
            case 2:
                if (bait != null && bait.IsInWater && !bait.Hooked)
                    CompleteCurrentStep();
                break;

            case 3:
                if (bait != null && bait.HookMinigameActive)
                    CompleteCurrentStep();
                break;

            case 4:
                if (bait != null && bait.FishWasCaughtInMinigame && !bait.HookMinigameActive)
                    CompleteCurrentStep();
                break;
        }
    }

    private void OnRodGrabbed()
    {
        Debug.Log($"[Tutorial] Rod grabbed. Current step: {currentStep}");
        if (currentStep == 1)
            CompleteCurrentStep();
    }

    public void OnFishDroppedInCooler()
    {
        Debug.Log($"[Tutorial] Fish dropped in cooler. Current step: {currentStep}");
        if (currentStep == 5)
            CompleteCurrentStep();
    }

    private void CompleteCurrentStep()
    {
        Debug.Log($"[Tutorial] Step {currentStep} completed.");
        stepComplete = true;
        StartCoroutine(ShowSuccessAndAdvance());
    }

    private IEnumerator ShowSuccessAndAdvance()
    {
        string[] successMessages = {
            "",
            "Good job! 🎣",
            "Nice! Now let's start fishing — wait for a bite...",
            "Fish on! Keep it up!",
            "Great catch! Now reel it in.\n🎮 Hold Trigger to reel.",
            "Perfect! Drop the fish in the cooler."
        };

        if (currentStep < successMessages.Length && successMessages[currentStep] != "")
        {
            Debug.Log($"[Tutorial] Showing success message for step {currentStep}: \"{successMessages[currentStep]}\"");
            yield return StartCoroutine(SetText("", successMessages[currentStep]));
            yield return new WaitForSeconds(successLingerDuration);
        }

        AdvanceTo(currentStep + 1);
    }

    private void AdvanceTo(int step)
    {
        Debug.Log($"[Tutorial] AdvanceTo({step})");
        currentStep = step;
        stepComplete = false;

        string title = "";
        string body = "";

        switch (step)
        {
            case 0:
                title = "Welcome to RealDeal!";
                body = "Let's get started — grab the rod.";
                break;
            case 1:
                title = "Grab the Rod";
                body = "Reach out and grip the fishing rod with your hand.";
                break;
            case 2:
                title = "Cast the Bait";
                body = "Press the trigger button and \n swing the rod forward to launch the bobber into the water.";
                break;
            case 3:
                title = "Fish are biting!";
                body = "Keep the bobber inside the moving circle.\n Use the right thumbstick to steer.";
                break;
            case 4:
                title = "Reel it in!";
                body = "Hold the B button on the right controller to reel in the fish.";
                break;
            case 5:
                title = "Almost done!";
                body = "Drop the fish into the cooler to finish.";
                break;
            default:
                Debug.Log("[Tutorial] All steps complete. Fading out.");
                StartCoroutine(FadeOut());
                return;
        }

        // Step 0: skip fade-out so it appears instantly
        if (step == 0)
            StartCoroutine(SetTextNoFadeOut(title, body));
        else
            StartCoroutine(SetText(title, body));
    }

    private IEnumerator SetTextNoFadeOut(string title, string body)
    {
        Debug.Log($"[Tutorial] SetTextNoFadeOut — title: \"{title}\"");
        canvasGroup.alpha = 0f;
        titleText.text = title;
        bodyText.text = body;
        yield return StartCoroutine(FadeIn());
    }

    private IEnumerator SetText(string title, string body)
    {
        Debug.Log($"[Tutorial] SetText — title: \"{title}\"");
        yield return StartCoroutine(FadeOut());
        titleText.text = title;
        bodyText.text = body;
        yield return StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        Debug.Log("[Tutorial] FadeIn start");
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeDuration;
            canvasGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        Debug.Log("[Tutorial] FadeIn complete");
    }

    private IEnumerator FadeOut()
    {
        Debug.Log("[Tutorial] FadeOut start");
        float t = 1f;
        while (t > 0f)
        {
            t -= Time.deltaTime / fadeDuration;
            canvasGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        Debug.Log("[Tutorial] FadeOut complete");
    }
}
