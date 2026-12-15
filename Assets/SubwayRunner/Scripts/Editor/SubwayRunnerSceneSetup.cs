using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SubwayRunner
{
    public static class SubwayRunnerSceneSetup
    {
        private const string RootFolder = "Assets/SubwayRunner";
        private const string ScenesFolder = RootFolder + "/Scenes";
        private const string PrefabsFolder = RootFolder + "/Prefabs";
        private const string MaterialsFolder = RootFolder + "/Materials";
        private const string ScenePath = ScenesFolder + "/SubwayRunner.unity";

        [MenuItem("Game/Create Subway Runner Scene (New Scene)")]
        public static void CreateSubwayRunnerScene()
        {
            EnsureFolders();

            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 1. Create Materials
            Material trackMat = CreateOrUpdateMaterial("TrackMat", new Color(0.18f, 0.19f, 0.22f));
            Material laneLineMat = CreateOrUpdateMaterial("LaneLineMat", new Color(0.82f, 0.82f, 0.85f));
            Material playerMat = CreateOrUpdateMaterial("PlayerMat", new Color(0.10f, 0.72f, 0.96f));
            Material fullBlockMat = CreateOrUpdateMaterial("FullBlockMat", new Color(0.85f, 0.18f, 0.18f));
            Material lowHurdleMat = CreateOrUpdateMaterial("LowHurdleMat", new Color(0.95f, 0.50f, 0.10f));
            Material highBarrierMat = CreateOrUpdateMaterial("HighBarrierMat", new Color(0.60f, 0.22f, 0.85f));
            Material coinMat = CreateOrUpdateMaterial("CoinMat", new Color(1.00f, 0.82f, 0.15f));

            // 2. Create Prefabs
            TrackSegment segmentPrefab = CreateTrackSegmentPrefab(trackMat, laneLineMat);
            GameObject fullBlockPrefab = CreateFullBlockPrefab(fullBlockMat);
            GameObject lowHurdlePrefab = CreateLowHurdlePrefab(lowHurdleMat);
            GameObject highBarrierPrefab = CreateHighBarrierPrefab(highBarrierMat);
            GameObject coinPrefab = CreateCoinPrefab(coinMat);

            // 3. Configure Directional Light
            SetupDirectionalLight();

            // 4. Create Player
            RunnerPlayerController player = CreatePlayer(playerMat);

            // 5. Configure Main Camera
            SetupMainCamera(player.transform);

            // 6. Create TrackGenerator
            TrackGenerator trackGenerator = CreateTrackGenerator(
                player.transform,
                segmentPrefab,
                fullBlockPrefab,
                lowHurdlePrefab,
                highBarrierPrefab,
                coinPrefab
            );

            // 7. Create UI (Canvas, EventSystem, Panels) & Managers
            RunnerUIManager uiManager = CreateUIAndUIManager();
            CreateGameManager(player, trackGenerator, uiManager);

            // 8. Save Scene & Assets
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.SaveScene(newScene, ScenePath);

            Debug.Log("[SubwayRunner] Scene created and saved successfully at: " + ScenePath);
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "SubwayRunner");
            EnsureFolder(RootFolder, "Scenes");
            EnsureFolder(RootFolder, "Prefabs");
            EnsureFolder(RootFolder, "Materials");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string fullPath = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static Material CreateOrUpdateMaterial(string matName, Color color)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            bool isSrp = GraphicsSettings.currentRenderPipeline != null
                || QualitySettings.renderPipeline != null
                || GraphicsSettings.defaultRenderPipeline != null;

            Shader shader = isSrp
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");

            if (shader == null && isSrp)
            {
                shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static TrackSegment CreateTrackSegmentPrefab(Material trackMat, Material laneLineMat)
        {
            GameObject root = new GameObject("TrackSegmentPrefab");
            TrackSegment segment = root.AddComponent<TrackSegment>();

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.25f, 15f);
            floor.transform.localScale = new Vector3(9f, 0.5f, 30f);
            floor.GetComponent<Renderer>().sharedMaterial = trackMat;

            CreateLaneStrip(root.transform, "LaneLineLeft", -1.25f, laneLineMat);
            CreateLaneStrip(root.transform, "LaneLineRight", 1.25f, laneLineMat);

            string prefabPath = PrefabsFolder + "/TrackSegmentPrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<TrackSegment>();
        }

        private static void CreateLaneStrip(Transform parent, string stripName, float xPos, Material mat)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = stripName;
            strip.transform.SetParent(parent, false);
            strip.transform.localPosition = new Vector3(xPos, 0.01f, 15f);
            strip.transform.localScale = new Vector3(0.12f, 0.02f, 30f);
            strip.GetComponent<Renderer>().sharedMaterial = mat;

            BoxCollider col = strip.GetComponent<BoxCollider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        private static GameObject CreateFullBlockPrefab(Material mat)
        {
            GameObject root = new GameObject("FullBlockPrefab");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.4f, 0f);
            col.size = new Vector3(2.0f, 2.8f, 4.5f);

            RunnerObstacle obstacle = root.AddComponent<RunnerObstacle>();
            obstacle.SetType(ObstacleType.FullBlock);

            GameObject visual = CreateVisualCube("Visual", root.transform, new Vector3(0f, 1.4f, 0f), new Vector3(2.0f, 2.8f, 4.5f), mat);
            visual.transform.SetParent(root.transform, false);

            string prefabPath = PrefabsFolder + "/FullBlockPrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateLowHurdlePrefab(Material mat)
        {
            GameObject root = new GameObject("LowHurdlePrefab");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(2.0f, 1.0f, 0.6f);

            RunnerObstacle obstacle = root.AddComponent<RunnerObstacle>();
            obstacle.SetType(ObstacleType.LowHurdle);

            CreateVisualCube("Visual", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(2.0f, 1.0f, 0.6f), mat);

            string prefabPath = PrefabsFolder + "/LowHurdlePrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateHighBarrierPrefab(Material mat)
        {
            GameObject root = new GameObject("HighBarrierPrefab");

            // Collider only on the top beam (Y = 1.3 to 2.6) so a sliding player can pass underneath
            BoxCollider topBeamCollider = root.AddComponent<BoxCollider>();
            topBeamCollider.center = new Vector3(0f, 1.95f, 0f);
            topBeamCollider.size = new Vector3(2.2f, 1.3f, 0.5f);

            RunnerObstacle obstacle = root.AddComponent<RunnerObstacle>();
            obstacle.SetType(ObstacleType.HighBarrier);

            CreateVisualCube("LeftPost", root.transform, new Vector3(-1.05f, 1.3f, 0f), new Vector3(0.2f, 2.6f, 0.3f), mat);
            CreateVisualCube("RightPost", root.transform, new Vector3(1.05f, 1.3f, 0f), new Vector3(0.2f, 2.6f, 0.3f), mat);
            CreateVisualCube("TopBar", root.transform, new Vector3(0f, 1.95f, 0f), new Vector3(2.2f, 1.3f, 0.5f), mat);

            string prefabPath = PrefabsFolder + "/HighBarrierPrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateCoinPrefab(Material mat)
        {
            GameObject root = new GameObject("CoinPrefab");
            SphereCollider triggerCol = root.AddComponent<SphereCollider>();
            triggerCol.isTrigger = true;
            triggerCol.radius = 0.5f;

            root.AddComponent<RunnerCoin>();

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.transform.localScale = new Vector3(0.8f, 0.15f, 0.8f);
            visual.GetComponent<Renderer>().sharedMaterial = mat;

            Collider cylinderCol = visual.GetComponent<Collider>();
            if (cylinderCol != null)
            {
                Object.DestroyImmediate(cylinderCol);
            }

            string prefabPath = PrefabsFolder + "/CoinPrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateVisualCube(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPos;
            cube.transform.localScale = localScale;
            cube.GetComponent<Renderer>().sharedMaterial = mat;

            BoxCollider col = cube.GetComponent<BoxCollider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            return cube;
        }

        private static void SetupDirectionalLight()
        {
            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight == null)
            {
                GameObject lightObj = new GameObject("Directional Light");
                dirLight = lightObj.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }

            dirLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            dirLight.intensity = 1.2f;
            dirLight.shadows = LightShadows.Soft;
        }

        private static RunnerPlayerController CreatePlayer(Material playerMat)
        {
            GameObject playerObj = new GameObject("Player");
            playerObj.transform.position = new Vector3(0f, 1f, 0f);

            CharacterController cc = playerObj.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.4f;
            cc.center = Vector3.zero;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "PlayerVisual";
            visual.transform.SetParent(playerObj.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.GetComponent<Renderer>().sharedMaterial = playerMat;

            Collider capsuleCol = visual.GetComponent<Collider>();
            if (capsuleCol != null)
            {
                Object.DestroyImmediate(capsuleCol);
            }

            SwipeInputHandler inputHandler = playerObj.AddComponent<SwipeInputHandler>();
            RunnerPlayerController controller = playerObj.AddComponent<RunnerPlayerController>();

            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("inputHandler").objectReferenceValue = inputHandler;
            so.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static void SetupMainCamera(Transform playerTransform)
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            mainCam.transform.position = new Vector3(0f, 5.5f, -8f);
            mainCam.transform.rotation = Quaternion.Euler(18f, 0f, 0f);

            RunnerCameraFollow camFollow = mainCam.GetComponent<RunnerCameraFollow>();
            if (camFollow == null)
            {
                camFollow = mainCam.gameObject.AddComponent<RunnerCameraFollow>();
            }

            SerializedObject so = new SerializedObject(camFollow);
            so.FindProperty("target").objectReferenceValue = playerTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TrackGenerator CreateTrackGenerator(
            Transform playerTransform,
            TrackSegment segmentPrefab,
            GameObject fullBlockPrefab,
            GameObject lowHurdlePrefab,
            GameObject highBarrierPrefab,
            GameObject coinPrefab)
        {
            GameObject generatorObj = new GameObject("TrackGenerator");
            TrackGenerator generator = generatorObj.AddComponent<TrackGenerator>();

            SerializedObject so = new SerializedObject(generator);
            so.FindProperty("player").objectReferenceValue = playerTransform;
            so.FindProperty("segmentPrefab").objectReferenceValue = segmentPrefab;
            so.FindProperty("fullBlockPrefab").objectReferenceValue = fullBlockPrefab;
            so.FindProperty("lowHurdlePrefab").objectReferenceValue = lowHurdlePrefab;
            so.FindProperty("highBarrierPrefab").objectReferenceValue = highBarrierPrefab;
            so.FindProperty("coinPrefab").objectReferenceValue = coinPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            return generator;
        }

        private static RunnerUIManager CreateUIAndUIManager()
        {
            // Canvas
            GameObject canvasObj = new GameObject("Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // EventSystem
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                eventSystemObj.AddComponent<InputSystemUIInputModule>();
#else
                eventSystemObj.AddComponent<StandaloneInputModule>();
#endif
            }

            // MenuPanel
            GameObject menuPanel = CreateFullStretchPanel("MenuPanel", canvasObj.transform, new Color(0f, 0f, 0f, 0.55f));
            TextMeshProUGUI menuTitleText = CreateTMPText(
                "TitleText", menuPanel.transform, "SUBWAY RUNNER 3D", 72, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(900f, 140f)
            );
            TextMeshProUGUI menuBestScoreText = CreateTMPText(
                "BestScoreText", menuPanel.transform, "REKORD: 0", 48, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(700f, 80f)
            );
            Button playButton = CreateUIButton(
                "PlayButton", menuPanel.transform, "GRAJ", new Color(0.15f, 0.72f, 0.35f),
                new Vector2(0f, -80f), new Vector2(420f, 120f)
            );

            // HudPanel
            GameObject hudPanel = CreateFullStretchPanel("HudPanel", canvasObj.transform, new Color(0f, 0f, 0f, 0f));
            TextMeshProUGUI hudScoreText = CreateTMPText(
                "ScoreText", hudPanel.transform, "WYNIK: 0", 44, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -70f), new Vector2(380f, 80f)
            );
            TextMeshProUGUI hudCoinsText = CreateTMPText(
                "CoinsText", hudPanel.transform, "MONETY: 0", 44, TextAlignmentOptions.TopRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-220f, -70f), new Vector2(380f, 80f)
            );
            hudPanel.SetActive(false);

            // GameOverPanel
            GameObject gameOverPanel = CreateFullStretchPanel("GameOverPanel", canvasObj.transform, new Color(0f, 0f, 0f, 0.72f));
            CreateTMPText(
                "GameOverTitle", gameOverPanel.transform, "KONIEC GRY", 72, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(800f, 120f)
            );
            TextMeshProUGUI gameOverScoreText = CreateTMPText(
                "FinalScoreText", gameOverPanel.transform, "WYNIK: 0", 48, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(700f, 80f)
            );
            TextMeshProUGUI gameOverCoinsText = CreateTMPText(
                "FinalCoinsText", gameOverPanel.transform, "MONETY: 0", 48, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 65f), new Vector2(700f, 80f)
            );
            TextMeshProUGUI gameOverBestScoreText = CreateTMPText(
                "FinalBestScoreText", gameOverPanel.transform, "REKORD: 0", 48, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(700f, 80f)
            );
            Button retryButton = CreateUIButton(
                "RetryButton", gameOverPanel.transform, "ZAGRAJ PONOWNIE", new Color(0.18f, 0.58f, 0.90f),
                new Vector2(0f, -180f), new Vector2(520f, 120f)
            );
            gameOverPanel.SetActive(false);

            // RunnerUIManager
            GameObject uiManagerObj = new GameObject("RunnerUIManager");
            RunnerUIManager uiManager = uiManagerObj.AddComponent<RunnerUIManager>();

            SerializedObject so = new SerializedObject(uiManager);
            so.FindProperty("menuPanel").objectReferenceValue = menuPanel;
            so.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            so.FindProperty("menuTitleText").objectReferenceValue = menuTitleText;
            so.FindProperty("menuBestScoreText").objectReferenceValue = menuBestScoreText;
            so.FindProperty("playButton").objectReferenceValue = playButton;
            so.FindProperty("hudScoreText").objectReferenceValue = hudScoreText;
            so.FindProperty("hudCoinsText").objectReferenceValue = hudCoinsText;
            so.FindProperty("gameOverScoreText").objectReferenceValue = gameOverScoreText;
            so.FindProperty("gameOverCoinsText").objectReferenceValue = gameOverCoinsText;
            so.FindProperty("gameOverBestScoreText").objectReferenceValue = gameOverBestScoreText;
            so.FindProperty("retryButton").objectReferenceValue = retryButton;
            so.ApplyModifiedPropertiesWithoutUndo();

            return uiManager;
        }

        private static GameObject CreateFullStretchPanel(string name, Transform parent, Color bgColor)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);

            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (bgColor.a > 0f)
            {
                Image img = panel.AddComponent<Image>();
                img.color = bgColor;
            }

            return panel;
        }

        private static TextMeshProUGUI CreateTMPText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);

            RectTransform rt = textObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;

            return tmp;
        }

        private static Button CreateUIButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            GameObject buttonObj = new GameObject(name);
            buttonObj.transform.SetParent(parent, false);

            RectTransform rt = buttonObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;

            Image img = buttonObj.AddComponent<Image>();
            img.color = bgColor;

            Button button = buttonObj.AddComponent<Button>();

            CreateTMPText(
                "Label", buttonObj.transform, label, 42, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero
            );

            return button;
        }

        private static void CreateGameManager(
            RunnerPlayerController player,
            TrackGenerator trackGenerator,
            RunnerUIManager uiManager)
        {
            GameObject gmObj = new GameObject("RunnerGameManager");
            RunnerGameManager gm = gmObj.AddComponent<RunnerGameManager>();

            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("trackGenerator").objectReferenceValue = trackGenerator;
            so.FindProperty("uiManager").objectReferenceValue = uiManager;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
