using UnityEngine;
using UnityEngine.UI;
using System;
using System.IO;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Modern Highway Driving & Overtake HUD + AAA Main Menu System.
/// Coordinates Main Menu Lobby (Profile, Map Selector, Play Button),
/// Speedometer, Gear Display, RPM, Overtake Counter, Combo Multiplier,
/// Floating Reward Pop-up, On-screen Pedals, Pause Menu, and Interactive Modals.
/// </summary>
public class HighwayUIManager : MonoBehaviour
{
    [Header("References")]
    public CarController carController;
    public CarVisuals carVisuals;
    public CarCameraController cameraController;
    public HighwayOvertakeDetector overtakeDetector;
    public HighwayTrafficManager trafficManager;
    public HighwayManager highwayManager;

    [Header("Main Panels")]
    public GameObject mainMenuPanel;
    public GameObject gameplayHUDPanel;
    public GameObject pausePanel;

    [Header("Countdown Sequence")]
    public GameObject countdownPanel;
    public Text countdownText;
    public Text countdownSubText;
    public CanvasGroup countdownCanvasGroup;

    [Header("Interactive Modal System")]
    public GameObject menuModalPanel;
    public Text modalTitleText;
    public Image modalIconImage;
    public Text modalBodyText;
    public GameObject modalCustomContainer;
    public Button modalCloseBtn;
    public Button modalActionBtn;
    public Text modalActionBtnText;
    public CanvasGroup modalCanvasGroup;

    [Header("Lobby Profile Card")]
    public Image lobbyAvatarImage;
    public Text lobbyNameText;
    public Text lobbyLevelText;

    [Header("Profile Dialog System")]
    public GameObject profileDialogPanel;
    public Image profileAvatarPreview;
    public InputField profileNameInput;
    public Button profileUploadPhotoBtn;
    public InputField profileFilePathInput;
    public Button profileLoadPathBtn;
    public Button profileSaveBtn;
    public Button profileCancelBtn;
    public Button profileCloseBtn;
    public Text profileStatusText;
    public Button[] presetAvatarButtons;

    [Header("Preset Avatars")]
    public Sprite[] presetAvatars;
    public string[] presetAvatarNames;

    // Runtime Profile State
    public string currentRacerName = "RacerSrihari";
    private Sprite currentAvatarSprite;
    private Texture2D pendingAvatarTexture;
    private bool isProfileDialogOpen = false;

    [Header("Main Menu UI - Top Bar")]
    public Button profileBtn;
    public Button coinsBtn;
    public Button gemsBtn;
    public Button mailBtn;
    public Button settingsBtn;

    [Header("Main Menu UI - Right Side Menu")]
    public Button eventsBtn;
    public Button garageBtn;
    public Button customizationBtn;
    public Button storeBtn;

    [Header("Main Menu UI - Bottom Bar")]
    public Button carsBtn;
    public Button upgradesBtn;
    public Button missionsBtn;
    public Button leaderboardBtn;

    [Header("Main Menu UI - Location Selector")]
    public Button mapHighwayBtn;
    public Button mapAlpineBtn;
    public Button mapDesertBtn;
    public Button mapCityBtn;
    public Button mapGhatBtn;
    public Button mapMountainBtn;
    public Text selectedMapTitleText;
    public Text selectedMapBadgeText;
    public string selectedLocation = "Speed Highway";

    [Header("Main Menu UI - Play Button")]
    public Button playButton;

    [Header("Toast Notification")]
    public GameObject toastPanel;
    public Text toastText;
    public CanvasGroup toastCanvasGroup;

    [Header("Speedometer & Dash")]
    public Text speedText;
    public Text gearText;
    public Text rpmText;
    public Image speedGaugeBar;

    [Header("Overtake & Score Stats")]
    public Text overtakeCountText;
    public Text scoreText;
    public Text cashText;
    public Text comboText;

    [Header("Overtake Pop-up Notification")]
    public Text popupText;
    public CanvasGroup popupCanvasGroup;

    [Header("HUD Buttons")]
    public Button topExitButton;
    public Button lightsButton;
    public Button camButton;
    public Button pauseButton;
    public Button restartButton;

    [Header("Pause Panel Buttons")]
    public Button resumeButton;
    public Button pauseRestartButton;
    public Button pauseMainMenuButton;
    public Button pauseExitButton;

    [Header("Touch Pedals")]
    public GameObject steerLeftPedal;
    public GameObject steerRightPedal;
    public GameObject gasPedal;
    public GameObject reversePedal;
    public GameObject brakePedal;
    public GameObject driftPedal;

    // Runtime state
    public bool IsGameplayRunning { get; private set; } = false;
    private float popupTimer = 0f;
    private float toastTimer = 0f;
    private bool isPaused = false;
    private bool isModalOpen = false;
    private Coroutine countdownCoroutine;

    // Virtual Inputs
    private float virtualMove = 0f;
    private float virtualSteer = 0f;
    private bool virtualHandbrake = false;

    // Player Stats
    public int playerCoins = 15000;
    public int playerGems = 320;
    public int playerLevel = 28;

    void Awake()
    {
        CleanupLegacyCanvases();
        FindReferencesIfNull();
        CreateCountdownUIIfNull();
    }

    void Start()
    {
        CleanupLegacyCanvases();
        FindReferencesIfNull();
        CreateCountdownUIIfNull();
        WireButtonEvents();

        // Initialize UI panels: Show Main Menu first!
        ShowMainMenu();
        LoadPersistentProfile();

        // Restore selected map
        string savedMap = PlayerPrefs.GetString("SelectedMap", "Speed Highway");
        OnMapSelected(savedMap, true);

        if (popupCanvasGroup != null) popupCanvasGroup.alpha = 0f;
        if (toastCanvasGroup != null) toastCanvasGroup.alpha = 0f;
        if (menuModalPanel != null) menuModalPanel.SetActive(false);
        if (profileDialogPanel != null) profileDialogPanel.SetActive(false);
    }

