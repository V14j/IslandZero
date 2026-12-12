using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IslandZero.Editor
{
    public class IslandZeroGenerator : EditorWindow
    {
        [MenuItem("Island Zero/Generate Game")]
        public static void GenerateGame()
        {
            var window = GetWindow<IslandZeroGenerator>();
            window.titleContent = new GUIContent("Island Zero Generator");
            window.Show();
        }

        void OnGUI()
        {
            GUILayout.Label("Island Zero - Game Generator", EditorStyles.boldLabel);
            GUILayout.Space(10);

            EditorGUILayout.HelpBox(
                "This will create a complete playable Island Zero scene with:\n" +
                "• First-person player controller (WASD, mouse look, sprint, jump)\n" +
                "• Procedural 250x250m tropical island terrain\n" +
                "• Trees, rocks, bushes, ocean, lake\n" +
                "• Abandoned camp, ancient ruins, supply cave, seed shrine\n" +
                "• 10 glowing seeds to collect\n" +
                "• 5 aircraft repair parts\n" +
                "• Aircraft repair station\n" +
                "• Connected exploration trails\n" +
                "• Inventory & objective UI\n" +
                "• Victory screen",
                MessageType.Info
            );

            GUILayout.Space(10);

            if (GUILayout.Button("Generate Complete Game Scene", GUILayout.Height(40)))
            {
                GenerateCompleteScene();
                Close();
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Generate Only Island (No Player/UI)", GUILayout.Height(30)))
            {
                GenerateIslandOnly();
                Close();
            }
        }

        static void GenerateCompleteScene()
        {
            string scenePath = "Assets/IslandZero/Scenes/IslandZero_Game.unity";

            // PRE-GENERATION VALIDATION
            if (!ValidatePreGeneration())
            {
                EditorUtility.DisplayDialog("Island Zero - Validation Failed",
                    "Pre-generation validation failed. Check Console for details.", "OK");
                return;
            }

            // Create new scene
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Setup URP rendering
            SetupURP();

            // Register required tags
            IslandZeroTagManager.EnsureTagsAndLayers();

            // Create GameManager
            CreateGameManager();

            // Create Player
            CreatePlayer();

            // Create Island Generator
            CreateIslandGenerator();

            // Create UI
            CreateUI();

            // Create Lighting
            CreateLighting();

            // Save scene
            Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
            EditorSceneManager.SaveScene(newScene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[IslandZero] Complete game scene generated at: {scenePath}");
            EditorUtility.DisplayDialog("Island Zero", "Game scene generated successfully!\n\nOpen Assets/IslandZero/Scenes/IslandZero_Game.unity and press Play.", "OK");
        }

        static void GenerateIslandOnly()
        {
            string scenePath = "Assets/IslandZero/Scenes/IslandZero_IslandOnly.unity";

            if (!ValidatePreGeneration())
            {
                EditorUtility.DisplayDialog("Island Zero - Validation Failed",
                    "Pre-generation validation failed. Check Console for details.", "OK");
                return;
            }

            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupURP();
            IslandZeroTagManager.EnsureTagsAndLayers();
            CreateIslandGenerator();
            CreateLighting();

            Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
            EditorSceneManager.SaveScene(newScene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[IslandZero] Island-only scene generated at: {scenePath}");
        }

        static bool ValidatePreGeneration()
        {
            bool allOk = true;

            Debug.Log("[IslandZero] Starting pre-generation validation...");

            // 1. Validate tags - register them if missing
            Debug.Log("[IslandZero] Checking tags...");
            IslandZeroTagManager.EnsureTagsAndLayers();
            if (!IslandZeroTagManager.ValidateTags())
            {
                Debug.LogError("[IslandZero] Tag validation failed - some tags missing after registration.");
                allOk = false;
            }
            else
            {
                Debug.Log("[IslandZero] ✓ Tags validated.");
            }

            // 2. Validate shaders
            Debug.Log("[IslandZero] Checking shaders...");
            if (!IslandZeroMaterials.ValidateShaders())
            {
                Debug.LogError("[IslandZero] Shader validation failed - some URP shaders missing.");
                allOk = false;
            }
            else
            {
                Debug.Log("[IslandZero] ✓ Shaders validated.");
            }

            // 3. Validate Input System
            var inputActions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if (inputActions == null)
            {
                Debug.LogWarning("[IslandZero] InputSystem_Actions.inputactions not found. PlayerInput will use default actions.");
            }
            else
            {
                Debug.Log("[IslandZero] ✓ Input System actions found.");
            }

            // 4. Validate assembly references
            string asmDefPath = "Assets/IslandZero/Scripts/IslandZero.asmdef";
            if (!AssetDatabase.LoadAssetAtPath<TextAsset>(asmDefPath))
            {
                Debug.LogError($"[IslandZero] Assembly definition not found at {asmDefPath}!");
                allOk = false;
            }
            else
            {
                Debug.Log("[IslandZero] ✓ Assembly definitions found.");
            }

            // 5. Validate required scripts exist
            var playerControllerType = System.Type.GetType("IslandZero.PlayerController, IslandZero");
            if (playerControllerType == null)
            {
                Debug.LogError("[IslandZero] PlayerController type not found!");
                allOk = false;
            }
            else
            {
                Debug.Log("[IslandZero] ✓ PlayerController script found.");
            }

            var islandGeneratorType = System.Type.GetType("IslandZero.IslandGenerator, IslandZero");
            if (islandGeneratorType == null)
            {
                Debug.LogError("[IslandZero] IslandGenerator type not found!");
                allOk = false;
            }
            else
            {
                Debug.Log("[IslandZero] ✓ IslandGenerator script found.");
            }

            var gameManagerType = System.Type.GetType("IslandZero.GameManager, IslandZero");
            if (gameManagerType == null)
            {
                Debug.LogError("[IslandZero] GameManager type not found!");
                allOk = false;
            }
            else
            {
                Debug.Log("[IslandZero] ✓ GameManager script found.");
            }

            Debug.Log(allOk ? "[IslandZero] All pre-generation checks PASSED." : "[IslandZero] Pre-generation checks FAILED - see errors above.");
            return allOk;
        }

        static void SetupURP()
        {
            // Find URP asset in project (not just Resources)
            string[] urpAssetGuids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            UniversalRenderPipelineAsset urpAsset = null;

            foreach (var guid in urpAssetGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset != null)
                {
                    urpAsset = asset;
                    Debug.Log($"[IslandZero] Found URP asset: {path}");
                    break;
                }
            }

            // Fallback to Resources
            if (urpAsset == null)
            {
                urpAsset = Resources.Load<UniversalRenderPipelineAsset>("URP-HighFidelity");
            }
            if (urpAsset == null)
            {
                urpAsset = Resources.Load<UniversalRenderPipelineAsset>("UniversalRenderPipelineAsset");
            }

            if (urpAsset != null)
            {
                GraphicsSettings.defaultRenderPipeline = urpAsset;
                Debug.Log($"[IslandZero] URP pipeline assigned: {urpAsset.name}");
            }
            else
            {
                Debug.LogWarning("[IslandZero] No URP asset found! Rendering may not work correctly.");
            }
        }

        static void CreateGameManager()
        {
            var go = GameObject.Find("GameManager");
            if (go == null)
                go = new GameObject("GameManager");
            var manager = go.GetComponent<GameManager>();
            if (manager == null)
                manager = go.AddComponent<GameManager>();
        }

        static void CreatePlayer()
        {
            var player = GameObject.Find("Player");
            if (player == null)
                player = new GameObject("Player");
            player.tag = "Player";
            player.layer = LayerMask.NameToLayer("Default");

            // CharacterController
            var controller = player.GetComponent<CharacterController>();
            if (controller == null)
                controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0, 0.9f, 0);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 45f;

            // PlayerController script
            var pc = player.GetComponent<PlayerController>();
            if (pc == null)
                pc = player.AddComponent<PlayerController>();

            // PlayerInput - RequireComponent on PlayerController adds it automatically
            var input = player.GetComponent<PlayerInput>();
            if (input == null)
                input = player.AddComponent<PlayerInput>();

            var inputActions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if (inputActions != null)
            {
                input.actions = inputActions;
                input.defaultActionMap = "Player";
            }
            else
            {
                Debug.LogWarning("[IslandZero] InputSystem_Actions.inputactions not found at Assets/InputSystem_Actions.inputactions. PlayerInput will use default actions.");
            }

            // Camera
            var camObj = new GameObject("PlayerCamera");
            camObj.transform.parent = player.transform;
            camObj.transform.localPosition = new Vector3(0, 1.6f, 0);
            camObj.transform.localRotation = Quaternion.identity;
            var cam = camObj.GetComponent<Camera>();
            if (cam == null)
                cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = -1; // Everything
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.targetDisplay = 0;

            // AudioListener
            var audioListener = camObj.GetComponent<AudioListener>();
            if (audioListener == null)
                camObj.AddComponent<AudioListener>();

            // Set camera reference on PlayerController
            var cameraTransform = camObj.transform;
            typeof(PlayerController).GetField("cameraTransform", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(pc, cameraTransform);

            // Position player at spawn point (will be adjusted after terrain generates)
            player.transform.position = new Vector3(0, 60, 0);
        }

        static void CreateIslandGenerator()
        {
            // Find or create Island object
            var island = GameObject.Find("Island");
            if (island == null)
                island = new GameObject("Island");

            var generator = island.GetComponent<IslandGenerator>();
            if (generator == null)
                generator = island.AddComponent<IslandGenerator>();

            // Assign prefabs created via PlaceholderCreator
            generator.TreePrefab = PlaceholderCreator.CreateTree();
            generator.RockPrefab = PlaceholderCreator.CreateRock();
            generator.BushPrefab = PlaceholderCreator.CreateBush();
            generator.SeedPrefab = PlaceholderCreator.CreateGlowingSeed();

            // New POI prefabs for expanded map
            generator.CampStructurePrefab = PlaceholderCreator.CreateCampStructure();
            generator.AncientRuinPrefab = PlaceholderCreator.CreateAncientRuin();
            generator.SupplyCavePrefab = PlaceholderCreator.CreateSupplyCave();
            generator.SeedShrinePrefab = PlaceholderCreator.CreateSeedShrine();
            generator.LakePrefab = PlaceholderCreator.CreateLake();

            // Create aircraft part prefabs for each type
            var partPrefabs = new GameObject[5];
            AircraftPartType[] types = System.Enum.GetValues(typeof(AircraftPartType)) as AircraftPartType[];
            for (int i = 0; i < types.Length; i++)
            {
                partPrefabs[i] = PlaceholderCreator.CreateAircraftPart(types[i]);
            }
            generator.AircraftPartPrefab = partPrefabs[0];

            generator.AircraftStationPrefab = PlaceholderCreator.CreateAircraftStation();
            generator.PathPrefab = PlaceholderCreator.CreatePathMarker();

            // Generate the island immediately
            generator.GenerateIsland();

            // Clean up temporary prefab objects from scene (they're instantiated by generator)
            foreach (var prefab in partPrefabs)
            {
                if (prefab != null && prefab.scene.IsValid())
                    SafeDestroy(prefab);
            }
            SafeDestroyIfSceneObject(generator.TreePrefab);
            SafeDestroyIfSceneObject(generator.RockPrefab);
            SafeDestroyIfSceneObject(generator.BushPrefab);
            SafeDestroyIfSceneObject(generator.SeedPrefab);
            SafeDestroyIfSceneObject(generator.CampStructurePrefab);
            SafeDestroyIfSceneObject(generator.AncientRuinPrefab);
            SafeDestroyIfSceneObject(generator.SupplyCavePrefab);
            SafeDestroyIfSceneObject(generator.SeedShrinePrefab);
            SafeDestroyIfSceneObject(generator.LakePrefab);
            SafeDestroyIfSceneObject(generator.AircraftStationPrefab);
            SafeDestroyIfSceneObject(generator.PathPrefab);

            // Reposition player at landing area (near aircraft)
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var terrain = GameObject.Find("IslandTerrain")?.GetComponent<Terrain>();
                var islandGenerator = GameObject.Find("Island")?.GetComponent<IslandGenerator>();
                if (terrain != null && islandGenerator != null)
                {
                    // Spawn at landing area center (where aircraft is) - use public property
                    Vector3 landingWorld = islandGenerator.LandingAreaCenter + terrain.transform.position;
                    float height = terrain.SampleHeight(landingWorld) + 10f;
                    player.transform.position = new Vector3(landingWorld.x, height, landingWorld.z);
                    Debug.Log($"[IslandZero] Player spawned at landing area: {player.transform.position}");
                }
                else if (terrain != null)
                {
                    // Fallback to island center
                    float height = terrain.SampleHeight(new Vector3(0, 0, 0)) + 10f;
                    player.transform.position = new Vector3(0, height, 0);
                    Debug.LogWarning($"[IslandZero] Generator not found, spawned at island center: {player.transform.position}");
                }
            }
        }

        /// <summary>
        /// Safely destroys an object in Edit Mode using DestroyImmediate.
        /// </summary>
        static void SafeDestroy(Object obj)
        {
            if (obj != null)
            {
#if UNITY_EDITOR
                UnityEngine.Object.DestroyImmediate(obj);
#else
                Destroy(obj);
#endif
            }
        }

        /// <summary>
        /// Destroys object only if it's a scene object (not a persistent asset).
        /// </summary>
        static void SafeDestroyIfSceneObject(GameObject obj)
        {
            if (obj != null && obj.scene.IsValid())
            {
#if UNITY_EDITOR
                UnityEngine.Object.DestroyImmediate(obj);
#else
                Destroy(obj);
#endif
            }
        }

        /// <summary>
        /// Destroys object only if it's a scene object (not a persistent asset).
        /// </summary>
        static void SafeDestroyIfSceneObject(Component obj)
        {
            if (obj != null && obj.gameObject.scene.IsValid())
            {
#if UNITY_EDITOR
                UnityEngine.Object.DestroyImmediate(obj);
#else
                Destroy(obj);
#endif
            }
        }

        static void CreateUI()
        {
            // Find or create canvas
            var canvasObj = GameObject.Find("HUD_Canvas");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("HUD_Canvas");
                canvasObj.layer = LayerMask.NameToLayer("UI");
                var canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 0;

                var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // Seed counter (top-left)
            var seedCounter = canvasObj.transform.Find("SeedCounter");
            if (seedCounter == null)
                seedCounter = CreateTextUI(canvasObj.transform, "SeedCounter", "Seeds: 0/10", new Vector2(-800, 480), new Vector2(300, 50), 24, TextAnchor.MiddleLeft, Color.white).transform;

            // Part status panel (top-right)
            var partPanel = canvasObj.transform.Find("PartStatusPanel");
            if (partPanel == null)
            {
                var partPanelObj = new GameObject("PartStatusPanel");
                partPanelObj.transform.parent = canvasObj.transform;
                partPanelObj.transform.localPosition = new Vector3(500, 480, 0);
                var panelLayout = partPanelObj.AddComponent<VerticalLayoutGroup>();
                panelLayout.spacing = 5;
                panelLayout.padding = new RectOffset(10, 10, 10, 10);

                var partPanelBg = partPanelObj.AddComponent<Image>();
                partPanelBg.color = new Color(0, 0, 0, 0.5f);
                partPanel = partPanelObj.transform;
            }

            string[] partNames = { "Engine", "Propeller", "Fuel Tank", "Navigation", "Landing Gear" };
            Text[] partTexts = new Text[5];

            for (int i = 0; i < 5; i++)
            {
                var textObj = partPanel.Find($"Part_{partNames[i]}");
                if (textObj == null)
                    textObj = CreateTextUI(partPanel, $"Part_{partNames[i]}", $"{partNames[i]}: ✗", Vector2.zero, new Vector2(250, 30), 18, TextAnchor.MiddleLeft, Color.red).transform;
                partTexts[i] = textObj.GetComponent<Text>();
            }

            // Objective text (top-center)
            var objText = canvasObj.transform.Find("ObjectiveText");
            if (objText == null)
                objText = CreateTextUI(canvasObj.transform, "ObjectiveText", "Find 5 aircraft parts and 10 glowing seeds.", new Vector2(0, 420), new Vector2(800, 40), 20, TextAnchor.MiddleCenter, Color.white).transform;
            objText.GetComponent<Text>().color = Color.white;

            // Message panel (center)
            var msgPanel = canvasObj.transform.Find("MessagePanel");
            if (msgPanel == null)
            {
                var msgPanelObj = new GameObject("MessagePanel");
                msgPanelObj.transform.parent = canvasObj.transform;
                msgPanelObj.transform.localPosition = Vector3.zero;
                msgPanelObj.SetActive(false);
                var msgBg = msgPanelObj.AddComponent<Image>();
                msgBg.color = new Color(0, 0, 0, 0.8f);
                var msgLayout = msgPanelObj.AddComponent<VerticalLayoutGroup>();
                msgLayout.childAlignment = TextAnchor.MiddleCenter;
                msgLayout.padding = new RectOffset(20, 20, 20, 20);
                msgPanel = msgPanelObj.transform;
            }

            var msgText = msgPanel.Find("MessageText");
            if (msgText == null)
                msgText = CreateTextUI(msgPanel, "MessageText", "", Vector2.zero, new Vector2(500, 100), 28, TextAnchor.MiddleCenter, Color.yellow).transform;

            // Victory screen
            var victoryScreen = canvasObj.transform.Find("VictoryScreen");
            if (victoryScreen == null)
            {
                var victoryScreenObj = new GameObject("VictoryScreen");
                victoryScreenObj.transform.parent = canvasObj.transform;
                victoryScreenObj.transform.localPosition = Vector3.zero;
                victoryScreenObj.SetActive(false);

                var victoryBg = victoryScreenObj.AddComponent<Image>();
                victoryBg.color = new Color(0, 0, 0, 0.9f);

                var victoryLayout = victoryScreenObj.AddComponent<VerticalLayoutGroup>();
                victoryLayout.childAlignment = TextAnchor.MiddleCenter;
                victoryLayout.spacing = 20;
                victoryLayout.padding = new RectOffset(40, 40, 40, 40);
                victoryScreen = victoryScreenObj.transform;
            }

            var victoryTitle = victoryScreen.Find("VictoryTitle");
            if (victoryTitle == null)
                CreateTextUI(victoryScreen, "VictoryTitle", "AIRCRAFT REPAIRED!", Vector2.zero, new Vector2(600, 80), 48, TextAnchor.MiddleCenter, Color.green);

            var victoryTimeText = victoryScreen.Find("VictoryTime");
            if (victoryTimeText == null)
                victoryTimeText = CreateTextUI(victoryScreen, "VictoryTime", "Time: 00:00\nSeeds Found: 0/10", Vector2.zero, new Vector2(600, 100), 28, TextAnchor.MiddleCenter, Color.white).transform;

            var restartBtn = victoryScreen.Find("RestartButton");
            if (restartBtn == null)
                restartBtn = CreateButtonUI(victoryScreen, "RestartButton", "Play Again", new Vector2(0, -50), new Vector2(200, 50)).transform;

            var quitBtn = victoryScreen.Find("QuitButton");
            if (quitBtn == null)
                quitBtn = CreateButtonUI(victoryScreen, "QuitButton", "Quit to Menu", new Vector2(0, -120), new Vector2(200, 50)).transform;

            // Assign UI references to GameManager
            var manager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
            if (manager != null)
            {
                typeof(GameManager).GetField("hudCanvas", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, canvasObj);
                typeof(GameManager).GetField("seedCountText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, seedCounter.GetComponent<Text>());
                typeof(GameManager).GetField("partStatusTexts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, partTexts);
                typeof(GameManager).GetField("objectiveText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, objText.GetComponent<Text>());
                typeof(GameManager).GetField("messagePanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, msgPanel.gameObject);
                typeof(GameManager).GetField("messageText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, msgText.GetComponent<Text>());
                typeof(GameManager).GetField("victoryScreen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, victoryScreen.gameObject);
                typeof(GameManager).GetField("victoryTimeText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, victoryTimeText.GetComponent<Text>());
                typeof(GameManager).GetField("victoryRestartButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, restartBtn.GetComponent<Button>());
                typeof(GameManager).GetField("victoryQuitButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(manager, quitBtn.GetComponent<Button>());
            }
        }

        static GameObject CreateTextUI(Transform parent, string name, string text, Vector2 anchoredPos, Vector2 size, int fontSize, TextAnchor alignment, Color color)
        {
            var obj = new GameObject(name);
            obj.transform.parent = parent;
            var rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var txt = obj.AddComponent<Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;

            var outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.8f);
            outline.effectDistance = new Vector2(1, -1);

            return obj;
        }

        static GameObject CreateButtonUI(Transform parent, string name, string text, Vector2 anchoredPos, Vector2 size)
        {
            var obj = new GameObject(name);
            obj.transform.parent = parent;
            var rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var img = obj.AddComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.3f, 0.9f);

            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = new Color(0.2f, 0.2f, 0.3f);
            colors.highlightedColor = new Color(0.3f, 0.3f, 0.45f);
            colors.pressedColor = new Color(0.15f, 0.15f, 0.25f);
            btn.colors = colors;

            var txtObj = new GameObject("Text");
            txtObj.transform.parent = obj.transform;
            var txtRect = txtObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            var txt = txtObj.AddComponent<Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 24;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;

            return obj;
        }

        static void CreateLighting()
        {
            // Sun
            var sunObj = GameObject.Find("Sun");
            if (sunObj == null)
            {
                sunObj = new GameObject("Sun");
            }
            var sun = sunObj.GetComponent<Light>();
            if (sun == null)
                sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sunObj.transform.rotation = Quaternion.Euler(50, -30, 0);

            // Ambient
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.6f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.35f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.2f);
            RenderSettings.ambientIntensity = 1f;

            // Fog - tropical atmosphere
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.5f, 0.65f, 0.85f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0008f;

            // Skybox - try URP skybox first, fallback to procedural sky sphere
            var skyboxMat = IslandZeroMaterials.CreateSkyboxCubemapMaterial();
            if (skyboxMat != null)
            {
                RenderSettings.skybox = skyboxMat;
            }
            else
            {
                // Create procedural sky sphere as fallback
                var skySphere = IslandZeroMaterials.CreateProceduralSkySphere();
                if (skySphere != null)
                {
                    // Set camera to not clear skybox (sky sphere will be rendered)
                    var cam = GameObject.Find("PlayerCamera")?.GetComponent<Camera>();
                    if (cam != null)
                    {
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0.5f, 0.7f, 0.9f);
                    }
                    Debug.Log("[IslandZero] Using procedural sky sphere fallback.");
                }
                else
                {
                    // Last resort: solid color background
                    var cam = GameObject.Find("PlayerCamera")?.GetComponent<Camera>();
                    if (cam != null)
                    {
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0.5f, 0.7f, 0.9f);
                    }
                    Debug.LogWarning("[IslandZero] Using solid color background fallback.");
                }
            }
        }
    }
}