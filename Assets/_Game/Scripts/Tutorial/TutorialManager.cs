using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Image stepImage;

    [Header("Game References")]
    [SerializeField] private Bait bait;
    [SerializeField] private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable rod;
    [SerializeField] private Transform tutorialCanvasRoot;

    [Header("Step Sprites")]
    [SerializeField] private Sprite grabRodSprite;
    [SerializeField] private Sprite castSprite;
    [SerializeField] private Sprite minigameSprite;
    [SerializeField] private Sprite reelSprite;

    [Header("Settings")]
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float successLingerDuration = 1.8f;
    [SerializeField] private float welcomeDuration = 2.5f;

    private int currentStep = -1;
    private bool stepComplete = false;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        if (tutorialPanel == null)
        {
            Debug.LogError("[Tutorial] tutorialPanel is not assigned!");
            return;
        }

        canvasGroup = tutorialPanel.GetComponent<CanvasGroup>()
                      ?? tutorialPanel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        Debug.Log("[Tutorial] Awake — CanvasGroup found, alpha set to 0");

        if (titleText == null) Debug.LogError("[Tutorial] titleText is not assigned!");
        if (bodyText == null) Debug.LogError("[Tutorial] bodyText is not assigned!");
        if (stepImage == null) Debug.LogWarning("[Tutorial] stepImage is not assigned — images will not show.");
        if (bait == null) Debug.LogWarning("[Tutorial] bait is not assigned — steps 2/3/4 will never complete.");
        if (rod == null) Debug.LogWarning("[Tutorial] rod is not assigned — step 1 will never complete.");
    }

    private IEnumerator Start()
    {
        if (rod != null)
        {
            rod.selectEntered.AddListener(_ => OnRodGrabbed());
            Debug.Log("[Tutorial] Rod grab event wired.");
        }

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
                if (bait != null && bait.FishWasCaughtInMinigame)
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
            "Good job!",
            "Nice! Now let's start fishing — wait for a bite...",
            "Fish on! Keep it up!",
            "Great catch! Now reel it in.\n Hold Trigger to reel.",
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
        Sprite imageForStep = null;

        switch (step)
        {
            case 0:
                title = "Welcome to RealDeal!";
                body = "Let's get started — grab the rod.";
                break;

            case 1:
                title = "Grab the Rod";
                body = "Reach out and grip the fishing rod with your hand.";
                imageForStep = grabRodSprite;
                break;

            case 2:
                title = "Cast the Bait";
                body = "Press the trigger button and\nswing the rod forward to launch the bobber into the water.";
                imageForStep = castSprite;
                break;

            case 3:
                title = "Fish are biting!";
                body = "Keep the bobber inside the moving circle.\nUse the right thumbstick to steer.";
                imageForStep = minigameSprite;
                break;

            case 4:
                title = "Reel it in!";
                body = "Hold the B button on the right controller to reel in the fish.";
                imageForStep = reelSprite;
                break;

            case 5:
                title = "Almost done!";
                body = "Drop the fish into the cooler to finish, by grabbing it with your hand or pressing A.";
                break;

            default:
                Debug.Log("[Tutorial] All steps complete. Fading out.");
                StartCoroutine(FadeOut());
                return;
        }

        if (stepImage != null)
        {
            stepImage.sprite = imageForStep;
            stepImage.enabled = imageForStep != null;
            Debug.Log($"[Tutorial] Step image set to: {(imageForStep != null ? imageForStep.name : "None")}");
        }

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
        // Debug.Log("[Tutorial] FadeIn start");
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeDuration;
            canvasGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        // Debug.Log("[Tutorial] FadeIn complete");
    }

    private IEnumerator FadeOut()
    {
        // Debug.Log("[Tutorial] FadeOut start");
        float t = 1f;
        while (t > 0f)
        {
            t -= Time.deltaTime / fadeDuration;
            canvasGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        // Debug.Log("[Tutorial] FadeOut complete");
    }
}