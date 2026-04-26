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
    [SerializeField] private Transform tutorialCanvasRoot; // follows camera rig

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
    }

    private IEnumerator Start()
    {
        // Wire XR grab event — no changes needed to rod scripts
        if (rod != null)
            rod.selectEntered.AddListener(_ => OnRodGrabbed());

        // Show welcome message, then auto-advance to step 1
        AdvanceTo(0);
        yield return new WaitForSeconds(welcomeDuration);
        AdvanceTo(1);
    }

    private void Update()
    {
        if (stepComplete) return;

        switch (currentStep)
        {
            case 2: // Wait for bobber in water, not yet hooked
                if (bait != null && bait.IsInWater && !bait.Hooked)
                    CompleteCurrentStep();
                break;

            case 3: // Wait for minigame to start
                if (bait != null && bait.HookMinigameActive)
                    CompleteCurrentStep();
                break;

            case 4: // Wait for successful catch
                if (bait != null && bait.FishWasCaughtInMinigame && !bait.HookMinigameActive)
                    CompleteCurrentStep();
                break;
        }
    }

    private void OnRodGrabbed()
    {
        if (currentStep == 1)
            CompleteCurrentStep();
    }

    // Called from CoolerZone.cs when fish enters cooler trigger
    public void OnFishDroppedInCooler()
    {
        if (currentStep == 5)
            CompleteCurrentStep();
    }

    private void CompleteCurrentStep()
    {
        stepComplete = true;
        StartCoroutine(ShowSuccessAndAdvance());
    }

    private IEnumerator ShowSuccessAndAdvance()
    {
        // Show feedback message before moving on
        string[] successMessages = {
            "",                                                      // step 0 - no success msg
            "Good job! 🎣",
            "Nice! Now let's start fishing — wait for a bite...",
            "Fish on! Keep it up!",
            "Great catch! Now reel it in.\n🎮 Hold Trigger to reel.",
            "Perfect! Drop the fish in the cooler."
        };

        if (currentStep < successMessages.Length && successMessages[currentStep] != "")
        {
            yield return StartCoroutine(SetText("", successMessages[currentStep]));
            yield return new WaitForSeconds(successLingerDuration);
        }

        AdvanceTo(currentStep + 1);
    }

    private void AdvanceTo(int step)
    {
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
                body = "Swing the rod forward to launch the bobber into the water.";
                break;
            case 3:
                title = "Fish are biting!";
                body = "Keep the bobber inside the moving circle.\n🕹️ Use the right thumbstick to steer.";
                break;
            case 4:
                title = "Reel it in!";
                body = "Hold 🎮 Trigger to reel, use the thumbstick to guide the line.";
                break;
            case 5:
                title = "Almost done!";
                body = "Drop the fish into the cooler to finish.";
                break;
            default:
                StartCoroutine(FadeOut());
                return;
        }

        StartCoroutine(SetText(title, body));
    }

    private IEnumerator SetText(string title, string body)
    {
        yield return StartCoroutine(FadeOut());
        titleText.text = title;
        bodyText.text = body;
        yield return StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeDuration;
            canvasGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
    }

    private IEnumerator FadeOut()
    {
        float t = 1f;
        while (t > 0f)
        {
            t -= Time.deltaTime / fadeDuration;
            canvasGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
    }
}
