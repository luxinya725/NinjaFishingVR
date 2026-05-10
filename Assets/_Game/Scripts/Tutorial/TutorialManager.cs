using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    private static TutorialManager activeTutorial;

    private const int WelcomeStep = 0;
    private const int ChooseWeaponStep = 1;
    private const int CastBaitStep = 2;
    private const int HookFishStep = 3;
    private const int ReelFishStep = 4;
    private const int StoreFishStep = 5;
    private const int FaceCoolerStep = 6;
    private const int StartSlicingStep = 7;
    private const int SliceFishStep = 8;

    [SerializeField] private bool showTutorial = true;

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
    [SerializeField] private FishSpawner fishSpawner;
    [SerializeField] private Transform slicingFocusTarget;

    [Header("Tutorial Glow")]
    [SerializeField] private TutorialGlowTarget rodGlow;
    [SerializeField] private TutorialGlowTarget katanaGlow;
    [SerializeField] private TutorialGlowTarget coolerGlow;

    [Header("Step Sprites")]
    [SerializeField] private Sprite grabRodSprite;
    [SerializeField] private Sprite castSprite;
    [SerializeField] private Sprite minigameSprite;
    [SerializeField] private Sprite reelSprite;
    [SerializeField] private Sprite sliceSprite;
    [SerializeField] private Sprite slicingTriggerSprite;
    [SerializeField] private Sprite controllerNoHighlightSprite;

    [Header("Input Controls")]
    private InputAction continueAction;
    private InputAction goBackAction;

    [Header("Settings")]
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float successLingerDuration = 1.8f;
    [SerializeField] private float welcomeDuration = 2.5f;
    [SerializeField] private float autoAdvanceDelay = 0.35f;
    [SerializeField] private float reelCompleteDistance = 1.25f;
    [SerializeField] private float facingCoolerDotThreshold = 0.7f;

    private int currentStep = -1;
    private bool stepComplete;
    private bool tutorialFinished;
    private int savedRodStep = CastBaitStep;
    private int savedKatanaStep = FaceCoolerStep;
    private CanvasGroup canvasGroup;
    private RodLogic rodLogic;
    private Coroutine imageFlashCoroutine;
    private Coroutine textTransitionCoroutine;
    private Coroutine delayedAdvanceCoroutine;
    private bool fishDroppedInCooler;
    private bool slicingStarted;
    private bool fishSliced;

    private void Awake()
    {
        tutorialPanel.SetActive(showTutorial);
        if (!showTutorial) { gameObject.SetActive(false); return; }

        activeTutorial = this;

        continueAction = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/primaryButton");
        goBackAction = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/secondaryButton");

        if (tutorialPanel == null)
        {
            Debug.LogError("[Tutorial] tutorialPanel is not assigned!");
            return;
        }

        canvasGroup = tutorialPanel.GetComponent<CanvasGroup>() ?? tutorialPanel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        if (fishSpawner == null)
        {
            fishSpawner = FindAnyObjectByType<FishSpawner>();
        }

        if (slicingFocusTarget == null && fishSpawner != null)
        {
            slicingFocusTarget = fishSpawner.transform;
        }

        if (rod != null)
        {
            rodLogic = rod.GetComponent<RodLogic>();
        }

        if (titleText == null) Debug.LogError("[Tutorial] titleText is not assigned!");
        if (bodyText == null) Debug.LogError("[Tutorial] bodyText is not assigned!");
        if (stepImage == null) Debug.LogWarning("[Tutorial] stepImage is not assigned - images will not show.");
        if (bait == null) Debug.LogWarning("[Tutorial] bait is not assigned - fishing steps will never complete.");
        if (rod == null) Debug.LogWarning("[Tutorial] rod is not assigned - rod tutorial will never start.");
        if (katana == null) Debug.LogWarning("[Tutorial] katana is not assigned - slicing tutorial will never start.");
    }

    private void OnEnable()
    {
        continueAction?.Enable();
        continueAction.performed += OnContinuePerformed;

        goBackAction?.Enable();
        goBackAction.performed += OnGoBackPerformed;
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

    private void OnDestroy()
    {
        if (activeTutorial == this)
        {
            activeTutorial = null;
        }
    }

    private IEnumerator Start()
    {
        if (rod != null)
        {
            rod.selectEntered.AddListener(_ => OnRodGrabbed());
            rod.selectExited.AddListener(_ => OnWeaponDropped());
        }

        if (katana != null)
        {
            katana.selectEntered.AddListener(_ => OnKatanaGrabbed());
            katana.selectExited.AddListener(_ => OnWeaponDropped());
        }

        yield return null;

        AdvanceTo(WelcomeStep);
        ScheduleAdvance(ChooseWeaponStep, welcomeDuration);
    }

    private void Update()
    {
        if (tutorialFinished || stepComplete)
        {
            return;
        }

        switch (currentStep)
        {
            case CastBaitStep:
                if (bait != null && bait.IsInWater && !bait.Hooked)
                {
                    CompleteAndAdvance(HookFishStep);
                }
                break;

            case HookFishStep:
                if (bait != null && bait.FishWasCaughtInMinigame)
                {
                    CompleteWithSuccessMessage();
                }
                break;

            case ReelFishStep:
                if (IsFishReeledCloseEnough())
                {
                    CompleteAndAdvance(StoreFishStep);
                }
                break;

            case StoreFishStep:
                if (fishDroppedInCooler)
                {
                    CompleteAndFinish();
                }
                break;

            case FaceCoolerStep:
                if (IsFacingSlicingTarget())
                {
                    CompleteAndAdvance(StartSlicingStep);
                }
                break;

            case StartSlicingStep:
                if (slicingStarted || (fishSpawner != null && fishSpawner.IsRunning))
                {
                    CompleteAndAdvance(SliceFishStep);
                }
                break;

            case SliceFishStep:
                if (fishSliced)
                {
                    CompleteAndFinish();
                }
                break;
        }
    }

    private void OnContinuePerformed(InputAction.CallbackContext context)
    {
        if (tutorialFinished || currentStep != ChooseWeaponStep)
        {
            return;
        }
    }

    private void OnGoBackPerformed(InputAction.CallbackContext context)
    {
        if (tutorialFinished)
        {
            return;
        }

        if (currentStep >= CastBaitStep && currentStep <= StoreFishStep)
        {
            savedRodStep = currentStep;
            AdvanceTo(ChooseWeaponStep);
        }
        else if (currentStep >= FaceCoolerStep && currentStep <= SliceFishStep)
        {
            savedKatanaStep = currentStep;
            AdvanceTo(ChooseWeaponStep);
        }
    }

    private void OnRodGrabbed()
    {
        if (tutorialFinished || currentStep != ChooseWeaponStep)
        {
            return;
        }

        AdvanceTo(savedRodStep);
    }

    private void OnKatanaGrabbed()
    {
        if (tutorialFinished || currentStep != ChooseWeaponStep)
        {
            return;
        }

        AdvanceTo(savedKatanaStep);
    }

    private void OnWeaponDropped()
    {
        if (tutorialFinished)
        {
            return;
        }

        if (currentStep >= CastBaitStep && currentStep <= StoreFishStep)
        {
            savedRodStep = currentStep;
            AdvanceTo(ChooseWeaponStep);
        }
        else if (currentStep >= FaceCoolerStep && currentStep <= SliceFishStep)
        {
            savedKatanaStep = currentStep;
            AdvanceTo(ChooseWeaponStep);
        }
    }

    public void OnFishDroppedInCooler()
    {
        fishDroppedInCooler = true;
    }

    public void OnSlicingStarted()
    {
        slicingStarted = true;
    }

    public void OnFishSliced()
    {
        fishSliced = true;
    }

    public static void NotifyFishDroppedInCooler()
    {
        activeTutorial?.OnFishDroppedInCooler();
    }

    public static void NotifySlicingStarted()
    {
        activeTutorial?.OnSlicingStarted();
    }

    public static void NotifyFishSliced()
    {
        activeTutorial?.OnFishSliced();
    }

        private void DisableAllGlow()
    {
        rodGlow?.SetGlow(false);
        katanaGlow?.SetGlow(false);
        coolerGlow?.SetGlow(false);
    }

    private void EnableGlowForStep(int step)
    {
        switch (step)
        {
            case ChooseWeaponStep:
                rodGlow?.SetGlow(true);
                katanaGlow?.SetGlow(true);
                break;

            case StoreFishStep:
                coolerGlow?.SetGlow(true);
                break;

            case FaceCoolerStep:
                coolerGlow?.SetGlow(true);
                break;

            case StartSlicingStep:
                coolerGlow?.SetGlow(true);
                break;
        }
    }

    private void CompleteAndAdvance(int nextStep, float delay = -1f)
    {
        CompleteCurrentStep();
        ScheduleAdvance(nextStep, delay >= 0f ? delay : autoAdvanceDelay);
    }

    private void CompleteAndFinish(float delay = -1f)
    {
        CompleteCurrentStep();
        ScheduleAdvance(-1, delay >= 0f ? delay : autoAdvanceDelay);
    }

    private void CompleteWithSuccessMessage()
    {
        if (stepComplete)
        {
            return;
        }

        stepComplete = true;
        StopPendingTransitions();
        delayedAdvanceCoroutine = StartCoroutine(ShowSuccessAndAdvance());
    }

    private void CompleteCurrentStep()
    {
        if (stepComplete)
        {
            return;
        }

        stepComplete = true;
    }

    private void ScheduleAdvance(int nextStep, float delay)
    {
        if (delayedAdvanceCoroutine != null)
        {
            StopCoroutine(delayedAdvanceCoroutine);
        }

        delayedAdvanceCoroutine = StartCoroutine(AdvanceAfterDelay(nextStep, Mathf.Max(0f, delay)));
    }

    private IEnumerator AdvanceAfterDelay(int nextStep, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        delayedAdvanceCoroutine = null;

        if (tutorialFinished)
        {
            yield break;
        }

        if (nextStep < 0)
        {
            FinishTutorial();
        }
        else
        {
            AdvanceTo(nextStep);
        }
    }

    private IEnumerator ShowSuccessAndAdvance()
    {
        yield return TransitionText("Fish Caught!", "The fish will reel in automatically.\nGet your left hand ready to grab it with trigger.", false);
        yield return new WaitForSeconds(successLingerDuration);

        delayedAdvanceCoroutine = null;

        if (!tutorialFinished && currentStep == HookFishStep)
        {
            AdvanceTo(ReelFishStep);
        }
    }

    private void AdvanceTo(int step)
    {
        if (tutorialFinished && step >= 0)
        {
            return;
        }

        StopPendingTransitions();

        currentStep = step;
        stepComplete = false;

        DisableAllGlow();
        EnableGlowForStep(step);

        if (imageFlashCoroutine != null)
        {
            StopCoroutine(imageFlashCoroutine);
            imageFlashCoroutine = null;
        }

        string title;
        string body;
        Sprite imageForStep;
        bool flashImage;

        switch (step)
        {
            case WelcomeStep:
                title = "Welcome to RealDeal!";
                body = "Grab the rod or the katana to begin.";
                imageForStep = null;
                flashImage = false;
                break;

            case ChooseWeaponStep:
                title = "Choose Your Weapon";
                body = "Pick up the fishing rod or the katana. The tutorial will continue from where you left off.";
                imageForStep = grabRodSprite;
                flashImage = true;
                break;

            case CastBaitStep:
                title = "Cast the Bait";
                body = "Press trigger while swinging the rod to throw the bobber into the water.";
                imageForStep = castSprite;
                flashImage = true;
                break;

            case HookFishStep:
                title = "Fish are biting!";
                body = "Use the thumbstick to steer the bobber and keep it within the circle.";
                imageForStep = minigameSprite;
                flashImage = true;
                break;

            case ReelFishStep:
                title = "Fish Caught!";
                body = "The fish will reel in automatically.\nUse your left hand trigger to grab it when it reaches you.";
                imageForStep = reelSprite;
                flashImage = true;
                break;

            case StoreFishStep:
                title = "Store the Fish";
                body = "Grab the fish with your left hand trigger,\nor move it to the cooler and drop it inside.";
                imageForStep = null;
                flashImage = false;
                break;

            case FaceCoolerStep:
                title = "Face the Cooler";
                body = "Face the cooler to line up the slicing mini game.";
                imageForStep = sliceSprite;
                flashImage = false;
                break;

            case StartSlicingStep:
                title = "Start Slicing";
                body = "Press trigger to start the mini game.";
                imageForStep = slicingTriggerSprite != null ? slicingTriggerSprite : castSprite;
                flashImage = true;
                break;

            case SliceFishStep:
                title = "Slice the Fish";
                body = "Swing the katana around to slice the fish.";
                imageForStep = sliceSprite;
                flashImage = false;
                break;

            default:
                FinishTutorial();
                return;
        }

        if (stepImage != null)
        {
            stepImage.enabled = imageForStep != null;
            if (imageForStep != null)
            {
                if (flashImage)
                {
                    imageFlashCoroutine = StartCoroutine(FlashStepImage(imageForStep));
                }
                else
                {
                    stepImage.sprite = imageForStep;
                }
            }
        }

        textTransitionCoroutine = StartCoroutine(TransitionText(title, body, step == WelcomeStep));
    }

    private void FinishTutorial()
    {
        StopPendingTransitions();
        DisableAllGlow();
        tutorialFinished = true;
        currentStep = -1;
        stepComplete = true;
        textTransitionCoroutine = StartCoroutine(FadeOut());
    }

    private void StopPendingTransitions()
    {
        if (delayedAdvanceCoroutine != null)
        {
            StopCoroutine(delayedAdvanceCoroutine);
            delayedAdvanceCoroutine = null;
        }

        if (textTransitionCoroutine != null)
        {
            StopCoroutine(textTransitionCoroutine);
            textTransitionCoroutine = null;
        }
    }

    private bool IsFishReeledCloseEnough()
    {
        if (bait == null || !bait.HasCaughtFishAttached || bait.HookMinigameActive)
        {
            return false;
        }

        if (rodLogic == null)
        {
            return bait.FishWasCaughtInMinigame;
        }

        return Vector3.Distance(bait.transform.position, rodLogic.RodTipPosition) <= reelCompleteDistance;
    }

    private bool IsFacingSlicingTarget()
    {
        Transform viewer = Camera.main != null ? Camera.main.transform : tutorialCanvasRoot;
        Transform target = slicingFocusTarget != null ? slicingFocusTarget : fishSpawner != null ? fishSpawner.transform : null;

        if (viewer == null || target == null)
        {
            return false;
        }

        Vector3 toTarget = target.position - viewer.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f)
        {
            return true;
        }

        Vector3 viewerForward = viewer.forward;
        viewerForward.y = 0f;
        if (viewerForward.sqrMagnitude < 0.001f)
        {
            return false;
        }

        return Vector3.Dot(viewerForward.normalized, toTarget.normalized) >= facingCoolerDotThreshold;
    }

    private IEnumerator TransitionText(string title, string body, bool skipFadeOut)
    {
        if (skipFadeOut)
        {
            yield return SetTextNoFadeOut(title, body);
        }
        else
        {
            yield return SetText(title, body);
        }

        textTransitionCoroutine = null;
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
        canvasGroup.alpha = 0f;
        titleText.text = title;
        bodyText.text = body;
        yield return FadeIn();
    }

    private IEnumerator SetText(string title, string body)
    {
        yield return FadeOut();
        titleText.text = title;
        bodyText.text = body;
        yield return FadeIn();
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
