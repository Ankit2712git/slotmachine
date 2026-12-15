using System.Collections.Generic;
using System.IO;
using SlotMachine.Audio;
using SlotMachine.Core;
using SlotMachine.Data;
using SlotMachine.Runtime;
using SlotMachine.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotMachine.Editor
{
    /// <summary>
    /// Automates creation of SlotMachineConfig, Animator assets, Prefabs, the playable SlotMachine scene,
    /// and the WebGL build output.
    /// </summary>
    public static class SlotProjectBuilder
    {
        private const string SpritesDir = "Assets/UI/Sprites";
        private const string SoundsDir = "Assets/Sounds";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string AnimationsDir = "Assets/Animations";
        private const string ScenesDir = "Assets/Scenes";
        private const string ConfigPath = "Assets/Scripts/SlotMachine/Data/SlotMachineConfig.asset";
        private const string ScenePath = "Assets/Scenes/SlotMachine.unity";

        [MenuItem("Tools/Slot Machine/Build Scene, Prefabs & Config")]
        public static void BuildAll()
        {
            SlotAssetImporter.ConfigureAllAssets();
            EnsureDirectories();

            SlotMachineConfig config = CreateOrUpdateConfig();
            AnimatorController leverController = CreateLeverAnimations();
            Material sparkleMat = CreateSparkleMaterial();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera mainCam = CreateMainCamera();
            CreateEventSystem();
            SlotAudioController audioCtrl = CreateAudioObject();

            Canvas canvas = CreateRootCanvas(mainCam);
            CreateBackground(canvas.transform);

            // Create Cabinet & Reels
            GameObject symbolCellPrefab = CreateSymbolCellPrefab();
            (GameObject cabinetGo, SlotReelView[] reels, LeverAnimatorView leverView,
                UnityEngine.UI.Image paylineBar, UnityEngine.UI.Image suspenseGlow, ParticleSystem sparkles)
                = CreateCabinet(canvas.transform, symbolCellPrefab, leverController, sparkleMat);

            // Top HUD
            (TMP_Text balanceText, GameObject fsRoot, TMP_Text fsText, TMP_Text soundLabel,
                UnityEngine.UI.Button paytableBtn, UnityEngine.UI.Button soundBtn, UnityEngine.UI.Button resetBtn)
                = CreateTopHud(canvas.transform);

            // Bottom Control Deck
            (UnityEngine.UI.Button betDecBtn, TMP_Text betText, UnityEngine.UI.Button betIncBtn,
                UnityEngine.UI.Button maxBetBtn, TMP_Text statusText, UnityEngine.UI.Button spinBtn,
                UnityEngine.UI.Button doubleUpBtn)
                = CreateBottomControls(canvas.transform);

            // Floating Win Text (over cabinet center)
            TMP_Text floatingWinText = CreateFloatingWinText(cabinetGo.transform);

            // Modals
            PaytableModalView paytableModal = CreatePaytableModal(canvas.transform);
            PromptModalView promptModal = CreatePromptModal(canvas.transform);

            // Controller & Wiring
            var controllerGo = new GameObject("SlotMachineController");
            var controller = controllerGo.AddComponent<SlotMachineController>();
            controller.ConfigureForSetup(config, reels, leverView, audioCtrl);

            var winEffects = cabinetGo.AddComponent<WinEffectsView>();
            winEffects.ConfigureForSetup(paylineBar, suspenseGlow, floatingWinText, sparkles);

            var hudView = canvas.gameObject.AddComponent<SlotHudView>();
            hudView.ConfigureForSetup(
                controller, paytableModal, promptModal, winEffects,
                balanceText, betText, statusText, fsText, fsRoot, soundLabel,
                spinBtn, betDecBtn, betIncBtn, maxBetBtn, doubleUpBtn,
                paytableBtn, soundBtn, resetBtn);

            WireModalControllerRefs(paytableModal, promptModal, controller);

            // Save reusable prefabs
            PrefabUtility.SaveAsPrefabAsset(cabinetGo, $"{PrefabsDir}/SlotMachineCabinet.prefab");
            PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, $"{PrefabsDir}/SlotMachineCanvas.prefab");

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[SlotProjectBuilder] Scene, prefabs, animations, and config built successfully.");
        }

        [MenuItem("Tools/Slot Machine/Build WebGL (Release)")]
        public static void BuildWebGL()
        {
            if (!File.Exists(ScenePath))
            {
                BuildAll();
            }

            SetBuildSettingsScene();
            ConfigureWebPlayerSettings();

            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "WebGL"));
            Directory.CreateDirectory(outputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[SlotProjectBuilder] WebGL build failed: {report.summary.result}");
            }
            else
            {
                Debug.Log($"[SlotProjectBuilder] WebGL build succeeded at {outputDir} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
            }
        }

        private static void ConfigureWebPlayerSettings()
        {
            PlayerSettings.productName = "Jackpot Slot Machine";
            PlayerSettings.companyName = "AnkitGames";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.stripEngineCode = true;

            NamedBuildTarget webgl = NamedBuildTarget.WebGL;
            PlayerSettings.SetManagedStrippingLevel(webgl, ManagedStrippingLevel.Medium);
            PlayerSettings.SetScriptingDefineSymbols(webgl, "ENABLE_UNITY_COLLECTIONS_CHECKS");
            AssetDatabase.SaveAssets();
        }

        private static void EnsureDirectories()
        {
            foreach (string dir in new[] { PrefabsDir, AnimationsDir, ScenesDir, "Assets/UI/Materials" })
            {
                if (!AssetDatabase.IsValidFolder(dir))
                {
                    Directory.CreateDirectory(dir);
                }
            }
            AssetDatabase.Refresh();
        }

        private static SlotMachineConfig CreateOrUpdateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SlotMachineConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotMachineConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            var symbols = new List<SymbolDefinition>
            {
                new SymbolDefinition(SlotSymbolId.Cherry, "Cherry", LoadSprite("slot-symbol2.png"), 46, 5, 0, Palette.JackpotCrimson),
                new SymbolDefinition(SlotSymbolId.Bell, "Golden Bell", LoadSprite("slot-symbol3.png"), 24, 10, 3, Palette.AccentGold),
                new SymbolDefinition(SlotSymbolId.Bar, "Triple BAR", LoadSprite("slot-symbol4.png"), 18, 20, 0, Palette.CabinetSteel),
                new SymbolDefinition(SlotSymbolId.Seven, "Lucky 7", LoadSprite("slot-symbol1.png"), 12, 50, 0, Palette.AccentOrange)
            };

            config.SetSymbolsForSetup(symbols);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        private static AnimatorController CreateLeverAnimations()
        {
            var idleClip = new AnimationClip { name = "LeverIdle" };
            idleClip.SetCurve("", typeof(RectTransform), "m_LocalScale.x", AnimationCurve.Constant(0f, 0.1f, 1f));
            idleClip.SetCurve("", typeof(RectTransform), "m_LocalScale.y", AnimationCurve.Constant(0f, 0.1f, 1f));
            AssetDatabase.CreateAsset(idleClip, $"{AnimationsDir}/LeverIdle.anim");

            var pullClip = new AnimationClip { name = "LeverPull" };
            var scaleYCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.08f, 0.92f),
                new Keyframe(0.24f, 1.03f),
                new Keyframe(0.32f, 1f));
            pullClip.SetCurve("", typeof(RectTransform), "m_LocalScale.y", scaleYCurve);
            AssetDatabase.CreateAsset(pullClip, $"{AnimationsDir}/LeverPull.anim");

            var controller = AnimatorController.CreateAnimatorControllerAtPath($"{AnimationsDir}/LeverAnimator.controller");
            controller.AddParameter("Pull", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState pullState = sm.AddState("Pull");
            pullState.motion = pullClip;

            AnimatorStateTransition toPull = idleState.AddTransition(pullState);
            toPull.AddCondition(AnimatorConditionMode.If, 0f, "Pull");
            toPull.hasExitTime = false;
            toPull.duration = 0.02f;

            AnimatorStateTransition toIdle = pullState.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 1f;
            toIdle.duration = 0.05f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Material CreateSparkleMaterial()
        {
            const string matPath = "Assets/UI/Materials/SparkleParticle.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }

        private static Camera CreateMainCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.BackdropDeep;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static SlotAudioController CreateAudioObject()
        {
            var audioGo = new GameObject("SlotAudio");
            var src = audioGo.AddComponent<AudioSource>();
            src.playOnAwake = false;
            var ctrl = audioGo.AddComponent<SlotAudioController>();

            var so = new SerializedObject(ctrl);
            so.FindProperty("_leverPullClip").objectReferenceValue = LoadClip("lever_pull.wav");
            so.FindProperty("_reelTickClip").objectReferenceValue = LoadClip("reel_tick.wav");
            so.FindProperty("_reelStopClip").objectReferenceValue = LoadClip("reel_stop.wav");
            so.FindProperty("_winChimeClip").objectReferenceValue = LoadClip("win_chime.wav");
            so.FindProperty("_jackpotFanfareClip").objectReferenceValue = LoadClip("jackpot_fanfare.wav");
            so.FindProperty("_bonusTriggerClip").objectReferenceValue = LoadClip("bonus_trigger.wav");
            so.FindProperty("_uiClickClip").objectReferenceValue = LoadClip("ui_click.wav");
            so.FindProperty("_loseThudClip").objectReferenceValue = LoadClip("lose_thud.wav");
            so.ApplyModifiedPropertiesWithoutUndo();

            return ctrl;
        }

        private static Canvas CreateRootCanvas(Camera mainCam)
        {
            var canvasGo = new GameObject("SlotMachineCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 10f;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateBackground(Transform parent)
        {
            GameObject bgGo = CreateUiObject("Background", parent);
            StretchFull(bgGo.GetComponent<RectTransform>());
            var img = bgGo.AddComponent<UnityEngine.UI.Image>();
            img.sprite = LoadSprite("bg_gradient.png");
            img.preserveAspect = false;
            img.raycastTarget = false;
        }

        private static GameObject CreateSymbolCellPrefab()
        {
            var cellGo = new GameObject("SymbolCell", typeof(RectTransform));
            var rt = cellGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(96f, 96f);
            var img = cellGo.AddComponent<UnityEngine.UI.Image>();
            img.sprite = LoadSprite("slot-symbol1.png");
            img.preserveAspect = true;
            img.raycastTarget = false;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(cellGo, $"{PrefabsDir}/SymbolCell.prefab");
            Object.DestroyImmediate(cellGo);
            return prefab;
        }

        private static (GameObject, SlotReelView[], LeverAnimatorView, UnityEngine.UI.Image, UnityEngine.UI.Image, ParticleSystem)
            CreateCabinet(Transform parent, GameObject symbolCellPrefab, AnimatorController leverAnim, Material sparkleMat)
        {
            GameObject cabinet = CreateUiObject("SlotMachineCabinet", parent);
            var cabRt = cabinet.GetComponent<RectTransform>();
            cabRt.sizeDelta = new Vector2(816f, 624f);
            cabRt.anchoredPosition = new Vector2(0f, 48f);
            cabRt.localScale = new Vector3(1.16f, 1.16f, 1f);

            // Layer 0: Cyan reel backings
            GameObject reelBacking = CreateUiObject("ReelBacking", cabinet.transform);
            StretchFull(reelBacking.GetComponent<RectTransform>());
            var backingImg = reelBacking.AddComponent<UnityEngine.UI.Image>();
            backingImg.sprite = LoadSprite("slot-machine5.png");
            backingImg.raycastTarget = false;

            // Layer 1: Three masked reel viewports aligned to exact pixel cutouts
            float[] reelX = { -125.5f, 4.5f, 134.5f };
            var reels = new SlotReelView[3];
            GameObject reelTemplate = null;

            for (int i = 0; i < 3; i++)
            {
                GameObject reelGo = CreateUiObject($"SlotReel_{i}", cabinet.transform);
                var reelRt = reelGo.GetComponent<RectTransform>();
                reelRt.sizeDelta = new Vector2(108f, 210f);
                reelRt.anchoredPosition = new Vector2(reelX[i], -39.5f);
                reelGo.AddComponent<RectMask2D>();

                GameObject stripGo = CreateUiObject("Strip", reelGo.transform);
                var stripRt = stripGo.GetComponent<RectTransform>();
                stripRt.sizeDelta = new Vector2(108f, 520f);

                var cells = new UnityEngine.UI.Image[5];
                for (int c = 0; c < 5; c++)
                {
                    var cellInstance = (GameObject)PrefabUtility.InstantiatePrefab(symbolCellPrefab, stripGo.transform);
                    cellInstance.name = $"Cell_{c}";
                    var cellRt = cellInstance.GetComponent<RectTransform>();
                    cellRt.anchoredPosition = new Vector2(0f, (2 - c) * 100f);
                    cells[c] = cellInstance.GetComponent<UnityEngine.UI.Image>();
                }

                var reelView = reelGo.AddComponent<SlotReelView>();
                reelView.SetCellImagesForSetup(stripRt, cells);
                reels[i] = reelView;

                if (i == 0) reelTemplate = reelGo;
            }

            if (reelTemplate != null)
            {
                PrefabUtility.SaveAsPrefabAsset(reelTemplate, $"{PrefabsDir}/SlotReel.prefab");
            }

            // Layer 1.5: Payline highlight bar across the center row
            GameObject paylineGo = CreateUiObject("PaylineHighlight", cabinet.transform);
            var paylineRt = paylineGo.GetComponent<RectTransform>();
            paylineRt.sizeDelta = new Vector2(376f, 102f);
            paylineRt.anchoredPosition = new Vector2(4.5f, -39.5f);
            var paylineImg = paylineGo.AddComponent<UnityEngine.UI.Image>();
            paylineImg.color = new Color(Palette.AccentGold.r, Palette.AccentGold.g, Palette.AccentGold.b, 0.35f);
            paylineImg.raycastTarget = false;
            paylineGo.SetActive(false);

            // Layer 1.6: Suspense glow on Reel 2
            GameObject suspenseGo = CreateUiObject("SuspenseGlow", cabinet.transform);
            var susRt = suspenseGo.GetComponent<RectTransform>();
            susRt.sizeDelta = new Vector2(114f, 214f);
            susRt.anchoredPosition = new Vector2(134.5f, -39.5f);
            var suspenseImg = suspenseGo.AddComponent<UnityEngine.UI.Image>();
            suspenseImg.color = new Color(Palette.AccentGold.r, Palette.AccentGold.g, Palette.AccentGold.b, 0.28f);
            suspenseImg.raycastTarget = false;
            suspenseGo.SetActive(false);

            // Layer 2: Cabinet bezel frame with transparent reel cutouts
            GameObject frameGo = CreateUiObject("CabinetFrame", cabinet.transform);
            StretchFull(frameGo.GetComponent<RectTransform>());
            var frameImg = frameGo.AddComponent<UnityEngine.UI.Image>();
            frameImg.sprite = LoadSprite("slot-machine4.png");
            frameImg.raycastTarget = false;

            // Layer 3: Lever visual + clickable hitbox over the lever handle
            GameObject leverGo = CreateUiObject("Lever", cabinet.transform);
            StretchFull(leverGo.GetComponent<RectTransform>());
            var leverImg = leverGo.AddComponent<UnityEngine.UI.Image>();
            leverImg.sprite = LoadSprite("slot-machine2.png");
            leverImg.raycastTarget = false;
            var animator = leverGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = leverAnim;

            GameObject leverHitGo = CreateUiObject("LeverHitbox", cabinet.transform);
            var hitRt = leverHitGo.GetComponent<RectTransform>();
            hitRt.sizeDelta = new Vector2(110f, 290f);
            hitRt.anchoredPosition = new Vector2(310f, -118f);
            var hitImg = leverHitGo.AddComponent<UnityEngine.UI.Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            var leverBtn = leverHitGo.AddComponent<UnityEngine.UI.Button>();
            leverBtn.transition = Selectable.Transition.None;

            var leverView = leverGo.AddComponent<LeverAnimatorView>();
            leverView.ConfigureForSetup(leverBtn, leverImg, animator, LoadSprite("slot-machine2.png"), LoadSprite("slot-machine3.png"));

            // Layer 4: Sparkle ParticleSystem positioned just in front of the Canvas
            var vfxGo = new GameObject("WinSparkleVFX");
            vfxGo.transform.SetParent(cabinet.transform, false);
            vfxGo.transform.localPosition = new Vector3(4.5f, -39.5f, -60f);
            var ps = vfxGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.AccentGold, Palette.WinEmerald);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.4f, 1.0f, 0.2f);

            var psRenderer = vfxGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.material = sparkleMat;
            psRenderer.sortingOrder = 50;

            PrefabUtility.SaveAsPrefabAsset(vfxGo, $"{PrefabsDir}/WinSparkleVFX.prefab");

            return (cabinet, reels, leverView, paylineImg, suspenseImg, ps);
        }

        private static (TMP_Text, GameObject, TMP_Text, TMP_Text, UnityEngine.UI.Button, UnityEngine.UI.Button, UnityEngine.UI.Button)
            CreateTopHud(Transform parent)
        {
            GameObject topBar = CreateUiObject("TopHudBar", parent);
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.sizeDelta = new Vector2(0f, 96f);
            topRt.anchoredPosition = new Vector2(0f, -18f);

            // Credits pill (Top Left)
            GameObject creditsBox = CreatePanelBox("CreditsPanel", topBar.transform, new Vector2(320f, 96f), "slot_machine_Middle_box.png", 2.6f);
            var credRt = creditsBox.GetComponent<RectTransform>();
            credRt.anchorMin = new Vector2(0f, 0.5f);
            credRt.anchorMax = new Vector2(0f, 0.5f);
            credRt.pivot = new Vector2(0f, 0.5f);
            credRt.anchoredPosition = new Vector2(36f, 0f);

            CreateTmpLabel("CreditsCaption", creditsBox.transform, "CREDITS", 15f, Palette.AccentGold, new Vector2(0f, 18f), new Vector2(240f, 22f), FontStyles.Bold);
            TMP_Text balanceText = CreateTmpLabel("BalanceValue", creditsBox.transform, "1,000 G", 28f, Palette.TextPrimary, new Vector2(0f, -12f), new Vector2(240f, 36f), FontStyles.Bold);

            // Free spins badge (next to Credits)
            GameObject fsRoot = CreatePanelBox("FreeSpinsBadge", topBar.transform, new Vector2(270f, 78f), "slot_machine_Middle_box.png", 2.8f);
            var fsRt = fsRoot.GetComponent<RectTransform>();
            fsRt.anchorMin = new Vector2(0f, 0.5f);
            fsRt.anchorMax = new Vector2(0f, 0.5f);
            fsRt.pivot = new Vector2(0f, 0.5f);
            fsRt.anchoredPosition = new Vector2(370f, 0f);
            fsRoot.GetComponent<UnityEngine.UI.Image>().color = new Color(0.55f, 0.95f, 1f, 1f);
            TMP_Text fsText = CreateTmpLabel("FreeSpinsText", fsRoot.transform, "FREE SPINS: 0", 18f, Palette.TextPrimary, Vector2.zero, new Vector2(210f, 36f), FontStyles.Bold);
            fsRoot.SetActive(false);

            // Right utility buttons: Paytable, Sound, Reset (X)
            UnityEngine.UI.Button paytableBtn = CreateStyledPillButton("PaytableButton", topBar.transform, "PAYTABLE", new Vector2(205f, 76f), new Color(0.75f, 0.72f, 1f, 1f), Palette.AccentGold, 2.8f);
            var payRt = paytableBtn.GetComponent<RectTransform>();
            payRt.anchorMin = new Vector2(1f, 0.5f);
            payRt.anchorMax = new Vector2(1f, 0.5f);
            payRt.pivot = new Vector2(1f, 0.5f);
            payRt.anchoredPosition = new Vector2(-325f, 0f);

            UnityEngine.UI.Button soundBtn = CreateStyledPillButton("SoundButton", topBar.transform, "SFX: ON", new Vector2(175f, 76f), new Color(0.75f, 0.72f, 1f, 1f), Palette.TextPrimary, 2.8f);
            var sndRt = soundBtn.GetComponent<RectTransform>();
            sndRt.anchorMin = new Vector2(1f, 0.5f);
            sndRt.anchorMax = new Vector2(1f, 0.5f);
            sndRt.pivot = new Vector2(1f, 0.5f);
            sndRt.anchoredPosition = new Vector2(-132f, 0f);
            TMP_Text soundLabel = soundBtn.GetComponentInChildren<TMP_Text>();

            UnityEngine.UI.Button resetBtn = CreateSpriteSwapButton(
                "ResetButton", topBar.transform, new Vector2(74f, 74f),
                "slot_machine_buttons-02.png", "Close_Normal", "Close_Hover", "Close_Pressed", "Close_Disabled");
            var rstRt = resetBtn.GetComponent<RectTransform>();
            rstRt.anchorMin = new Vector2(1f, 0.5f);
            rstRt.anchorMax = new Vector2(1f, 0.5f);
            rstRt.pivot = new Vector2(1f, 0.5f);
            rstRt.anchoredPosition = new Vector2(-36f, 0f);

            return (balanceText, fsRoot, fsText, soundLabel, paytableBtn, soundBtn, resetBtn);
        }

        private static (UnityEngine.UI.Button, TMP_Text, UnityEngine.UI.Button, UnityEngine.UI.Button, TMP_Text, UnityEngine.UI.Button, UnityEngine.UI.Button)
            CreateBottomControls(Transform parent)
        {
            GameObject deck = CreateUiObject("BottomControlDeck", parent);
            var deckRt = deck.GetComponent<RectTransform>();
            deckRt.anchorMin = new Vector2(0f, 0f);
            deckRt.anchorMax = new Vector2(1f, 0f);
            deckRt.pivot = new Vector2(0.5f, 0f);
            deckRt.sizeDelta = new Vector2(0f, 130f);
            deckRt.anchoredPosition = new Vector2(0f, 22f);

            // Bet Decrease Arrow
            UnityEngine.UI.Button betDecBtn = CreateSpriteSwapButton(
                "BetDecreaseButton", deck.transform, new Vector2(78f, 78f),
                "slot_machine_buttons-04.png", "Left_Normal", "Left_Hover", "Left_Pressed", "Left_Disabled");
            betDecBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-710f, 0f);

            // Bet Display Box
            GameObject betBox = CreatePanelBox("BetBox", deck.transform, new Vector2(225f, 96f), "slot_machine_Middle_box.png", 2.6f);
            betBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(-555f, 0f);
            CreateTmpLabel("BetCaption", betBox.transform, "BET", 15f, Palette.AccentGold, new Vector2(0f, 18f), new Vector2(160f, 22f), FontStyles.Bold);
            TMP_Text betText = CreateTmpLabel("BetValue", betBox.transform, "50 G", 26f, Palette.TextPrimary, new Vector2(0f, -12f), new Vector2(160f, 34f), FontStyles.Bold);

            // Bet Increase Arrow
            UnityEngine.UI.Button betIncBtn = CreateSpriteSwapButton(
                "BetIncreaseButton", deck.transform, new Vector2(78f, 78f),
                "slot_machine_buttons-03.png", "Right_Normal", "Right_Hover", "Right_Pressed", "Right_Disabled");
            betIncBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-395f, 0f);

            // Max Bet Button
            UnityEngine.UI.Button maxBetBtn = CreateStyledPillButton("MaxBetButton", deck.transform, "MAX", new Vector2(130f, 82f), new Color(0.75f, 0.72f, 1f, 1f), Palette.AccentGold, 2.8f);
            maxBetBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-275f, 0f);

            // Center Status Banner
            GameObject statusBox = CreatePanelBox("StatusBanner", deck.transform, new Vector2(580f, 102f), "slot_machine_Middle_box.png", 2.6f);
            statusBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(90f, 0f);
            TMP_Text statusText = CreateTmpLabel("StatusText", statusBox.transform, "PULL LEVER OR PRESS SPIN", 22f, Palette.TextPrimary, Vector2.zero, new Vector2(490f, 56f), FontStyles.Bold);

            // Double Up 2x Button (hidden unless a win is active)
            UnityEngine.UI.Button doubleUpBtn = CreateStyledPillButton("DoubleUpButton", deck.transform, "2x GAMBLE", new Vector2(195f, 88f), new Color(1f, 0.72f, 0.35f, 1f), Palette.TextPrimary, 2.6f);
            doubleUpBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(490f, 0f);
            doubleUpBtn.gameObject.SetActive(false);

            // Main SPIN Button
            UnityEngine.UI.Button spinBtn = CreateStyledPillButton("SpinButton", deck.transform, "SPIN", new Vector2(235f, 98f), new Color(0.35f, 1f, 0.65f, 1f), Palette.TextPrimary, 2.5f);
            spinBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(725f, 0f);
            TMP_Text spinLabel = spinBtn.GetComponentInChildren<TMP_Text>();
            spinLabel.fontSize = 32f;
            spinLabel.outlineWidth = 0.22f;
            spinLabel.outlineColor = Color.black;

            return (betDecBtn, betText, betIncBtn, maxBetBtn, statusText, spinBtn, doubleUpBtn);
        }

        private static TMP_Text CreateFloatingWinText(Transform cabinetTransform)
        {
            TMP_Text txt = CreateTmpLabel("FloatingWinBanner", cabinetTransform, "+500 G", 48f, Palette.AccentGold, new Vector2(4.5f, -39.5f), new Vector2(520f, 140f), FontStyles.Bold);
            txt.outlineWidth = 0.25f;
            txt.outlineColor = Color.black;
            txt.gameObject.SetActive(false);
            return txt;
        }

        private static PaytableModalView CreatePaytableModal(Transform parent)
        {
            GameObject backdrop = CreateModalBackdrop("PaytableModal", parent);
            GameObject panel = CreatePanelBox("PaytableCard", backdrop.transform, new Vector2(1140f, 660f), "popup.png", 1.6f);

            CreateTmpLabel("PaytableTitle", panel.transform, "PAYTABLE & BONUS RULES", 38f, Palette.AccentGold, new Vector2(0f, 245f), new Vector2(820f, 54f), FontStyles.Bold);

            UnityEngine.UI.Button closeBtn = CreateSpriteSwapButton(
                "ClosePaytableButton", panel.transform, new Vector2(74f, 74f),
                "slot_machine_buttons-02.png", "Close_Normal", "Close_Hover", "Close_Pressed", "Close_Disabled");
            closeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(490f, 248f);

            var icons = new UnityEngine.UI.Image[4];
            var labels = new TMP_Text[4];

            for (int i = 0; i < 4; i++)
            {
                float y = 135f - (i * 88f);
                GameObject row = CreateUiObject($"PaytableRow_{i}", panel.transform);
                var rowRt = row.GetComponent<RectTransform>();
                rowRt.sizeDelta = new Vector2(960f, 76f);
                rowRt.anchoredPosition = new Vector2(0f, y);
                var rowBg = row.AddComponent<UnityEngine.UI.Image>();
                rowBg.color = new Color(0.06f, 0.05f, 0.16f, 0.65f);
                rowBg.raycastTarget = false;

                GameObject iconGo = CreateUiObject("Icon", row.transform);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.sizeDelta = new Vector2(64f, 64f);
                iconRt.anchoredPosition = new Vector2(-415f, 0f);
                icons[i] = iconGo.AddComponent<UnityEngine.UI.Image>();
                icons[i].preserveAspect = true;
                icons[i].raycastTarget = false;

                labels[i] = CreateTmpLabel("RuleText", row.transform, "Symbol Rule", 19.5f, Palette.TextPrimary, new Vector2(54f, 0f), new Vector2(860f, 54f), FontStyles.Bold);
                labels[i].alignment = TextAlignmentOptions.Left;
            }

            TMP_Text footer = CreateTmpLabel("PaytableFooter", panel.transform, "RTP & Session Stats", 20f, Palette.TextMuted, new Vector2(0f, -225f), new Vector2(960f, 72f), FontStyles.Normal);

            var view = backdrop.AddComponent<PaytableModalView>();
            view.ConfigureForSetup(null, backdrop, closeBtn, icons, labels, footer);
            backdrop.SetActive(false);
            return view;
        }

        private static PromptModalView CreatePromptModal(Transform parent)
        {
            GameObject backdrop = CreateModalBackdrop("PromptModal", parent);
            GameObject panel = CreatePanelBox("PromptCard", backdrop.transform, new Vector2(920f, 470f), "popup.png", 1.6f);

            TMP_Text title = CreateTmpLabel("PromptTitle", panel.transform, "CONFIRM", 36f, Palette.AccentGold, new Vector2(0f, 140f), new Vector2(760f, 52f), FontStyles.Bold);
            TMP_Text body = CreateTmpLabel("PromptBody", panel.transform, "Confirm action?", 26f, Palette.TextPrimary, new Vector2(0f, 24f), new Vector2(760f, 120f), FontStyles.Normal);

            UnityEngine.UI.Button yesBtn = CreateSpriteSwapButton(
                "YesButton", panel.transform, new Vector2(240f, 92f),
                "Yes_No_Btn.png", "Yes_Normal", "Yes_Hover", "Yes_Pressed", "Yes_Normal");
            yesBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-155f, -125f);

            UnityEngine.UI.Button noBtn = CreateSpriteSwapButton(
                "NoButton", panel.transform, new Vector2(240f, 92f),
                "Yes_No_Btn.png", "No_Normal", "No_Hover", "No_Pressed", "No_Normal");
            noBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(155f, -125f);

            var view = backdrop.AddComponent<PromptModalView>();
            view.ConfigureForSetup(null, backdrop, title, body, yesBtn, noBtn);
            backdrop.SetActive(false);
            return view;
        }

        private static void WireModalControllerRefs(PaytableModalView paytable, PromptModalView prompt, SlotMachineController controller)
        {
            var paySo = new SerializedObject(paytable);
            paySo.FindProperty("_controller").objectReferenceValue = controller;
            paySo.ApplyModifiedPropertiesWithoutUndo();

            var promptSo = new SerializedObject(prompt);
            promptSo.FindProperty("_controller").objectReferenceValue = controller;
            promptSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateModalBackdrop(string name, Transform parent)
        {
            GameObject backdrop = CreateUiObject(name, parent);
            StretchFull(backdrop.GetComponent<RectTransform>());
            var dim = backdrop.AddComponent<UnityEngine.UI.Image>();
            dim.color = new Color(0.03f, 0.02f, 0.09f, 0.78f);
            dim.raycastTarget = true;
            return backdrop;
        }

        private static GameObject CreatePanelBox(string name, Transform parent, Vector2 size, string spriteFile, float ppuMultiplier = 1f)
        {
            GameObject go = CreateUiObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = LoadSprite(spriteFile);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.raycastTarget = false;
            return go;
        }

        private static UnityEngine.UI.Button CreateStyledPillButton(
            string name, Transform parent, string label, Vector2 size, Color fillColor, Color textColor, float ppuMultiplier = 2.6f)
        {
            GameObject go = CreateUiObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = LoadSprite("slot_machine_Middle_box.png");
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = fillColor;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.65f);
            btn.colors = colors;

            CreateTmpLabel("Label", go.transform, label, 24f, textColor, Vector2.zero, size - new Vector2(20f, 12f), FontStyles.Bold);
            return btn;
        }

        private static UnityEngine.UI.Button CreateSpriteSwapButton(
            string name, Transform parent, Vector2 size, string sheetFile,
            string normalName, string hoverName, string pressedName, string disabledName)
        {
            GameObject go = CreateUiObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = LoadSubSprite(sheetFile, normalName);
            img.preserveAspect = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = LoadSubSprite(sheetFile, hoverName),
                pressedSprite = LoadSubSprite(sheetFile, pressedName),
                disabledSprite = LoadSubSprite(sheetFile, disabledName)
            };

            return btn;
        }

        private static TMP_Text CreateTmpLabel(
            string name, Transform parent, string text, float fontSize, Color color,
            Vector2 anchoredPos, Vector2 size, FontStyles style)
        {
            GameObject go = CreateUiObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetBuildSettingsScene()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/{fileName}");
        }

        private static Sprite LoadSubSprite(string fileName, string spriteName)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath($"{SpritesDir}/{fileName}");
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s && s.name == spriteName)
                {
                    return s;
                }
            }
            return null;
        }

        private static AudioClip LoadClip(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundsDir}/{fileName}");
        }
    }
}
