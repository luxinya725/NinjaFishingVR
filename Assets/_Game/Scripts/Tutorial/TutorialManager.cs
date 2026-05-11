using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class TutorialManager : MonoBehaviour
{
    private enum Step
    {
        Hidden = -1,
        Welcome,
        ChooseWeapon,
        CastBait,
        HookFish,
        ReelFish,
        StoreFish,
        CheckCollectionBook,
        StartSlicing,
        SliceFish
    }

    private readonly struct StepView
    {
        public StepView(string title, string body, Sprite sprite = null, bool flashImage = false)
        {
            Title = title;
            Body = body;
            Sprite = sprite;
            FlashImage = flashImage;
        }

        public string Title { get; }
        public string Body { get; }
        public Sprite Sprite { get; }
        public bool FlashImage { get; }
    }

    private static TutorialManager activeTutorial;

    [SerializeField] private bool showTutorial = true;

    [Header("UI References")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Transform tutorialCanvasRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Image stepImage;

    [Header("Game References")]
    [SerializeField] private Bait bait;
    [SerializeField] private XRGrabInteractable rod;
    [SerializeField] private XRGrabInteractable katana;
    [SerializeField] private FishSpawner fishSpawner;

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

    [Header("Settings")]
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float successLingerDuration = 1.8f;
    [SerializeField] private float welcomeDuration = 2.5f;
    [SerializeField] private float collectionBookLingerDuration = 20f;
    [SerializeField] private float autoAdvanceDelay = 0.35f;
    [SerializeField] private float reelCompleteDistance = 1.25f;

    private Step currentStep = Step.Hidden;
    private Step savedRodStep = Step.CastBait;
    private Step savedKatanaStep = Step.StartSlicing;

    private CanvasGroup canvasGroup;
    private RodLogic rodLogic;
    private InputAction goBackAction;
    private Coroutine imageFlashCoroutine;
    private Coroutine textTransitionCoroutine;
    private Coroutine delayedAdvanceCoroutine;
    private Coroutine collectionBookLingerCoroutine;

    private bool tutorialFinished;
    private bool stepComplete;
    private bool fishDroppedInCooler;
    private bool slicingStarted;
    private bool fishSliced;
    private bool fishingComplete;
    private bool katanaComplete;

    private void Awake()
    {
        if (tutorialPanel == null)
        {
            Debug.LogError("[Tutorial] tutorialPanel is not assigned!", this);
            enabled = false;
            return;
        }

        tutorialPanel.SetActive(showTutorial);
        if (!showTutorial)
        {
            DestroyTutorialCanvasRoot();
            gameObject.SetActive(false);
            return;
        }

        activeTutorial = this;
        canvasGroup = tutorialPanel.GetComponent<CanvasGroup>() ?? tutorialPanel.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        fishSpawner ??= FindAnyObjectByType<FishSpawner>();
        rodLogic = rod != null ? rod.GetComponent<RodLogic>() : null;
        goBackAction = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/secondaryButton");

        if (titleText == null) Debug.LogError("[Tutorial] titleText is not assigned!", this);
        if (bodyText == null) Debug.LogError("[Tutorial] bodyText is not assigned!", this);
        if (stepImage == null) Debug.LogWarning("[Tutorial] stepImage is not assigned - images will not show.", this);
        if (bait == null) Debug.LogWarning("[Tutorial] bait is not assigned - fishing steps will never complete.", this);
        if (rod == null) Debug.LogWarning("[Tutorial] rod is not assigned - rod tutorial will never start.", this);
        if (katana == null) Debug.LogWarning("[Tutorial] katana is not assigned - slicing tutorial will never start.", this);
    }

    private void OnEnable()
    {
        goBackAction?.Enable();
        if (goBackAction != null)
        {
            goBackAction.performed += OnGoBackPerformed;
        }
    }

    private void OnDisable()
    {
        if (goBackAction == null)
        {
            return;
        }

        goBackAction.performed -= OnGoBackPerformed;
        goBackAction.Disable();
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
        rod?.selectEntered.AddListener(_ => OnRodGrabbed());
        rod?.selectExited.AddListener(_ => OnWeaponDropped());
        katana?.selectEntered.AddListener(_ => OnKatanaGrabbed());
        katana?.selectExited.AddListener(_ => OnWeaponDropped());

        yield return null;

        AdvanceTo(Step.Welcome);
        ScheduleAdvance(Step.ChooseWeapon, welcomeDuration);
    }

    private void Update()
    {
        if (tutorialFinished || stepComplete)
        {
            return;
        }

        switch (currentStep)
        {
            case Step.CastBait when bait != null && bait.IsInWater && !bait.Hooked:
                CompleteAndAdvance(Step.HookFish);
                break;
            case Step.HookFish when bait != null && bait.FishWasCaughtInMinigame:
                CompleteWithSuccessMessage();
                break;
            case Step.ReelFish when IsFishReeledCloseEnough():
                CompleteAndAdvance(Step.StoreFish);
                break;
            case Step.StoreFish when fishDroppedInCooler:
                CompleteAndAdvance(Step.CheckCollectionBook);
                break;
            case Step.StartSlicing when slicingStarted || (fishSpawner != null && fishSpawner.IsRunning):
                CompleteAndAdvance(Step.SliceFish);
                break;
            case Step.SliceFish when fishSliced:
                CompleteKatanaBranch();
                break;
        }
    }

    private void OnGoBackPerformed(InputAction.CallbackContext context)
    {
        if (CanRouteAwayFromCurrentStep())
        {
            SaveCurrentBranchProgress();
            AdvanceTo(Step.ChooseWeapon);
        }
    }

    private void OnRodGrabbed()
    {
        if (!tutorialFinished && currentStep == Step.ChooseWeapon && !fishingComplete)
        {
            AdvanceTo(savedRodStep);
        }
    }

    private void OnKatanaGrabbed()
    {
        if (!tutorialFinished && currentStep == Step.ChooseWeapon && !katanaComplete)
        {
            AdvanceTo(savedKatanaStep);
        }
    }

    private void OnWeaponDropped()
    {
        if (!CanRouteAwayFromCurrentStep())
        {
            return;
        }

        SaveCurrentBranchProgress();
        AdvanceTo(Step.ChooseWeapon);
    }

    public void OnFishDroppedInCooler() => fishDroppedInCooler = true;
    public void OnSlicingStarted() => slicingStarted = true;
    public void OnFishSliced() => fishSliced = true;

    public void OnCollectionBookOpened() { }

    public static void NotifyFishDroppedInCooler() => activeTutorial?.OnFishDroppedInCooler();
    public static void NotifySlicingStarted() => activeTutorial?.OnSlicingStarted();
    public static void NotifyFishSliced() => activeTutorial?.OnFishSliced();
    public static void NotifyCollectionBookOpened() => activeTutorial?.OnCollectionBookOpened();

    private bool CanRouteAwayFromCurrentStep()
    {
        return !tutorialFinished &&
            currentStep != Step.CheckCollectionBook &&
            !(stepComplete && (fishingComplete || katanaComplete));
    }

    private void SaveCurrentBranchProgress()
    {
        if (IsFishingStep(currentStep))
        {
            savedRodStep = currentStep;
        }
        else if (IsKatanaStep(currentStep))
        {
            savedKatanaStep = currentStep;
        }
    }

    private static bool IsFishingStep(Step step)
    {
        return step >= Step.CastBait && step <= Step.CheckCollectionBook;
    }

    private static bool IsKatanaStep(Step step)
    {
        return step >= Step.StartSlicing && step <= Step.SliceFish;
    }

    private void CompleteAndAdvance(Step nextStep, float delay = -1f)
    {
        CompleteCurrentStep();
        ScheduleAdvance(nextStep, delay >= 0f ? delay : autoAdvanceDelay);
    }

    private void CompleteFishingBranch(float delay = -1f)
    {
        fishingComplete = true;
        savedRodStep = Step.CheckCollectionBook;
        CompleteCurrentStep();
        ScheduleAdvance(GetStepAfterBranchComplete(), delay >= 0f ? delay : autoAdvanceDelay);
    }

    private void CompleteKatanaBranch(float delay = -1f)
    {
        katanaComplete = true;
        savedKatanaStep = Step.SliceFish;
        CompleteCurrentStep();
        ScheduleAdvance(GetStepAfterBranchComplete(), delay >= 0f ? delay : autoAdvanceDelay);
    }

    private Step GetStepAfterBranchComplete()
    {
        return fishingComplete && katanaComplete ? Step.Hidden : Step.ChooseWeapon;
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
        stepComplete = true;
    }

    private void ScheduleAdvance(Step nextStep, float delay)
    {
        if (delayedAdvanceCoroutine != null)
        {
            StopCoroutine(delayedAdvanceCoroutine);
        }

        delayedAdvanceCoroutine = StartCoroutine(AdvanceAfterDelay(nextStep, Mathf.Max(0f, delay)));
    }

    private IEnumerator AdvanceAfterDelay(Step nextStep, float delay)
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

        if (nextStep == Step.Hidden)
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
        yield return TransitionText(
            "A Fine Catch!",
            "The line draws tight. Ready your free hand.",
            skipFadeOut: false);
        yield return new WaitForSeconds(successLingerDuration);

        delayedAdvanceCoroutine = null;
        if (!tutorialFinished && currentStep == Step.HookFish)
        {
            AdvanceTo(Step.ReelFish);
        }
    }

    private void AdvanceTo(Step step)
    {
        if (tutorialFinished && step != Step.Hidden)
        {
            return;
        }

        StopPendingTransitions();
        currentStep = step;
        stepComplete = false;
        SetGlowForStep(step);
        StopImageFlash();

        StepView view = GetStepView(step);
        if (view.Title == null)
        {
            FinishTutorial();
            return;
        }

        ApplyStepImage(view.Sprite, view.FlashImage);
        textTransitionCoroutine = StartCoroutine(TransitionText(view.Title, view.Body, step == Step.Welcome));

        if (step == Step.CheckCollectionBook)
        {
            collectionBookLingerCoroutine = StartCoroutine(CompleteFishingAfterCollectionBookDelay());
        }
    }

    private IEnumerator CompleteFishingAfterCollectionBookDelay()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, collectionBookLingerDuration));
        collectionBookLingerCoroutine = null;

        if (!tutorialFinished && !fishingComplete && currentStep == Step.CheckCollectionBook)
        {
            CompleteFishingBranch(delay: 0f);
        }
    }

    private StepView GetStepView(Step step)
    {
        return step switch
        {
            Step.Welcome => new StepView(
                "Welcome",
                "Grab the fishing rod or the katana to begin."),
            Step.ChooseWeapon => GetChooseWeaponView(),
            Step.CastBait => new StepView(
                "Cast the Line",
                "Swing the rod, then press trigger to release the line.",
                castSprite,
                flashImage: true),
            Step.HookFish => new StepView(
                "Keep It Inside",
                "Use the right thumbstick to keep the bobber inside the circle.",
                minigameSprite,
                flashImage: true),
            Step.ReelFish => new StepView(
                "Grab the Fish",
                "The fish will reel in automatically. Grab it with your other hand.",
                reelSprite,
                flashImage: true),
            Step.StoreFish => new StepView(
                "Store the Fish",
                "Throw the fish into the cooler, or walk it there with the left thumbstick."),
            Step.CheckCollectionBook => new StepView(
                "Check the Collection",
                "Open the collection book on your watch."),
            Step.StartSlicing => new StepView(
                "Start Slicing",
                "Grab the katana, then press trigger while holding it.",
                slicingTriggerSprite != null ? slicingTriggerSprite : castSprite,
                flashImage: true),
            Step.SliceFish => new StepView(
                "Slice the Fish",
                "Slice as many times as you can before the buildup ends.",
                sliceSprite),
            _ => default
        };
    }

    private StepView GetChooseWeaponView()
    {
        if (fishingComplete)
        {
            return new StepView(
                "Pick Up the Katana",
                "Fishing is done. Grab the katana to learn slicing.",
                grabRodSprite,
                flashImage: true);
        }

        if (katanaComplete)
        {
            return new StepView(
                "Catch a Fish",
                "Slicing is done. Pick up the fishing rod to catch a fish.",
                grabRodSprite,
                flashImage: true);
        }

        return new StepView(
            "Choose Your Tool",
            "Pick up the fishing rod or the katana.",
            grabRodSprite,
            flashImage: true);
    }

    private void ApplyStepImage(Sprite sprite, bool flashImage)
    {
        if (stepImage == null)
        {
            return;
        }

        stepImage.enabled = sprite != null;
        if (sprite == null)
        {
            return;
        }

        if (flashImage)
        {
            imageFlashCoroutine = StartCoroutine(FlashStepImage(sprite));
        }
        else
        {
            stepImage.sprite = sprite;
        }
    }

    private void SetGlowForStep(Step step)
    {
        rodGlow?.SetGlow(step == Step.ChooseWeapon && !fishingComplete);
        katanaGlow?.SetGlow(step == Step.ChooseWeapon && !katanaComplete);
        coolerGlow?.SetGlow(step == Step.StoreFish || step == Step.StartSlicing);
    }

    private void FinishTutorial()
    {
        StopPendingTransitions();
        SetGlowForStep(Step.Hidden);
        tutorialFinished = true;
        currentStep = Step.Hidden;
        stepComplete = true;
        textTransitionCoroutine = StartCoroutine(FadeOut());
    }

    private void StopPendingTransitions()
    {
        if (collectionBookLingerCoroutine != null)
        {
            StopCoroutine(collectionBookLingerCoroutine);
            collectionBookLingerCoroutine = null;
        }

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

    private void StopImageFlash()
    {
        if (imageFlashCoroutine == null)
        {
            return;
        }

        StopCoroutine(imageFlashCoroutine);
        imageFlashCoroutine = null;
    }

    private bool IsFishReeledCloseEnough()
    {
        if (bait == null || !bait.HasCaughtFishAttached || bait.HookMinigameActive)
        {
            return false;
        }

        return rodLogic == null ||
            Vector3.Distance(bait.transform.position, rodLogic.RodTipPosition) <= reelCompleteDistance;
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
        yield return Fade(0f, 1f);
    }

    private IEnumerator SetText(string title, string body)
    {
        yield return Fade(1f, 0f);
        titleText.text = title;
        bodyText.text = body;
        yield return Fade(0f, 1f);
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private IEnumerator FadeOut()
    {
        yield return Fade(1f, 0f);
        textTransitionCoroutine = null;
        DestroyTutorialCanvasRoot();
    }

    private void DestroyTutorialCanvasRoot()
    {
        if (activeTutorial == this)
        {
            activeTutorial = null;
        }

        GameObject rootObject = tutorialCanvasRoot != null
            ? tutorialCanvasRoot.gameObject
            : tutorialPanel;

        if (rootObject != null)
        {
            Destroy(rootObject);
        }
    }
}
