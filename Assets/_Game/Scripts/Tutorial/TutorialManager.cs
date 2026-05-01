using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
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
    [SerializeField] private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable katana;
    [SerializeField] private Transform tutorialCanvasRoot;

    [Header("Step Sprites")]
    [SerializeField] private Sprite grabRodSprite;
    [SerializeField] private Sprite castSprite;
    [SerializeField] private Sprite minigameSprite;
    [SerializeField] private Sprite reelSprite;
    [SerializeField] private Sprite sliceSprite;
    [SerializeField] private Sprite controllerNoHighlightSprite; // Assign the default non-highlighted controller image

    [Header("Input Controls")]
    private InputAction continueAction; // Hardcoded to Left Controller X button
    private InputAction goBackAction;   // Hardcoded to Left Controller Y button

    [Header("Settings")]
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float successLingerDuration = 1.8f;
    [SerializeField] private float welcomeDuration = 2.5f;

    private int currentStep = -1;
    private bool stepComplete = false;
    private bool tryingToAdvance = false;
    private bool tutorialFinished = false;
    private int savedRodStep = 2;
    private int savedKatanaStep = 6;
    private CanvasGroup canvasGroup;
    private Coroutine imageFlashCoroutine;

    private void Awake()
    {
        // Hardcode bindings to the Left Controller
        continueAction = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/primaryButton");
        goBackAction = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/secondaryButton");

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

    private void OnEnable()
    {
        if (continueAction != null)
        {
            continueAction.Enable();
            continueAction.performed += OnContinuePerformed;
        }
        if (goBackAction != null)
        {
            goBackAction.Enable();
            goBackAction.performed += OnGoBackPerformed;
        }
    }

    private void OnDisable()
    {
        if (continueAction != null)
        {
            continueAction.performed -= OnContinuePerformed;
            continueAction.Disable();
        }
        if (goBackAction != null)
        {
            goBackAction.performed -= OnGoBackPerformed;
            goBackAction.Disable();
        }
    }

    private void OnContinuePerformed(InputAction.CallbackContext context)
    {
        if (stepComplete && !tryingToAdvance)
        {
            tryingToAdvance = true;
            if (currentStep == 3) // Only show success when the fish is hooked/caught from the minigame
            {
                StartCoroutine(ShowSuccessAndAdvance());
            }
            else
            {
                AdvanceTo(currentStep + 1);
            }
        }
    }

    private void OnGoBackPerformed(InputAction.CallbackContext context)
    {
        if (currentStep > 1)
        {
            AdvanceTo(currentStep - 1);
        }
    }

    private IEnumerator Start()
    {
        if (rod != null)
        {
            rod.selectEntered.AddListener(_ => OnRodGrabbed());
            rod.selectExited.AddListener(_ => OnWeaponDropped());
            Debug.Log("[Tutorial] Rod grab event wired.");
        }

        if (katana != null)
        {
            katana.selectEntered.AddListener(_ => OnKatanaGrabbed());
            katana.selectExited.AddListener(_ => OnWeaponDropped());
            Debug.Log("[Tutorial] Katana grab event wired.");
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
        if (currentStep == 1 && !tutorialFinished)
        {
            AdvanceTo(savedRodStep);
        }
    }

    private void OnKatanaGrabbed()
    {
        Debug.Log($"[Tutorial] Katana grabbed. Switching to slicing tutorial.");
        if (currentStep == 1 && !tutorialFinished)
        {
            AdvanceTo(savedKatanaStep);
        }
    }

    private void OnWeaponDropped()
    {
        if (tutorialFinished) return;

        Debug.Log($"[Tutorial] Weapon dropped. Current step: {currentStep}");
        if (currentStep >= 2 && currentStep <= 5)
        {
            savedRodStep = currentStep;
            AdvanceTo(1);
        }
        else if (currentStep == 6)
        {
            savedKatanaStep = currentStep;
            AdvanceTo(1);
        }
    }

    public void OnFishDroppedInCooler()
    {
        Debug.Log($"[Tutorial] Fish dropped in cooler. Current step: {currentStep}");
        if (currentStep == 5)
            CompleteCurrentStep();
    }

    public void OnFishSliced()
    {
        Debug.Log($"[Tutorial] Fish sliced. Current step: {currentStep}");
        if (currentStep == 6)
            CompleteCurrentStep();
    }

    private void CompleteCurrentStep()
    {
        Debug.Log($"[Tutorial] Step {currentStep} completed.");
        stepComplete = true;
        
        bodyText.text += "\n\n<color=green>✓ Step Complete</color>\n<size=80%>(Press X to continue)</size>";
    }

    private IEnumerator ShowSuccessAndAdvance()
    {
        string successMessage = "Great catch! Now reel it in.\n Hold Trigger to reel.";
        
        Debug.Log($"[Tutorial] Showing success message: \"{successMessage}\"");
        yield return StartCoroutine(SetText("", successMessage));
        yield return new WaitForSeconds(successLingerDuration);

        AdvanceTo(currentStep + 1);
    }

    private void AdvanceTo(int step)
    {
        Debug.Log($"[Tutorial] AdvanceTo({step})");
        currentStep = step;
        stepComplete = false;
        tryingToAdvance = false;

        if (imageFlashCoroutine != null)
        {
            StopCoroutine(imageFlashCoroutine);
            imageFlashCoroutine = null;
        }

        string title = "";
        string body = "";
        Sprite imageForStep = null;

        switch (step)
        {
            case 0:
                title = "Welcome to RealDeal!";
                body = "Let's get started — grab the rod or the katana.";
                break;

            case 1:
                title = "Choose Your Weapon";
                body = "Reach out and grip the fishing rod or the katana with your hand.";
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

            case 6:
                title = "Slicing Game";
                body = "Slice the fish with your katana!";
                imageForStep = sliceSprite;
                break;

            default:
                Debug.Log("[Tutorial] All steps complete. Fading out.");
                tutorialFinished = true;
                StartCoroutine(FadeOut());
                return;
        }

        if (step > 1)
        {
            body += "\n\n<size=80%>(Press Y to go back)</size>";
        }

        if (stepImage != null)
        {
            stepImage.enabled = imageForStep != null;
            if (imageForStep != null)
            {
                // Katana slicing step does not flash the image
                if (step == 6)
                {
                    stepImage.sprite = imageForStep;
                }
                else
                {
                    imageFlashCoroutine = StartCoroutine(FlashStepImage(imageForStep));
                }
            }
            Debug.Log($"[Tutorial] Step image set to: {(imageForStep != null ? imageForStep.name : "None")}");
        }

        if (step == 0)
            StartCoroutine(SetTextNoFadeOut(title, body));
        else
            StartCoroutine(SetText(title, body));
    }

    private IEnumerator FlashStepImage(Sprite highlightSprite)
    {
        while (true)
        {
            stepImage.sprite = highlightSprite;
            yield return new WaitForSeconds(0.5f);
            
            if (controllerNoHighlightSprite != null)
            {
                stepImage.sprite = controllerNoHighlightSprite;
            }
            yield return new WaitForSeconds(0.5f);
        }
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