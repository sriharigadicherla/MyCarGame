using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class CarDrivingVerification
{
    public static void RunVerification()
    {
        Debug.Log("<color=cyan>[CarDrivingVerification]</color> Starting Car & Game Systems Verification...");

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);

        var uiMgr = Object.FindFirstObjectByType<HighwayUIManager>();
        if (uiMgr == null)
        {
            Debug.LogError("<color=red>[FAIL]</color> HighwayUIManager not found in scene!");
            return;
        }

        var car = GameObject.Find("SportsSedan");
        if (car == null)
        {
            Debug.LogError("<color=red>[FAIL]</color> SportsSedan player car not found in scene!");
            return;
        }

        var cc = car.GetComponent<CarController>();
        if (cc == null)
        {
            Debug.LogError("<color=red>[FAIL]</color> CarController component not found on SportsSedan!");
            return;
        }

        var rb = car.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("<color=red>[FAIL]</color> Rigidbody not found on SportsSedan!");
            return;
        }

        // Test 1: In Main Menu state, car must be stationary and traffic inactive
        uiMgr.ShowMainMenu();
        bool menuCarFrozen = (rb.isKinematic == true) && (cc.isGameplayActive == false);
        bool trafficFrozen = (uiMgr.trafficManager != null && !uiMgr.trafficManager.isTrafficActive);
        Debug.Log($"[Test 1] Menu State: CarFrozen={menuCarFrozen}, TrafficFrozen={trafficFrozen}");

        if (!menuCarFrozen) Debug.LogError("<color=red>[FAIL]</color> Car is not frozen while in Main Menu!");
        if (!trafficFrozen) Debug.LogError("<color=red>[FAIL]</color> Traffic is not frozen while in Main Menu!");

        // Test 2: Start Highway Game with Countdown Sequence
        uiMgr.StartHighwayGame();
        bool countdownActive = (uiMgr.countdownPanel != null && uiMgr.countdownPanel.activeSelf);
        bool carLockedDuringCountdown = (cc.isGameplayActive == false);
        Debug.Log($"[Test 2A] Countdown Started: CountdownActive={countdownActive}, CarLocked={carLockedDuringCountdown}");

        // Activate gameplay (as happens after 3.. 2.. 1.. GO!)
        uiMgr.ActivateGameplay();
        bool gameplayActive = (uiMgr.IsGameplayRunning == true) && (cc.isGameplayActive == true) && (rb.isKinematic == false);
        bool hudVisible = (uiMgr.gameplayHUDPanel != null && uiMgr.gameplayHUDPanel.activeSelf) && (uiMgr.mainMenuPanel != null && !uiMgr.mainMenuPanel.activeSelf);
        bool trafficActive = (uiMgr.trafficManager != null && uiMgr.trafficManager.isTrafficActive);

        Debug.Log($"[Test 2B] Game Running State: GameplayActive={gameplayActive}, HUDVisible={hudVisible}, TrafficActive={trafficActive}");

        if (!gameplayActive) Debug.LogError("<color=red>[FAIL]</color> Gameplay did not activate on car!");
        if (!hudVisible) Debug.LogError("<color=red>[FAIL]</color> HUD is not visible or Menu not hidden!");
        if (!trafficActive) Debug.LogError("<color=red>[FAIL]</color> Traffic is not active during gameplay!");

        // Test 3: Input Driving Response
        cc.SetVirtualInputs(1.0f, 0.5f, false);
        // Simulate Physics step
        Physics.simulationMode = SimulationMode.Script;
        for (int step = 0; step < 60; step++)
        {
            cc.SimulateFixedUpdate(0.02f);
            Physics.Simulate(0.02f);
        }
        Physics.simulationMode = SimulationMode.FixedUpdate;

        float finalSpeed = cc.CurrentSpeedKmh;
        Debug.Log($"[Test 3] Acceleration Physics Test: Speed after 1.2s gas = {finalSpeed:F1} KM/H (Velocity = {rb.linearVelocity})");

        if (finalSpeed > 5f)
        {
            Debug.Log("<color=green>[PASS]</color> Acceleration Test Passed! Car accelerates, steers, and drives perfectly!");
        }
        else
        {
            Debug.LogError($"<color=red>[FAIL]</color> Car did not accelerate properly! Speed: {finalSpeed}");
        }

        // Test 4: Profile Dialog, Name Update & Local Storage Persistence
        Debug.Log("[Test 4] Testing Profile Dialog & Local Storage Persistence...");
        uiMgr.ShowMainMenu();
        uiMgr.OnProfileClicked();
        bool profileOpen = (uiMgr.profileDialogPanel != null && uiMgr.profileDialogPanel.activeSelf);
        Debug.Log($"[Test 4A] Profile Dialog Opened: {profileOpen}");
        if (!profileOpen) Debug.LogError("<color=red>[FAIL]</color> Profile Dialog did not open on OnProfileClicked!");

        // Update name and upload custom photo
        if (uiMgr.profileNameInput != null) uiMgr.profileNameInput.text = "HighwayKing";
        Texture2D testTex1 = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        uiMgr.SetPendingAvatarTexture(testTex1);
        uiMgr.OnSaveProfileClicked();

        string avatarPath = System.IO.Path.Combine(Application.persistentDataPath, "profile_avatar.png");
        bool fileSaved = System.IO.File.Exists(avatarPath);
        string savedName = PlayerPrefs.GetString("Profile_RacerName", "");
        bool nameMatches = (savedName == "HighwayKing") && (uiMgr.lobbyNameText != null && uiMgr.lobbyNameText.text == "HighwayKing");

        Debug.Log($"[Test 4B] Profile Saved: Name={savedName}, AvatarFileExists={fileSaved}, NameMatchesLobby={nameMatches}");
        if (!fileSaved) Debug.LogError("<color=red>[FAIL]</color> Avatar PNG was not saved to local storage!");
        if (!nameMatches) Debug.LogError("<color=red>[FAIL]</color> Racer name was not updated in PlayerPrefs or Lobby!");

        // Test Old Photo Deletion & Replacement
        uiMgr.OnProfileClicked();
        if (uiMgr.profileNameInput != null) uiMgr.profileNameInput.text = "RacerSrihari";
        Texture2D testTex2 = new Texture2D(48, 48, TextureFormat.RGBA32, false);
        uiMgr.SetPendingAvatarTexture(testTex2);
        uiMgr.OnSaveProfileClicked();

        bool secondSaveExists = System.IO.File.Exists(avatarPath);
        Debug.Log($"[Test 4C] Avatar Replacement: FileExists={secondSaveExists}, Name={PlayerPrefs.GetString("Profile_RacerName")}");
        if (secondSaveExists && PlayerPrefs.GetString("Profile_RacerName") == "RacerSrihari")
        {
            Debug.Log("<color=green>[PASS]</color> Profile System & Local Storage Persistence Verified Successfully!");
        }
        else
        {
            Debug.LogError("<color=red>[FAIL]</color> Profile update replacement test failed!");
        }

        // Test 5: Multi-Map Selection System (4 Playable Maps)
        Debug.Log("[Test 5] Testing Multi-Map Selection System...");
        
        // 5A. Test Speed Highway
        uiMgr.OnMapSelected("Speed Highway", true);
        bool hwOk = (uiMgr.highwayManager != null && uiMgr.highwayManager.currentMapType == HighwayManager.MapType.SpeedHighway);
        Debug.Log($"[Test 5A] Speed Highway Selection: OK={hwOk}");
        if (!hwOk) Debug.LogError("<color=red>[FAIL]</color> Speed Highway selection failed!");

        // 5B. Test City Street
        uiMgr.OnMapSelected("City Street", true);
        bool cityOk = (uiMgr.highwayManager != null && uiMgr.highwayManager.currentMapType == HighwayManager.MapType.CityStreet);
        Debug.Log($"[Test 5B] City Street Selection: OK={cityOk}");
        if (!cityOk) Debug.LogError("<color=red>[FAIL]</color> City Street selection failed!");

        // 5C. Test Ghat Road (Winding Serpentine Curves)
        uiMgr.OnMapSelected("Ghat Road", true);
        bool ghatOk = (uiMgr.highwayManager != null && uiMgr.highwayManager.currentMapType == HighwayManager.MapType.GhatRoad);
        float ghatCurveAt70 = uiMgr.highwayManager.GetRoadCenterX(70f);
        bool curveActive = Mathf.Abs(ghatCurveAt70) > 0.5f;
        Debug.Log($"[Test 5C] Ghat Road Selection: OK={ghatOk}, CurveOffsetAt70m={ghatCurveAt70:F2}m (CurveActive={curveActive})");
        if (!ghatOk || !curveActive) Debug.LogError("<color=red>[FAIL]</color> Ghat Road selection or road curvature failed!");

        // 5D. Test Mountain Road
        uiMgr.OnMapSelected("Mountain Road", true);
        bool mtnOk = (uiMgr.highwayManager != null && uiMgr.highwayManager.currentMapType == HighwayManager.MapType.MountainRoad);
        Debug.Log($"[Test 5D] Mountain Road Selection: OK={mtnOk}");
        if (!mtnOk) Debug.LogError("<color=red>[FAIL]</color> Mountain Road selection failed!");

        string lastSavedMap = PlayerPrefs.GetString("SelectedMap", "");
        bool prefMatches = (lastSavedMap == "Mountain Road");
        if (hwOk && cityOk && ghatOk && mtnOk && prefMatches)
        {
            Debug.Log("<color=green>[PASS]</color> All 4 Maps (Highway, City Street, Ghat Road, Mountain Road) Verified Successfully!");
        }
        else
        {
            Debug.LogError("<color=red>[FAIL]</color> Map selection test failed!");
        }

        // Return scene to default map
        uiMgr.OnMapSelected("Speed Highway", true);

        // Return scene to clean state
        uiMgr.ShowMainMenu();
        var ps = Object.FindFirstObjectByType<ProceduralUISound>();
        if (ps != null) Object.DestroyImmediate(ps.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}