    private void CleanupLegacyCanvases()
    {
        var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in allCanvases)
        {
            if (c.gameObject != this.gameObject && (c.name == "UI_Canvas" || c.name == "Canvas"))
            {
                c.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject);
            }
        }
    }

    public void ShowMainMenu()
    {
        FindReferencesIfNull();
        IsGameplayRunning = false;
        Time.timeScale = 1f;

        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;
        }
        if (countdownPanel != null) countdownPanel.SetActive(false);

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (gameplayHUDPanel != null) gameplayHUDPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (menuModalPanel != null) menuModalPanel.SetActive(false);

        CleanupLegacyCanvases();

        // Immobilize car and disable driving controls while in Main Menu!
        if (carController != null)
        {
            carController.isGameplayActive = false;
            carController.enabled = false;
            carController.transform.position = new Vector3(-1.9f, 0.15f, 0f);
            carController.transform.rotation = Quaternion.identity;
            var rb = carController.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }
        }

        if (trafficManager != null)
        {
            trafficManager.isTrafficActive = false;
            trafficManager.ResetTrafficStream();
        }
        if (overtakeDetector != null)
        {
            overtakeDetector.enabled = false;
        }

        // Ensure default location selection
        UpdateMapSelectionVisuals("Coastal Highway");
    }

    public void StartHighwayGame()
    {
        StartHighwayGame(false);
    }

    public void StartHighwayGame(bool skipCountdown)
    {
        FindReferencesIfNull();
        Time.timeScale = 1f;

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (gameplayHUDPanel != null) gameplayHUDPanel.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (menuModalPanel != null) menuModalPanel.SetActive(false);

        CleanupLegacyCanvases();

        // Reposition Player in Lane 1 facing forward
        if (carController != null)
        {
            var rb = carController.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            carController.transform.position = new Vector3(-1.9f, 0.15f, 0f);
            carController.transform.rotation = Quaternion.identity;
            carController.isGameplayActive = false; // Locked during countdown!
            carController.enabled = true;
        }

        if (trafficManager != null)
        {
            trafficManager.isTrafficActive = false; // Locked during countdown!
            trafficManager.ResetTrafficStream();
        }

        if (skipCountdown)
        {
            ActivateGameplay();
        }
        else
        {
            if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
            countdownCoroutine = StartCoroutine(RunCountdownSequence());
        }
    }

    public void ActivateGameplay()
    {
        IsGameplayRunning = true;

        if (carController != null)
        {
            var rb = carController.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.forward * 14f; // Initial surge forward!
                rb.angularVelocity = Vector3.zero;
            }
            carController.isGameplayActive = true;
            carController.enabled = true;
        }

        if (trafficManager != null)
        {
            trafficManager.isTrafficActive = true;
            trafficManager.enabled = true;
        }

        if (overtakeDetector != null)
        {
            overtakeDetector.enabled = true;
            overtakeDetector.ResetScore();
            overtakeDetector.OnOvertakeEvent -= HandleOvertake;
            overtakeDetector.OnOvertakeEvent += HandleOvertake;
        }

        ShowToast($"🏁 RACE STARTED on {selectedLocation}! Overtake traffic for bonus cash!", 3.0f);
    }

    private System.Collections.IEnumerator RunCountdownSequence()
    {
        CreateCountdownUIIfNull();
        if (countdownPanel != null) countdownPanel.SetActive(true);
        if (countdownCanvasGroup != null) countdownCanvasGroup.alpha = 1f;

        string[] counts = new string[] { "3", "2", "1" };
        string[] subTitles = new string[] { "REV ENGINE!", "GET READY!", "HOLD ON!" };
        Color[] colors = new Color[] {
            new Color(1f, 0.28f, 0.22f),   // Crimson / Red for 3
            new Color(1f, 0.82f, 0.12f),   // Amber / Gold for 2
            new Color(0.20f, 0.95f, 0.45f)  // Electric Green for 1
        };

        for (int i = 0; i < 3; i++)
        {
            if (countdownText != null)
            {
                countdownText.text = counts[i];
                countdownText.color = colors[i];
                countdownText.fontSize = 115;
            }
            if (countdownSubText != null)
            {
                countdownSubText.text = subTitles[i];
                countdownSubText.color = new Color(colors[i].r, colors[i].g, colors[i].b, 0.92f);
            }

            ProceduralUISound.Instance.PlayCountdownBeep(3 - i);

            // Punch scale from 1.55x down to 1.0x with smooth ease
            float elapsed = 0f;
            float stepDuration = 0.95f;
            while (elapsed < stepDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / stepDuration);
                float scale = Mathf.Lerp(1.55f, 1.0f, Mathf.Sin(t * Mathf.PI * 0.5f));
                if (countdownText != null) countdownText.transform.localScale = Vector3.one * scale;
                yield return null;
            }
        }

        // 4. "GO!"
        if (countdownText != null)
        {
            countdownText.text = "GO!";
            countdownText.color = new Color(0.12f, 1f, 0.45f);
            countdownText.fontSize = 130;
        }
        if (countdownSubText != null)
        {
            countdownSubText.text = "FULL THROTTLE!";
            countdownSubText.color = new Color(0.35f, 1f, 0.65f, 0.95f);
        }

        ProceduralUISound.Instance.PlayCountdownGo();
        ProceduralUISound.Instance.PlayStartRace();

        // Release player car and launch gameplay!
        ActivateGameplay();

        // Animated zoom & fade out of "GO!" over 0.85s
        float goElapsed = 0f;
        float goDuration = 0.85f;
        while (goElapsed < goDuration)
        {
            goElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(goElapsed / goDuration);
            float scale = Mathf.Lerp(1.0f, 1.40f, t);
            if (countdownText != null) countdownText.transform.localScale = Vector3.one * scale;
            if (countdownCanvasGroup != null) countdownCanvasGroup.alpha = 1f - (t * t);
            yield return null;
        }

        if (countdownPanel != null) countdownPanel.SetActive(false);
        if (countdownCanvasGroup != null) countdownCanvasGroup.alpha = 0f;
        countdownCoroutine = null;
    }

    private void CreateCountdownUIIfNull()
    {
        if (countdownPanel != null && countdownText != null) return;

        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null) parentCanvas = GetComponent<Canvas>();
        GameObject canvasGo = parentCanvas != null ? parentCanvas.gameObject : this.gameObject;

        Transform existing = canvasGo.transform.Find("CountdownPanel");
        if (existing != null)
        {
            countdownPanel = existing.gameObject;
            countdownText = existing.Find("CountdownText")?.GetComponent<Text>();
            countdownSubText = existing.Find("CountdownSubText")?.GetComponent<Text>();
            countdownCanvasGroup = existing.GetComponent<CanvasGroup>();
            return;
        }

        GameObject cdGo = new GameObject("CountdownPanel");
        cdGo.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = cdGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 30f);
        rt.sizeDelta = new Vector2(500f, 300f);

        countdownCanvasGroup = cdGo.AddComponent<CanvasGroup>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Countdown Text
        GameObject txtGo = new GameObject("CountdownText");
        txtGo.transform.SetParent(cdGo.transform, false);
        RectTransform tRt = txtGo.AddComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0.5f, 0.6f);
        tRt.anchorMax = new Vector2(0.5f, 0.6f);
        tRt.pivot = new Vector2(0.5f, 0.5f);
        tRt.anchoredPosition = Vector2.zero;
        tRt.sizeDelta = new Vector2(450f, 160f);

        countdownText = txtGo.AddComponent<Text>();
        countdownText.font = font;
        countdownText.fontSize = 115;
        countdownText.fontStyle = FontStyle.Bold;
        countdownText.alignment = TextAnchor.MiddleCenter;
        countdownText.text = "3";
        countdownText.color = new Color(1f, 0.3f, 0.2f);

        var outline = txtGo.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        outline.effectDistance = new Vector2(5f, -5f);

        // SubText
        GameObject subGo = new GameObject("CountdownSubText");
        subGo.transform.SetParent(cdGo.transform, false);
        RectTransform sRt = subGo.AddComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.5f, 0.18f);
        sRt.anchorMax = new Vector2(0.5f, 0.18f);
        sRt.pivot = new Vector2(0.5f, 0.5f);
        sRt.anchoredPosition = Vector2.zero;
        sRt.sizeDelta = new Vector2(400f, 45f);

        countdownSubText = subGo.AddComponent<Text>();
        countdownSubText.font = font;
        countdownSubText.fontSize = 28;
        countdownSubText.fontStyle = FontStyle.Bold;
        countdownSubText.alignment = TextAnchor.MiddleCenter;
        countdownSubText.text = "GET READY!";
        countdownSubText.color = new Color(1f, 0.85f, 0.2f);

        var sOutline = subGo.AddComponent<Outline>();
        sOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sOutline.effectDistance = new Vector2(2f, -2f);

        countdownPanel = cdGo;
        countdownPanel.SetActive(false);
    }

    private void HandleOvertake(string msg, int cash, int combo)
    {
        ShowOvertakePopup(msg, cash, combo);
        ProceduralUISound.Instance.PlayClick();
    }

    private void WireButtonEvents()
    {
        // 1. Play Button
        if (playButton != null)
        {
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(StartHighwayGame);
        }

        // 2. Top Bar
        if (profileBtn != null) { profileBtn.onClick.RemoveAllListeners(); profileBtn.onClick.AddListener(OnProfileClicked); }
        if (coinsBtn != null) { coinsBtn.onClick.RemoveAllListeners(); coinsBtn.onClick.AddListener(OnCoinsClicked); }
        if (gemsBtn != null) { gemsBtn.onClick.RemoveAllListeners(); gemsBtn.onClick.AddListener(OnGemsClicked); }
        if (mailBtn != null) { mailBtn.onClick.RemoveAllListeners(); mailBtn.onClick.AddListener(OnMailClicked); }
        if (settingsBtn != null) { settingsBtn.onClick.RemoveAllListeners(); settingsBtn.onClick.AddListener(OnSettingsClicked); }

        // 3. Right Menu
        if (eventsBtn != null) { eventsBtn.onClick.RemoveAllListeners(); eventsBtn.onClick.AddListener(OnEventsClicked); }
        if (garageBtn != null) { garageBtn.onClick.RemoveAllListeners(); garageBtn.onClick.AddListener(OnGarageClicked); }
        if (customizationBtn != null) { customizationBtn.onClick.RemoveAllListeners(); customizationBtn.onClick.AddListener(OnCustomizationClicked); }
        if (storeBtn != null) { storeBtn.onClick.RemoveAllListeners(); storeBtn.onClick.AddListener(OnStoreClicked); }

        // 4. Bottom Menu
        if (carsBtn != null) { carsBtn.onClick.RemoveAllListeners(); carsBtn.onClick.AddListener(OnCarsClicked); }
        if (upgradesBtn != null) { upgradesBtn.onClick.RemoveAllListeners(); upgradesBtn.onClick.AddListener(OnUpgradesClicked); }
        if (missionsBtn != null) { missionsBtn.onClick.RemoveAllListeners(); missionsBtn.onClick.AddListener(OnMissionsClicked); }
        if (leaderboardBtn != null) { leaderboardBtn.onClick.RemoveAllListeners(); leaderboardBtn.onClick.AddListener(OnLeaderboardClicked); }

        // 5. Locations
        WireMapButtons();

        // 6. HUD Controls
        if (topExitButton != null) { topExitButton.onClick.RemoveAllListeners(); topExitButton.onClick.AddListener(OnExitGameClicked); }
        if (lightsButton != null) { lightsButton.onClick.RemoveAllListeners(); lightsButton.onClick.AddListener(OnLightsButtonClicked); }
        if (camButton != null) { camButton.onClick.RemoveAllListeners(); camButton.onClick.AddListener(OnCamButtonClicked); }
        if (pauseButton != null) { pauseButton.onClick.RemoveAllListeners(); pauseButton.onClick.AddListener(TogglePause); }
        if (restartButton != null) { restartButton.onClick.RemoveAllListeners(); restartButton.onClick.AddListener(OnRestartClicked); }

        // 7. Pause Panel
        if (resumeButton != null) { resumeButton.onClick.RemoveAllListeners(); resumeButton.onClick.AddListener(OnResumeClicked); }
        if (pauseRestartButton != null) { pauseRestartButton.onClick.RemoveAllListeners(); pauseRestartButton.onClick.AddListener(OnRestartClicked); }
        if (pauseMainMenuButton != null) { pauseMainMenuButton.onClick.RemoveAllListeners(); pauseMainMenuButton.onClick.AddListener(ShowMainMenu); }
        if (pauseExitButton != null) { pauseExitButton.onClick.RemoveAllListeners(); pauseExitButton.onClick.AddListener(OnExitGameClicked); }

        // 8. Modal Panel Close
        if (modalCloseBtn != null) { modalCloseBtn.onClick.RemoveAllListeners(); modalCloseBtn.onClick.AddListener(CloseModal); }

        // 9. Touch Pedals
        WirePedal(steerLeftPedal, OnSteerLeftDown, OnSteerLeftUp);
        WirePedal(steerRightPedal, OnSteerRightDown, OnSteerRightUp);
        WirePedal(gasPedal, OnGasDown, OnGasUp);
        WirePedal(reversePedal, OnReverseDown, OnReverseUp);
        WirePedal(brakePedal, OnBrakePedalDown, OnBrakePedalUp);
        WirePedal(driftPedal, OnDriftDown, OnDriftUp);

        // 10. Profile Dialog Buttons
        if (profileUploadPhotoBtn != null) { profileUploadPhotoBtn.onClick.RemoveAllListeners(); profileUploadPhotoBtn.onClick.AddListener(OnUploadPhotoClicked); }
        if (profileLoadPathBtn != null) { profileLoadPathBtn.onClick.RemoveAllListeners(); profileLoadPathBtn.onClick.AddListener(OnLoadFilePathClicked); }
        if (profileSaveBtn != null) { profileSaveBtn.onClick.RemoveAllListeners(); profileSaveBtn.onClick.AddListener(OnSaveProfileClicked); }
        if (profileCancelBtn != null) { profileCancelBtn.onClick.RemoveAllListeners(); profileCancelBtn.onClick.AddListener(CloseProfileDialog); }
        if (profileCloseBtn != null) { profileCloseBtn.onClick.RemoveAllListeners(); profileCloseBtn.onClick.AddListener(CloseProfileDialog); }

        if (presetAvatarButtons != null)
        {
            for (int i = 0; i < presetAvatarButtons.Length; i++)
            {
                int index = i;
                if (presetAvatarButtons[i] != null)
                {
                    presetAvatarButtons[i].onClick.RemoveAllListeners();
                    presetAvatarButtons[i].onClick.AddListener(() => OnSelectPresetAvatar(index));
                }
            }
        }
    }

    private void WireMapButtons()
    {
        if (mapHighwayBtn != null)
        {
            mapHighwayBtn.onClick.RemoveAllListeners();
            mapHighwayBtn.onClick.AddListener(() => OnMapSelected("Speed Highway", true));
        }
        if (mapCityBtn != null)
        {
            mapCityBtn.onClick.RemoveAllListeners();
            mapCityBtn.onClick.AddListener(() => OnMapSelected("City Street", true));
        }
        if (mapGhatBtn != null)
        {
            mapGhatBtn.onClick.RemoveAllListeners();
            mapGhatBtn.onClick.AddListener(() => OnMapSelected("Ghat Road", true));
        }
        else if (mapDesertBtn != null)
        {
            mapDesertBtn.onClick.RemoveAllListeners();
            mapDesertBtn.onClick.AddListener(() => OnMapSelected("Ghat Road", true));
        }
        if (mapMountainBtn != null)
        {
            mapMountainBtn.onClick.RemoveAllListeners();
            mapMountainBtn.onClick.AddListener(() => OnMapSelected("Mountain Road", true));
        }
        else if (mapAlpineBtn != null)
        {
            mapAlpineBtn.onClick.RemoveAllListeners();
            mapAlpineBtn.onClick.AddListener(() => OnMapSelected("Mountain Road", true));
        }
    }

    #region Interactive Modal System (Real Dialogs on Button Click!)
    public void OpenModal(string title, Sprite icon, string bodyText, string actionBtnText = "OK", System.Action onAction = null)
    {
        if (menuModalPanel == null) return;

        ProceduralUISound.Instance.PlayModalOpen();
        isModalOpen = true;
        menuModalPanel.SetActive(true);

        if (modalTitleText != null) modalTitleText.text = title;
        if (modalIconImage != null)
        {
            modalIconImage.gameObject.SetActive(icon != null);
            modalIconImage.sprite = icon;
        }
        if (modalBodyText != null) modalBodyText.text = bodyText;

        // Clear custom container
        if (modalCustomContainer != null)
        {
            for (int i = modalCustomContainer.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(modalCustomContainer.transform.GetChild(i).gameObject);
            }
        }

        if (modalActionBtn != null)
        {
            modalActionBtn.onClick.RemoveAllListeners();
            if (onAction != null)
            {
                modalActionBtn.onClick.AddListener(() => { onAction(); CloseModal(); });
            }
            else
            {
                modalActionBtn.onClick.AddListener(CloseModal);
            }
        }

        if (modalActionBtnText != null) modalActionBtnText.text = actionBtnText;

        // Animate modal pop
        menuModalPanel.transform.localScale = Vector3.one * 0.85f;
    }

    public void CloseModal()
    {
        ProceduralUISound.Instance.PlayClick();
        isModalOpen = false;
        if (menuModalPanel != null) menuModalPanel.SetActive(false);
    }
    #endregion

    #region Custom Main Menu Hooks (Rich Click Feedback & Real Functionality!)
    #region Profile & Customization System
    public void LoadPersistentProfile()
    {
        currentRacerName = PlayerPrefs.GetString("Profile_RacerName", "RacerSrihari");
        if (lobbyNameText != null) lobbyNameText.text = currentRacerName;

        string avatarPath = Path.Combine(Application.persistentDataPath, "profile_avatar.png");
        if (File.Exists(avatarPath))
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(avatarPath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                    currentAvatarSprite = sp;
                    if (lobbyAvatarImage != null) lobbyAvatarImage.sprite = sp;
                    if (profileAvatarPreview != null) profileAvatarPreview.sprite = sp;
                    Debug.Log("<color=cyan>[Profile]</color> Loaded local avatar from: " + avatarPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Profile] Could not load saved avatar: " + ex.Message);
            }
        }
        else
        {
            if (lobbyAvatarImage != null && lobbyAvatarImage.sprite != null)
            {
                currentAvatarSprite = lobbyAvatarImage.sprite;
            }
        }
    }

    public void OnProfileClicked()
    {
        ProceduralUISound.Instance.PlayClick();
        OpenProfileDialog();
    }

    public void OpenProfileDialog()
    {
        if (profileDialogPanel != null)
        {
            profileDialogPanel.SetActive(true);
            isProfileDialogOpen = true;

            if (profileNameInput != null)
            {
                profileNameInput.text = currentRacerName;
            }

            if (profileAvatarPreview != null && currentAvatarSprite != null)
            {
                profileAvatarPreview.sprite = currentAvatarSprite;
            }

            pendingAvatarTexture = null;

            if (profileStatusText != null)
            {
                profileStatusText.text = $"Racer: <color=#FFE040>{currentRacerName}</color> • Upload or change photo & click SAVE.";
            }

            profileDialogPanel.transform.localScale = Vector3.one * 0.88f;
        }
    }

    public void CloseProfileDialog()
    {
        ProceduralUISound.Instance.PlayClick();
        isProfileDialogOpen = false;
        pendingAvatarTexture = null;
        if (profileDialogPanel != null)
        {
            profileDialogPanel.SetActive(false);
        }
    }

    public void OnUploadPhotoClicked()
    {
        ProceduralUISound.Instance.PlayClick();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        string path = WinFileDialog.OpenFile("Select Racer Profile Photo");
        if (!string.IsNullOrEmpty(path))
        {
            Texture2D tex = LoadTextureFromFile(path);
            if (tex != null)
            {
                pendingAvatarTexture = tex;
                Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                if (profileAvatarPreview != null) profileAvatarPreview.sprite = sp;
                if (profileStatusText != null)
                {
                    profileStatusText.text = $"Loaded: {Path.GetFileName(path)}! Click <color=#FFE040>SAVE CHANGES</color> to apply.";
                }
                ShowToast($"Photo Loaded: {Path.GetFileName(path)}");
                return;
            }
            else
            {
                ShowToast("⚠️ Could not load image file.");
            }
        }
#else
        ShowToast("Enter image file path below or choose photo!");
#endif
    }

    public void OnLoadFilePathClicked()
    {
        ProceduralUISound.Instance.PlayClick();
        if (profileFilePathInput == null || string.IsNullOrEmpty(profileFilePathInput.text))
        {
            ShowToast("Please enter a valid file path first.");
            return;
        }

        string path = profileFilePathInput.text.Trim().Trim('\"', '\'');
        if (!File.Exists(path))
        {
            ShowToast("⚠️ File not found at path: " + path);
            if (profileStatusText != null) profileStatusText.text = "<color=#FF5555>Error: File not found at path.</color>";
            return;
        }

        Texture2D tex = LoadTextureFromFile(path);
        if (tex != null)
        {
            pendingAvatarTexture = tex;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            if (profileAvatarPreview != null) profileAvatarPreview.sprite = sp;
            if (profileStatusText != null)
            {
                profileStatusText.text = $"Loaded: {Path.GetFileName(path)}! Click <color=#FFE040>SAVE CHANGES</color> to apply.";
            }
            ShowToast($"Photo Loaded: {Path.GetFileName(path)}");
        }
        else
        {
            ShowToast("⚠️ Unable to parse image file (must be PNG/JPG).");
        }
    }

    public void OnSelectPresetAvatar(int index)
    {
        ProceduralUISound.Instance.PlayClick();
        if (presetAvatars != null && index >= 0 && index < presetAvatars.Length && presetAvatars[index] != null)
        {
            Sprite sp = presetAvatars[index];
            pendingAvatarTexture = sp.texture;
            if (profileAvatarPreview != null) profileAvatarPreview.sprite = sp;
            string aName = (presetAvatarNames != null && index < presetAvatarNames.Length) ? presetAvatarNames[index] : $"Avatar #{index + 1}";
            if (profileStatusText != null)
            {
                profileStatusText.text = $"Selected: <color=#55FFFF>{aName}</color>! Click <color=#FFE040>SAVE CHANGES</color> to apply.";
            }
            ShowToast($"Selected: {aName}");
        }
    }

    public void SetPendingAvatarTexture(Texture2D tex)
    {
        pendingAvatarTexture = tex;
        if (tex != null)
        {
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            if (profileAvatarPreview != null) profileAvatarPreview.sprite = sp;
        }
    }

    public void OnSaveProfileClicked()
    {
        string newName = profileNameInput != null ? profileNameInput.text.Trim() : currentRacerName;
        if (string.IsNullOrEmpty(newName))
        {
            newName = "RacerSrihari";
        }

        // 1. Update Racer Name
        currentRacerName = newName;
        PlayerPrefs.SetString("Profile_RacerName", currentRacerName);
        if (lobbyNameText != null)
        {
            lobbyNameText.text = currentRacerName;
        }

        // 2. Update Avatar Photo & Delete Old Avatar
        string avatarPath = Path.Combine(Application.persistentDataPath, "profile_avatar.png");
        if (pendingAvatarTexture != null)
        {
            try
            {
                // Delete old photo file if it exists
                if (File.Exists(avatarPath))
                {
                    File.Delete(avatarPath);
                    Debug.Log("<color=yellow>[Profile]</color> Deleted old avatar file: " + avatarPath);
                }

                // Make readable copy and encode to PNG
                Texture2D readable = MakeTextureReadable(pendingAvatarTexture);
                byte[] pngBytes = readable.EncodeToPNG();
                File.WriteAllBytes(avatarPath, pngBytes);
                Debug.Log("<color=green>[Profile]</color> Saved new avatar to local storage: " + avatarPath + " (" + pngBytes.Length + " bytes)");

                // Create and apply new Sprite
                Sprite sp = Sprite.Create(readable, new Rect(0, 0, readable.width, readable.height), new Vector2(0.5f, 0.5f));
                currentAvatarSprite = sp;

                if (lobbyAvatarImage != null) lobbyAvatarImage.sprite = sp;
                if (profileAvatarPreview != null) profileAvatarPreview.sprite = sp;
            }
            catch (Exception ex)
            {
                Debug.LogError("[Profile] Failed to save avatar: " + ex.Message);
            }
            pendingAvatarTexture = null;
        }

        // 3. Save JSON metadata for extra reliability
        try
        {
            string json = "{\n" +
                          $"  \"racerName\": \"{currentRacerName}\",\n" +
                          $"  \"hasAvatar\": {(File.Exists(avatarPath) ? "true" : "false")},\n" +
                          $"  \"lastUpdated\": \"{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}\"\n" +
                          "}";
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "profile_data.json"), json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Profile] Metadata write warning: " + ex.Message);
        }

        PlayerPrefs.Save();

        ProceduralUISound.Instance.PlayReward();
        ShowToast($"🎉 Profile Saved: {currentRacerName}!");
        CloseProfileDialog();
    }

    public static Texture2D MakeTextureReadable(Texture2D source)
    {
        if (source == null) return null;
        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D readableTex = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        readableTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        readableTex.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return readableTex;
    }

    public static Texture2D LoadTextureFromFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
        try
        {
            byte[] bytes = File.ReadAllBytes(filePath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes))
            {
                return tex;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("LoadTextureFromFile error: " + ex.Message);
        }
        return null;
    }
    #endregion

    public void OnCoinsClicked()
    {
        string info = $"CURRENT BALANCE: ${playerCoins:N0} CASH\n\n" +
                      $"[PACK 1] $10,000 Cash - $0.99\n" +
                      $"[PACK 2] $50,000 Cash - $4.99\n" +
                      $"[PACK 3] $200,000 Cash - $14.99\n\n" +
                      $"Earn more by dodging traffic and chaining close passes!";
        OpenModal("CASH VAULT", null, info, "FREE DAILY +$2,500", () => {
            playerCoins += 2500;
            ShowToast("💰 Added $2,500 Cash to your wallet!");
        });
    }

    public void OnGemsClicked()
    {
        string info = $"CURRENT BALANCE: 💎 {playerGems} DIAMONDS\n\n" +
                      $"[PACK 1] 100 Diamonds - $1.99\n" +
                      $"[PACK 2] 500 Diamonds - $7.99\n" +
                      $"[PACK 3] 1,500 Diamonds - $19.99\n\n" +
                      $"Use diamonds to unlock hypercars and special bodykits!";
        OpenModal("DIAMOND STORE", null, info, "FREE +50 GEMS", () => {
            playerGems += 50;
            ShowToast("💎 Added 50 Diamonds to your account!");
        });
    }

    public void OnMailClicked()
    {
        string info = $"INBOX: 2 Messages\n\n" +
                      $"1. [SYSTEM] Welcome to Highway Overtake v2.0! Enjoy 4-lane two-way expressway cruising.\n\n" +
                      $"2. [EVENT] Daily Highway Rush is live! Near-misses give x2 combo multiplier today!";
        OpenModal("MAILBOX", null, info, "CLAIM ALL REWARDS", () => {
            playerCoins += 1500;
            ShowToast("✉️ Claimed $1,500 Mailbox Rewards!");
        });
    }

    public void OnSettingsClicked()
    {
        string info = $"AUDIO VOLUME: 100%\n" +
                      $"GRAPHICS QUALITY: HIGH (60 FPS)\n" +
                      $"CAMERA MODE: DYNAMIC CHASE (Press C to switch)\n" +
                      $"HEADLIGHTS: AUTO LED (Press H to toggle)\n" +
                      $"CONTROLS: WASD / ARROW KEYS / ON-SCREEN TOUCH PEDALS";
        OpenModal("SETTINGS", null, info, "RESET HIGH SCORES", () => {
            ShowToast("⚙️ Settings Saved!");
        });
    }

    public void OnEventsClicked()
    {
        string info = $"🏆 ACTIVE EVENTS:\n\n" +
                      $"1. [HIGHWAY DRIFT] Midnight Sprint on Coastal Highway - DOUBLE CASH!\n\n" +
                      $"2. [SPEED RUN] Reach 240 KM/H within 60 seconds (Prize: 80 Gems)\n\n" +
                      $"3. [TRAFFIC ESCAPE] Overtake 25 vehicles without colliding (Prize: $10,000)";
        OpenModal("SPECIAL EVENTS", null, info, "JOIN HIGHWAY DRIFT", () => {
            StartHighwayGame();
        });
    }

    public void OnGarageClicked()
    {
        string info = $"GARAGE FLEET (1/3 Cars Unlocked):\n\n" +
                      $"1. Mercedes-Benz CLS 53 AMG [EQUIPPED]\n" +
                      $"   Top Speed: 285 km/h | Accel: 3.4s | Handling: 88%\n\n" +
                      $"2. Lamborghini Huracan EVO [LOCKED - Level 30]\n" +
                      $"   Top Speed: 325 km/h | Accel: 2.9s | Handling: 95%\n\n" +
                      $"3. Porsche 911 GT3 RS [LOCKED - Level 35]\n" +
                      $"   Top Speed: 318 km/h | Accel: 3.0s | Handling: 98%";
        OpenModal("SUPERCAR GARAGE", null, info, "TUNE VEHICLE", OnUpgradesClicked);
    }

    public void OnCustomizationClicked()
    {
        string info = $"PAINT SHOP - Choose a custom color for your Mercedes sports sedan:\n\n" +
                      $"• GLOSSY JET BLACK (Default)\n" +
                      $"• CRIMSON RACING RED\n" +
                      $"• ELECTRIC NEON BLUE\n" +
                      $"• SUNBURST GOLD\n" +
                      $"• EMERALD RACING GREEN\n\n" +
                      $"Click the action button below to apply a fresh Crimson Red racing finish!";
        OpenModal("PAINT CUSTOMIZATION", null, info, "PAINT: CRIMSON RED", () => {
            ApplyCarColor(new Color(0.85f, 0.08f, 0.12f, 1f));
            ShowToast("🎨 Applied Crimson Red Metallic Paint to your car!");
        });
    }

    public void OnStoreClicked()
    {
        string info = $"PRO SHOP & CRATES:\n\n" +
                      $"• STARTER RACER PACK: $25,000 + 100 Gems ($1.99)\n" +
                      $"• TURBO ENHANCEMENT PACK: Engine Stage 4 + Nitro ($4.99)\n" +
                      $"• VIP SEASON PASS: Instant access to all future highway maps!";
        OpenModal("GAME STORE", null, info, "BUY STARTER PACK", () => {
            playerCoins += 25000;
            playerGems += 100;
            ShowToast("🛒 Purchased Starter Pack! +$25,000 Cash & +100 Gems!");
        });
    }

    public void OnCarsClicked()
    {
        OnGarageClicked();
    }

    public void OnUpgradesClicked()
    {
        string info = $"PERFORMANCE TUNING (Mercedes CLS 53 AMG):\n\n" +
                      $"[STAGE 3] 3.0L Inline-6 Turbo Engine (+35 HP)\n" +
                      $"[STAGE 2] Twin-Scroll Turbocharger (+0.3 Bar Boost)\n" +
                      $"[STAGE 4] Michelin Pilot Sport Cup 2 Tires (Maximum Grip)\n" +
                      $"[STAGE 3] Dual Carbon Exhaust & Drift Handbrake";
        OpenModal("PERFORMANCE UPGRADES", null, info, "UPGRADE TURBO ($5,000)", () => {
            if (playerCoins >= 5000)
            {
                playerCoins -= 5000;
                ShowToast("🛠️ Turbo upgraded to Stage 3! Top Speed Increased!");
            }
            else
            {
                ShowToast("❌ Not enough coins! Need $5,000.");
            }
        });
    }

    public void OnMissionsClicked()
    {
        string info = $"DAILY OBJECTIVES:\n\n" +
                      $"1. [IN PROGRESS] Overtake 15 vehicles on Highway [13/15] ($2,000)\n\n" +
                      $"2. [IN PROGRESS] Drive 3,000 meters without crashing [1,850/3,000] (20 Gems)\n\n" +
                      $"3. [COMPLETED] Reach 200 KM/H speed [DONE] (Claimed $1,500)";
        OpenModal("DAILY MISSIONS", null, info, "CLAIM REWARDS", () => {
            playerCoins += 2000;
            ShowToast("🎯 Claimed $2,000 Daily Mission Bonus!");
        });
    }

    public void OnLeaderboardClicked()
    {
        string info = $"GLOBAL SPEED RANKINGS (Coastal Highway):\n\n" +
                      $"🥇 1. ApexPredator99 - Score: 142,500 (Overtakes: 85)\n" +
                      $"🥈 2. RacerSrihari (YOU) - Score: 98,400 (Overtakes: 58)\n" +
                      $"🥉 3. MidnightDrifter - Score: 87,200 (Overtakes: 51)\n" +
                      $"   4. TurboGhost - Score: 74,100 (Overtakes: 44)\n" +
                      $"   5. SpeedQueen - Score: 68,900 (Overtakes: 39)";
        OpenModal("GLOBAL LEADERBOARD", null, info, "CLOSE", null);
    }

    public void OnMapSelected(string mapName, bool isUnlocked = true)
    {
        ProceduralUISound.Instance.PlayClick();
        selectedLocation = mapName;
        PlayerPrefs.SetString("SelectedMap", mapName);
        PlayerPrefs.Save();

        HighwayManager.MapType mapType = HighwayManager.MapType.SpeedHighway;
        string toastMsg = "";

        if (mapName.Contains("City"))
        {
            mapType = HighwayManager.MapType.CityStreet;
            toastMsg = "🏙️ Selected: City Street (Downtown Neon Skyscraper Avenue • Ready to Play!)";
        }
        else if (mapName.Contains("Ghat") || mapName.Contains("Desert"))
        {
            mapType = HighwayManager.MapType.GhatRoad;
            toastMsg = "⛰️ Selected: Ghat Road (Serpentine Curves & Valley Cliffs • Ready to Play!)";
        }
        else if (mapName.Contains("Mountain") || mapName.Contains("Alpine"))
        {
            mapType = HighwayManager.MapType.MountainRoad;
            toastMsg = "🏔️ Selected: Mountain Road (Alpine Snow Peaks & Avalanche Tunnel • Ready to Play!)";
        }
        else
        {
            mapType = HighwayManager.MapType.SpeedHighway;
            toastMsg = "🛣️ Selected: Speed Highway (4-Lane Coastal Expressway • Ready to Play!)";
        }

        if (highwayManager != null)
        {
            highwayManager.SetMap(mapType);
        }

        UpdateMapSelectionVisuals(mapName);
        ShowToast(toastMsg, 2.5f);
    }

    private void UpdateMapSelectionVisuals(string mapName)
    {
        if (selectedMapTitleText != null) selectedMapTitleText.text = mapName;
        if (selectedMapBadgeText != null) selectedMapBadgeText.text = "● READY TO PLAY";

        bool isHw = mapName.Contains("Highway");
        bool isCity = mapName.Contains("City");
        bool isGhat = mapName.Contains("Ghat") || mapName.Contains("Desert");
        bool isMtn = mapName.Contains("Mountain") || mapName.Contains("Alpine");

        SetMapButtonFeedbackState(mapHighwayBtn, isHw);
        SetMapButtonFeedbackState(mapCityBtn, isCity);
        SetMapButtonFeedbackState(mapGhatBtn, isGhat);
        SetMapButtonFeedbackState(mapDesertBtn, isGhat);
        SetMapButtonFeedbackState(mapMountainBtn, isMtn);
        SetMapButtonFeedbackState(mapAlpineBtn, isMtn);

        UpdateMapCardBadge(mapHighwayBtn, "● READY TO PLAY", isHw ? new Color(1f, 0.85f, 0.1f) : new Color(0.4f, 0.85f, 0.4f));
        UpdateMapCardBadge(mapCityBtn, "● READY TO PLAY", isCity ? new Color(0.2f, 0.85f, 1f) : new Color(0.4f, 0.85f, 0.4f));
        UpdateMapCardBadge(mapGhatBtn, "● READY TO PLAY", isGhat ? new Color(1f, 0.70f, 0.2f) : new Color(0.4f, 0.85f, 0.4f));
        UpdateMapCardBadge(mapDesertBtn, "● READY TO PLAY", isGhat ? new Color(1f, 0.70f, 0.2f) : new Color(0.4f, 0.85f, 0.4f));
        UpdateMapCardBadge(mapMountainBtn, "● READY TO PLAY", isMtn ? new Color(0.35f, 0.90f, 1f) : new Color(0.4f, 0.85f, 0.4f));
        UpdateMapCardBadge(mapAlpineBtn, "● READY TO PLAY", isMtn ? new Color(0.35f, 0.90f, 1f) : new Color(0.4f, 0.85f, 0.4f));
    }

    private void UpdateMapCardBadge(Button btn, string badgeText, Color color)
    {
        if (btn == null) return;
        Transform bTrans = btn.transform.Find("Badge");
        if (bTrans != null)
        {
            Text bTxt = bTrans.GetComponent<Text>();
            if (bTxt != null)
            {
                bTxt.text = badgeText;
                bTxt.color = color;
            }
        }
    }

    private void SetMapButtonFeedbackState(Button btn, bool isSelected)
    {
        if (btn == null) return;
        var feedback = btn.GetComponent<UIButtonFeedback>();
        if (feedback != null) feedback.SetSelected(isSelected);
    }

    private void ApplyCarColor(Color color)
    {
        var car = GameObject.Find("SportsSedan");
        if (car != null)
        {
            var renderers = car.GetComponentsInChildren<MeshRenderer>();
            foreach (var r in renderers)
            {
                if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Body"))
                {
                    r.material.color = color;
                }
            }
        }
    }
    #endregion

    public void ShowToast(string message, float duration = 2.5f)
    {
        if (toastText != null) toastText.text = message;
        if (toastCanvasGroup != null)
        {
            toastCanvasGroup.alpha = 1f;
            toastTimer = duration;
        }
        if (toastPanel != null) toastPanel.SetActive(true);
    }

    private void WirePedal(GameObject pedal, System.Action onDown, System.Action onUp)
    {
        if (pedal == null) return;
        var trigger = pedal.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        if (trigger == null) trigger = pedal.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        trigger.triggers.Clear();

        var entryDown = new UnityEngine.EventSystems.EventTrigger.Entry();
        entryDown.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
        entryDown.callback.AddListener((data) => onDown());
        trigger.triggers.Add(entryDown);

        var entryUp = new UnityEngine.EventSystems.EventTrigger.Entry();
        entryUp.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
        entryUp.callback.AddListener((data) => onUp());
        trigger.triggers.Add(entryUp);
    }

    private void FindReferencesIfNull()
    {
        if (carController == null)
        {
            var car = GameObject.Find("SportsSedan");
            if (car != null)
            {
                carController = car.GetComponent<CarController>();
                carVisuals = car.GetComponent<CarVisuals>();
            }
        }
        if (cameraController == null)
        {
            cameraController = UnityEngine.Object.FindFirstObjectByType<CarCameraController>();
        }
        if (overtakeDetector == null)
        {
            overtakeDetector = UnityEngine.Object.FindFirstObjectByType<HighwayOvertakeDetector>();
        }
        if (trafficManager == null)
        {
            trafficManager = UnityEngine.Object.FindFirstObjectByType<HighwayTrafficManager>();
        }
        if (highwayManager == null)
        {
            highwayManager = UnityEngine.Object.FindFirstObjectByType<HighwayManager>();
        }
    }

    void Update()
    {
        HandleKeyboardShortcuts();

        if (IsGameplayRunning)
        {
            UpdateDashboard();
            UpdateOvertakeHUD();
            UpdatePopupAnimation();
            SendInputsToCar();
        }

        UpdateToastAnimation();
        UpdateModalAnimation();
    }

    private void UpdateModalAnimation()
    {
        if (isModalOpen && menuModalPanel != null)
        {
            menuModalPanel.transform.localScale = Vector3.Lerp(menuModalPanel.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 14f);
        }
        if (isProfileDialogOpen && profileDialogPanel != null)
        {
            profileDialogPanel.transform.localScale = Vector3.Lerp(profileDialogPanel.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 14f);
        }
    }

    private void UpdateToastAnimation()
    {
        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer < 0.5f && toastCanvasGroup != null)
            {
                toastCanvasGroup.alpha = toastTimer / 0.5f;
            }
            if (toastTimer <= 0f && toastPanel != null)
            {
                toastPanel.SetActive(false);
            }
        }
    }

    private void HandleKeyboardShortcuts()
    {
        bool escPressed = false;
        bool cPressed = false;
        bool hPressed = false;
        bool rPressed = false;

        #if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame) escPressed = true;
            if (Keyboard.current.cKey.wasPressedThisFrame) cPressed = true;
            if (Keyboard.current.hKey.wasPressedThisFrame) hPressed = true;
            if (Keyboard.current.rKey.wasPressedThisFrame) rPressed = true;
        }
        #endif
        if (!escPressed && !cPressed && !hPressed && !rPressed)
        {
            try { if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true; } catch { }
            try { if (Input.GetKeyDown(KeyCode.C)) cPressed = true; } catch { }
            try { if (Input.GetKeyDown(KeyCode.H)) hPressed = true; } catch { }
            try { if (Input.GetKeyDown(KeyCode.R)) rPressed = true; } catch { }
        }

        if (escPressed)
        {
            if (isModalOpen) CloseModal();
            else if (IsGameplayRunning) TogglePause();
        }
        if (cPressed && IsGameplayRunning) OnCamButtonClicked();
        if (hPressed && IsGameplayRunning) OnLightsButtonClicked();
        if (rPressed && IsGameplayRunning) OnRestartClicked();
    }

    private void UpdateDashboard()
    {
        if (carController == null) return;

        int speed = Mathf.RoundToInt(carController.CurrentSpeedKmh);
        if (speedText != null) speedText.text = speed.ToString();
        if (gearText != null) gearText.text = carController.CurrentGearName;
        if (rpmText != null) rpmText.text = $"{Mathf.RoundToInt(carController.CurrentRpm)} RPM";
        if (speedGaugeBar != null) speedGaugeBar.fillAmount = carController.NormalizedSpeed;
    }

    private void UpdateOvertakeHUD()
    {
        if (overtakeDetector == null) return;

        if (overtakeCountText != null) overtakeCountText.text = $"OVERTAKES: {overtakeDetector.TotalOvertakes}";
        if (scoreText != null) scoreText.text = $"SCORE: {overtakeDetector.CurrentScore:N0}";
        if (cashText != null) cashText.text = $"${overtakeDetector.CurrentCash:N0}";

        if (comboText != null)
        {
            if (overtakeDetector.CurrentCombo > 1)
            {
                comboText.gameObject.SetActive(true);
                comboText.text = $"COMBO x{overtakeDetector.CurrentCombo} ({overtakeDetector.ComboTimer:F1}s)";
            }
            else
            {
                comboText.gameObject.SetActive(false);
            }
        }
    }

    private void ShowOvertakePopup(string msg, int cash, int combo)
    {
        if (popupText != null) popupText.text = msg;
        popupTimer = 1.6f;
        if (popupCanvasGroup != null) popupCanvasGroup.alpha = 1f;
    }

    private void UpdatePopupAnimation()
    {
        if (popupTimer > 0f)
        {
            popupTimer -= Time.deltaTime;
            if (popupTimer < 0.4f && popupCanvasGroup != null)
            {
                popupCanvasGroup.alpha = popupTimer / 0.4f;
            }
        }
        else if (popupCanvasGroup != null && popupCanvasGroup.alpha > 0f)
        {
            popupCanvasGroup.alpha = 0f;
        }
    }

    private void SendInputsToCar()
    {
        if (carController == null) return;
        carController.SetVirtualInputs(virtualMove, virtualSteer, virtualHandbrake);
    }

    #region On-Screen Button Callbacks
    public void OnGasDown() { virtualMove = 1f; }
    public void OnGasUp() { if (virtualMove > 0f) virtualMove = 0f; }

    public void OnReverseDown() { virtualMove = -1f; }
    public void OnReverseUp() { if (virtualMove < 0f) virtualMove = 0f; }

    public void OnBrakePedalDown() { virtualHandbrake = true; virtualMove = -0.5f; }
    public void OnBrakePedalUp() { virtualHandbrake = false; if (virtualMove < 0f) virtualMove = 0f; }

    public void OnBrakeDown() { virtualMove = -1f; }
    public void OnBrakeUp() { if (virtualMove < 0f) virtualMove = 0f; }

    public void OnSteerLeftDown() { virtualSteer = -1f; }
    public void OnSteerLeftUp() { if (virtualSteer < 0f) virtualSteer = 0f; }

    public void OnSteerRightDown() { virtualSteer = 1f; }
    public void OnSteerRightUp() { if (virtualSteer > 0f) virtualSteer = 0f; }

    public void OnDriftDown() { virtualHandbrake = true; }
    public void OnDriftUp() { virtualHandbrake = false; }

    public void OnLightsButtonClicked()
    {
        if (carVisuals != null) carVisuals.ToggleHeadlights();
    }

    public void OnCamButtonClicked()
    {
        if (cameraController != null) cameraController.CycleCameraMode();
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(isPaused);
    }

    public void OnResumeClicked()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void OnRestartClicked()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void OnExitGameClicked()
    {
        Time.timeScale = 1f;
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
    #endregion
}
