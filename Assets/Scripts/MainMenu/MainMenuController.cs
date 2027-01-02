using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    private enum State { Intro, Transition, Menu, Story, World }

    [Header("Screens")]
    public GameObject introScreen;
    public GameObject mainMenuScreen;
    public GameObject storyIntroPanel;

    [Header("Backgrounds")]
    public RectTransform introBackground;
    public RectTransform menuBackground;

    [Header("UI")]
    public CanvasGroup logoGroup;
    public RectTransform buttonPanel;
    public TextMeshProUGUI continueText;

    [Header("Flash")]
    public Image flashImage;

    [Header("Transition overlay - fullscreen black Image in Canvas")]
    public Image transitionOverlay;
    public float transitionDuration = 0.5f;

    [Header("Save Panels")]
    public GameObject loadGamePanel;   // existing save slot panel, isLoadOnlyMode = true
    public Button continueButton;      // picks most recent save automatically
    public Button loadGameButton;      // opens all slots
    public Button newGameButton;

    [Header("Scene")]
    public string gameScene = "overworldScene";

    private State state = State.Intro;
    private bool transitioning = false;

    static void Place(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void ConfigureScreens()
    {
        introBackground.gameObject.SetActive(false);
        menuBackground.gameObject.SetActive(false);
        foreach (var screen in new[] { introScreen, mainMenuScreen })
        {
            var background = screen.GetComponent<Image>();
            background.sprite = null;
            background.color = Color.black;
        }

        // Reuse a single logo; both screen roots fill the same canvas.
        var logo = (RectTransform)logoGroup.transform;
        logo.SetParent(introScreen.transform, false);
        logo.anchorMin = logo.anchorMax = new Vector2(.5f, .795f);
        logo.anchoredPosition = Vector2.zero;
        logoGroup.alpha = 1f;
        logoGroup.blocksRaycasts = false;

        Place(continueText.rectTransform, .05f, .11f, .95f, .25f);
        continueText.alignment = TextAlignmentOptions.Center;
        continueText.fontSizeMax = continueText.fontSize;
        continueText.enableAutoSizing = true;

        // Use the existing TMP children instead of independently scaled lettering sprites.
        Place((RectTransform)buttonPanel.parent, 0, 0, 1, 1);
        Place(buttonPanel, .38f, .075f, .62f, .61f);
        var layout = buttonPanel.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = true;
        layout.spacing = 0;
        foreach (RectTransform button in buttonPanel)
        {
            var element = button.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 0;
            element.flexibleHeight = 1;
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            label.text = button.name switch
            {
                "NewGameButton" => "New Game",
                "ContinueButton" => "Continue",
                "LoadSaveButton" => "Load Save",
                "ExitGameButton" => "Exit Game",
                _ => label.text
            };
            label.font = continueText.font;
            label.enableAutoSizing = false;
            label.fontSize = 46f;
            label.fontStyle = FontStyles.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.margin = Vector4.zero;
            label.color = Color.white;
            label.raycastTarget = false;
            button.localScale = label.transform.localScale = Vector3.one;
            Place(label.rectTransform, 0, 0, 1, 1);
            // The transparent Image keeps the hit area. Button tint now targets the text.
            button.GetComponent<Image>().color = Color.clear;
            button.GetComponent<Button>().targetGraphic = label;
        }
        Place(flashImage.rectTransform, 0, 0, 1, 1);
    }

    void Start()
    {
        ConfigureScreens();
        introScreen.SetActive(true);
        mainMenuScreen.SetActive(false);
        storyIntroPanel.SetActive(false);
        SetFlash(0f);
        StartCoroutine(PulseText());

        if (loadGamePanel != null)
            loadGamePanel.SetActive(false);

        if (transitionOverlay != null)
        {
            transitionOverlay.color = new Color(0, 0, 0, 0);
            transitionOverlay.gameObject.SetActive(false);
        }

        // Disable Continue if no saves exist
        bool hasSave = HasAnySave();
        if (continueButton != null) continueButton.interactable = hasSave;
        if (loadGameButton != null) loadGameButton.interactable = hasSave;
    }

    bool HasAnySave()
    {
        if (SaveManager.Instance == null) return false;
        if (SaveManager.Instance.SlotExists(SaveManager.AutoSaveSlot)) return true;
        for (int i = 0; i < SaveManager.MaxSlots; i++)
            if (SaveManager.Instance.SlotExists(i)) return true;
        return false;
    }

    void Update()
    {
        if (transitioning) return;

        if (state == State.Intro && Input.anyKeyDown)
        {
            StartCoroutine(Transition(State.Menu));
        }
        else if (state == State.Story)
        {
            if (Input.GetKeyDown(KeyCode.E) ||
                Input.GetMouseButtonDown(0))
            {
                StartGameAfterStory();
            }
        }
    }

    // ── BUTTONS ──────────────────────────────────────────────────────────────

    public void StartGame()
    {
        if (transitioning || state != State.Menu)
            return;

        StartCoroutine(Transition(State.Story));
    }

    public void StartGameAfterStory()
    {
        if (transitioning || state != State.Story) return;
        StartCoroutine(Transition(State.World, PrepareNewGame));
    }

    void PrepareNewGame()
    {
        Debug.Log("[MAINMENU] New Game");
        SaveManager.ForceResetLoadingState();
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.currentSlot = -2;
            SaveManager.Instance.sessionPlaytime = 0f;
        }

        if (PartyManager.Instance != null)
            PartyManager.Instance.ResetForNewGame();

        if (EncounterManager.CurrentEnemies != null)
            EncounterManager.CurrentEnemies.Clear();
        EncounterManager.ActiveCutscene = null;
        EncounterManager.ActiveRecruitCutscene = null;
        EncounterManager.IsResonanceBattle = false;
        EncounterManager.IsForcedLossBattle = false;
        EncounterManager.IsRecruitBattle = false;
        EncounterManager.PendingRecruitCompletion = false;
        EncounterManager.PendingRecruitMemberName = "";
        EncounterManager.PlayerReturnPosition = Vector3.zero;
        ResonanceCutsceneManager.WaitingForResonanceBattleReturn = false;
        ResonanceCutsceneManager.WaitingForDuelReturn = false;
        PlayerMovement2D.ForceFrozen = false;

        PlayerPrefs.DeleteAll();
        TrackedPlayerPrefsKeys.ResetMasterList();
        PlayerPrefs.SetInt("session_initialized_flag", 1);
        PlayerPrefs.Save();

        GearMenuPanel.ResetInitialized();

        Debug.Log("[MAINMENU] All state cleared, loading game scene");
    }

    // Continue: automatically loads the most recent save
    public void ContinueMostRecent()
    {
        if (transitioning || state != State.Menu) return;
        int slot = FindMostRecentSlot();
        if (slot == int.MinValue)
        {
            Debug.LogWarning("[MAINMENU] Continue pressed but no save found");
            return;
        }

        Debug.Log($"[MAINMENU] Continue - loading most recent slot: {slot}");
        StartCoroutine(TransitionThenAction(() =>
        {
            SaveManager.Instance.LoadFromSlot(slot);
        }));
    }

    // Load Game: opens the slot selection panel
    public void OpenLoadGamePanel()
    {
        if (transitioning || state != State.Menu) return;
        if (loadGamePanel != null)
            loadGamePanel.SetActive(true);
    }

    public void CloseLoadGamePanel()
    {
        if (loadGamePanel != null)
            loadGamePanel.SetActive(false);
    }

    // Called by SaveMenuPanel when player picks a slot in load-only mode
    // (wire this up on the SaveMenuPanel itself to call LoadWithTransition)
    public void LoadSlotWithTransition(int slot)
    {
        if (transitioning || state != State.Menu) return;
        StartCoroutine(TransitionThenAction(() =>
        {
            SaveManager.Instance.LoadFromSlot(slot);
        }));
    }

    int FindMostRecentSlot()
    {
        int bestSlot = int.MinValue;
        System.DateTime bestTime = System.DateTime.MinValue;

        for (int i = SaveManager.AutoSaveSlot; i < SaveManager.MaxSlots; i++)
        {
            var preview = SaveManager.Instance.LoadSlotPreview(i);
            if (preview == null || preview.isEmpty) continue;
            if (System.DateTime.TryParse(preview.dateTime, out var parsed))
                if (parsed > bestTime) { bestTime = parsed; bestSlot = i; }
        }
        return bestSlot;
    }

    public void QuitGame()
    {
        if (transitioning || state != State.Menu) return;
        Application.Quit();
    }

    // ── TRANSITION ────────────────────────────────────────────────────────────

    IEnumerator TransitionThenAction(System.Action action)
    {
        transitioning = true;
        if (transitionOverlay != null)
        {
            transitionOverlay.gameObject.SetActive(true);
            float t = 0f;
            while (t < transitionDuration)
            {
                t += Time.deltaTime;
                transitionOverlay.color = new Color(0, 0, 0, Mathf.Clamp01(t / transitionDuration));
                yield return null;
            }
            transitionOverlay.color = Color.black;
        }
        else yield return new WaitForSeconds(0.1f);

        action?.Invoke();
        transitioning = false;
    }

    // ── CINEMATIC INTRO ───────────────────────────────────────────────────────

    IEnumerator FlashRamp(bool rising)
    {
        float duration = rising ? 1.1f : 1f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float s = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            SetFlash(rising ? Mathf.Pow(s, 2.5f) : 1f - s * s);
            yield return null;
        }
        SetFlash(rising ? 1f : 0f);
    }

    IEnumerator Transition(State destination, System.Action atPeak = null)
    {
        transitioning = true;
        state = State.Transition;
        flashImage.transform.SetAsLastSibling();
        flashImage.raycastTarget = true;
        yield return FlashRamp(true);

        GameObject carrier = null;
        if (destination == State.Menu)
        {
            logoGroup.transform.SetParent(mainMenuScreen.transform, false);
            introScreen.SetActive(false);
            mainMenuScreen.SetActive(true);
        }
        else if (destination == State.Story)
        {
            mainMenuScreen.SetActive(false);
            storyIntroPanel.SetActive(true);
        }
        else
        {
            // Only the flash and its coroutine survive the scene load.
            carrier = new GameObject("Main Menu Flash", typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = carrier.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            transform.SetParent(carrier.transform, false);
            flashImage.transform.SetParent(carrier.transform, false);
            DontDestroyOnLoad(carrier);
            atPeak?.Invoke();
        }

        yield return new WaitForSecondsRealtime(.3f);
        if (destination == State.World)
            yield return SceneManager.LoadSceneAsync(gameScene);

        yield return FlashRamp(false);
        if (carrier != null)
        {
            Destroy(carrier);
            yield break;
        }

        flashImage.raycastTarget = false;
        state = destination;
        transitioning = false;
    }

    IEnumerator PulseText()
    {
        while (state == State.Intro)
        {
            float a = Mathf.PingPong(Time.time * 1.1f, 1f);
            Color c = continueText.color;
            c.a = a;
            continueText.color = c;
            yield return null;
        }
    }

    void SetFlash(float a)
    {
        if (flashImage == null) return;
        Color c = flashImage.color;
        c.a = a;
        flashImage.color = c;
    }

    public void OpenContinueMenu() => OpenLoadGamePanel();
    public void CloseContinueMenu() => CloseLoadGamePanel();
}
