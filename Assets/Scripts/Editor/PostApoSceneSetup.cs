using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PostApoRobot.Editor
{
    /// <summary>
    /// Narzędzie edytora Unity konfigurujące grafiki, tworzące prefaby oraz budujące
    /// gotową do uruchomienia scenę gry Post-Apo Robot z menu: Game/Setup Post-Apo Robot Scene.
    /// </summary>
    public static class PostApoSceneSetup
    {
        private const string PrefabsRootFolder = "Assets/Prefabs";
        private const string PostApoPrefabsFolder = "Assets/Prefabs/PostApo";
        private const string UiSpritesFolder = "Assets/Prefabs/PostApo/UI";
        private const string DefaultSceneSavePath = "Assets/Scenes/robot.unity";

        private const float TileWorldSize = 20f;
        private const float MapExtent = 50f;
        private const float PlayerMoveExtent = 48f;

        [MenuItem("Game/Setup Post-Apo Robot Scene")]
        public static void SetupScene()
        {
            try
            {
                EnsureRobotSceneIsOpen();
                EnsureSortingLayer("Background");
                EnsureSortingLayer("Default");
                EnsureFoldersExist();

                // 1. Konfiguracja importu grafik
                Sprite[] robotSprites = FindAndConfigureSpriteSheet(new[] { "Robot", "robot" });
                Sprite trash1Sprite = FindAndConfigureSprite(
                    new[] { "Trash_1", "trash_1" },
                    isGround: false);
                Sprite trash2Sprite = FindAndConfigureSprite(
                    new[] { "Trash_2", "trash_2" },
                    isGround: false);
                Sprite trash3Sprite = FindAndConfigureSprite(
                    new[] { "Trash_3", "trash_3" },
                    isGround: false);
                Sprite obstacle1Sprite = FindAndConfigureSprite(
                    new[] { "Obstacle_1", "obstacle_1" },
                    isGround: false);
                Sprite obstacle2Sprite = FindAndConfigureSprite(
                    new[] { "Obstacle_2", "obstacle_2" },
                    isGround: false);
                Sprite obstacle3Sprite = FindAndConfigureSprite(
                    new[] { "Obstacle_3", "obstacle_3" },
                    isGround: false);
                Sprite groundSprite = FindAndConfigureSprite(
                    new[] { "PostApoFlatSeamlessGround", "PostApoGround", "postapoground" },
                    isGround: true);

                // Pomocnicze tekstury UI dla joysticka i strzałki radaru
                Sprite joystickBgSprite = EnsureCircleUiSprite(
                    Path.Combine(UiSpritesFolder, "JoystickBg.png"),
                    size: 256,
                    ringOnly: true,
                    color: new Color(1f, 1f, 1f, 0.35f));
                Sprite joystickHandleSprite = EnsureCircleUiSprite(
                    Path.Combine(UiSpritesFolder, "JoystickHandle.png"),
                    size: 128,
                    ringOnly: false,
                    color: new Color(0.95f, 0.72f, 0.25f, 0.9f));
                Sprite radarArrowSprite = EnsureArrowUiSprite(
                    Path.Combine(UiSpritesFolder, "RadarArrow.png"),
                    size: 128);

                // 2. Utworzenie prefabów w Assets/Prefabs/PostApo/
                GameObject groundTilePrefab = CreateOrUpdateGroundPrefab(groundSprite);
                GameObject trash1Prefab = CreateOrUpdateTrashPrefab("Trash_1_Prefab", trash1Sprite);
                GameObject trash2Prefab = CreateOrUpdateTrashPrefab("Trash_2_Prefab", trash2Sprite);
                GameObject trash3Prefab = CreateOrUpdateTrashPrefab("Trash_3_Prefab", trash3Sprite);
                GameObject obstacle1Prefab = CreateOrUpdateObstaclePrefab("Obstacle_1_Prefab", obstacle1Sprite, isHazardous: true);
                GameObject obstacle2Prefab = CreateOrUpdateObstaclePrefab("Obstacle_2_Prefab", obstacle2Sprite, isHazardous: false);
                GameObject obstacle3Prefab = CreateOrUpdateObstaclePrefab("Obstacle_3_Prefab", obstacle3Sprite, isHazardous: false);

                // 3. Zbudowanie hierarchii na aktywnej scenie
                RobotController playerRobot = SetupPlayerRobot(robotSprites);
                SetupMainCamera(playerRobot);
                MapGenerator mapGenerator = SetupMapGenerator(
                    groundTilePrefab,
                    new[] { trash1Prefab, trash2Prefab, trash3Prefab },
                    new[] { obstacle1Prefab, obstacle2Prefab, obstacle3Prefab });

                SetupEventSystem();
                UIManager uiManager = SetupCanvasAndUI(
                    playerRobot,
                    joystickBgSprite,
                    joystickHandleSprite,
                    radarArrowSprite);

                GameManager gameManager = SetupGameManager(playerRobot, mapGenerator, uiManager);

                // Zapisanie prefabów i sceny
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Scene activeScene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(activeScene);
                if (string.IsNullOrEmpty(activeScene.path))
                {
                    EnsureSceneDirectoryExists(DefaultSceneSavePath);
                    EditorSceneManager.SaveScene(activeScene, DefaultSceneSavePath);
                }
                else
                {
                    EditorSceneManager.SaveScene(activeScene);
                }

                EditorUtility.SetDirty(gameManager);
                EditorUtility.SetDirty(uiManager);
                EditorUtility.SetDirty(mapGenerator);
                EditorUtility.SetDirty(playerRobot);

                Debug.Log("[PostApoSceneSetup] Konfiguracja sceny Post-Apo Robot zakończona pomyślnie!");
                EditorUtility.DisplayDialog(
                    "Setup Post-Apo Robot Scene",
                    "Scena oraz prefaby zostały pomyślnie skonfigurowane i zapisane!",
                    "OK");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PostApoSceneSetup] Błąd podczas konfiguracji sceny: {ex}");
                EditorUtility.DisplayDialog("Błąd konfiguracji", ex.Message, "OK");
            }
        }

        // ==========================================
        // 1. Konfiguracja importu grafik
        // ==========================================
        private static void EnsureRobotSceneIsOpen()
        {
            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path == "Assets/Scenes/apple_game.unity" ||
                activeScene.path == "Assets/Scenes/applecatch.unity")
            {
                if (File.Exists(DefaultSceneSavePath))
                {
                    EditorSceneManager.OpenScene(DefaultSceneSavePath, OpenSceneMode.Single);
                }
                else
                {
                    EnsureSceneDirectoryExists(DefaultSceneSavePath);
                    Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(newScene, DefaultSceneSavePath);
                }
            }
        }

        private static Sprite[] FindAndConfigureSpriteSheet(string[] nameCandidates)
        {
            string assetPath = FindTextureAssetPath(nameCandidates);
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogWarning($"[PostApoSceneSetup] Nie znaleziono grafiki dla: {string.Join(", ", nameCandidates)}");
                return Array.Empty<Sprite>();
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Multiple &&
                    importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                if (changed)
                {
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                }
            }

            UnityEngine.Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var sprites = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; i < allAssets.Length; i++)
            {
                if (allAssets[i] is Sprite s)
                {
                    sprites.Add(s);
                }
            }
            return sprites.ToArray();
        }

        private static Sprite FindAndConfigureSprite(string[] nameCandidates, bool isGround)
        {
            string assetPath = FindTextureAssetPath(nameCandidates);
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogWarning($"[PostApoSceneSetup] Nie znaleziono grafiki dla: {string.Join(", ", nameCandidates)}");
                return null;
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;

                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                if (isGround && importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    changed = true;
                }

                if (changed || AssetDatabase.LoadAssetAtPath<Sprite>(assetPath) == null)
                {
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                }
            }

            Sprite loadedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (isGround && loadedSprite != null && importer != null)
            {
                float maxDim = Mathf.Max(loadedSprite.rect.width, loadedSprite.rect.height);
                float targetPpu = maxDim > 0f ? maxDim / TileWorldSize : 51.2f;

                if (!Mathf.Approximately(importer.spritePixelsPerUnit, targetPpu))
                {
                    importer.spritePixelsPerUnit = targetPpu;
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                    loadedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                }
            }

            if (loadedSprite == null)
            {
                Debug.LogWarning($"[PostApoSceneSetup] Nie udało się załadować Sprite'a z '{assetPath}'.");
            }

            return loadedSprite;
        }

        private static string FindTextureAssetPath(string[] nameCandidates)
        {
            string[] searchFolders = { "Assets/Sprites", "Assets/gra robot", "Assets" };
            string[] extensions = { ".png", ".jpg", ".jpeg", ".webp", ".tga", ".psd" };

            foreach (string folder in searchFolders)
            {
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                // Dokładne dopasowanie nazwy
                foreach (string candidate in nameCandidates)
                {
                    foreach (string ext in extensions)
                    {
                        string path = Path.Combine(folder, candidate + ext).Replace('\\', '/');
                        if (File.Exists(path))
                        {
                            return path;
                        }
                    }
                }

                // Dopasowanie bez uwzględniania wielkości liter
                string[] files = Directory.GetFiles(folder, "*.*", SearchOption.TopDirectoryOnly);
                foreach (string file in files)
                {
                    if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string fileNameNoExt = Path.GetFileNameWithoutExtension(file);
                    foreach (string candidate in nameCandidates)
                    {
                        if (string.Equals(fileNameNoExt, candidate, StringComparison.OrdinalIgnoreCase))
                        {
                            return file.Replace('\\', '/');
                        }
                    }
                }
            }

            return null;
        }

        // ==========================================
        // 2. Tworzenie prefabów w Assets/Prefabs/PostApo/
        // ==========================================
        private static GameObject CreateOrUpdateGroundPrefab(Sprite groundSprite)
        {
            string prefabPath = $"{PostApoPrefabsFolder}/GroundTile.prefab";
            GameObject temp = new GameObject("GroundTile");
            try
            {
                SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
                sr.sprite = groundSprite;
                sr.sortingLayerName = "Background";
                sr.sortingOrder = 0;

                if (groundSprite != null)
                {
                    Vector2 spriteSize = groundSprite.bounds.size;
                    if (spriteSize.x > 0.001f && spriteSize.y > 0.001f)
                    {
                        temp.transform.localScale = new Vector3(
                            TileWorldSize / spriteSize.x,
                            TileWorldSize / spriteSize.y,
                            1f);
                    }
                }

                return SavePrefabAsset(temp, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        private static GameObject CreateOrUpdateTrashPrefab(string prefabName, Sprite trashSprite)
        {
            string prefabPath = $"{PostApoPrefabsFolder}/{prefabName}.prefab";
            GameObject temp = new GameObject(prefabName);
            try
            {
                SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
                sr.sprite = trashSprite;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 1;

                ApplyWorldSizeScale(temp.transform, trashSprite, targetWorldWidth: 1.4f);

                CircleCollider2D col = temp.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                FitCircleColliderToSprite(col, trashSprite, radiusFactor: 0.85f);

                temp.AddComponent<TrashItem>();

                return SavePrefabAsset(temp, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        private static GameObject CreateOrUpdateObstaclePrefab(string prefabName, Sprite obstacleSprite, bool isHazardous)
        {
            string prefabPath = $"{PostApoPrefabsFolder}/{prefabName}.prefab";
            GameObject temp = new GameObject(prefabName);
            try
            {
                SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
                sr.sprite = obstacleSprite;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 1;

                ApplyWorldSizeScale(temp.transform, obstacleSprite, targetWorldWidth: 2.2f);

                CircleCollider2D col = temp.AddComponent<CircleCollider2D>();
                col.isTrigger = false;
                FitCircleColliderToSprite(col, obstacleSprite, radiusFactor: 0.8f);

                Obstacle obstacle = temp.AddComponent<Obstacle>();
                obstacle.isHazardous = isHazardous;

                return SavePrefabAsset(temp, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        private static GameObject SavePrefabAsset(GameObject instance, string prefabPath)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            if (prefab != null)
            {
                EditorUtility.SetDirty(prefab);
            }
            return prefab;
        }

        // ==========================================
        // 3. Zbudowanie hierarchii na aktywnej scenie
        // ==========================================
        private static RobotController SetupPlayerRobot(Sprite[] robotSprites)
        {
            Sprite defaultSprite = FindSpriteByName(robotSprites, "robot_down")
                ?? (robotSprites != null && robotSprites.Length > 0 ? robotSprites[0] : null);

            GameObject robotGo = FindOrCreateGameObject("PlayerRobot");
            robotGo.transform.position = Vector3.zero;
            robotGo.transform.localScale = Vector3.one;
            robotGo.tag = "Player";

            // Przenieś SpriteRenderer na obiekt podrzędny Visual, aby animacja podskoku nie przesuwała Collidera
            SpriteRenderer rootSr = robotGo.GetComponent<SpriteRenderer>();
            if (rootSr != null)
            {
                UnityEngine.Object.DestroyImmediate(rootSr);
            }

            Transform visualTransform = robotGo.transform.Find("Visual");
            GameObject visualGo;
            if (visualTransform != null)
            {
                visualGo = visualTransform.gameObject;
            }
            else
            {
                visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(robotGo.transform, false);
            }

            visualGo.transform.localPosition = Vector3.zero;
            visualGo.transform.localRotation = Quaternion.identity;

            SpriteRenderer sr = GetOrAddComponent<SpriteRenderer>(visualGo);
            sr.sprite = defaultSprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 2;

            ApplyWorldSizeScale(visualGo.transform, defaultSprite, targetWorldWidth: 1.8f);

            Rigidbody2D rb = GetOrAddComponent<Rigidbody2D>(robotGo);
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D col = GetOrAddComponent<CircleCollider2D>(robotGo);
            col.isTrigger = false;
            FitCircleColliderToWorldRadius(col, defaultSprite, visualGo.transform.localScale.x, radiusFactor: 0.72f);

            RobotController controller = GetOrAddComponent<RobotController>(robotGo);
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("graphicsTransform").objectReferenceValue = visualGo.transform;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("rotateGraphicsWithMovement").boolValue = robotSprites == null || robotSprites.Length <= 1;

            SerializedProperty boundsProp = so.FindProperty("mapBounds");
            boundsProp.FindPropertyRelative("minX").floatValue = -PlayerMoveExtent;
            boundsProp.FindPropertyRelative("maxX").floatValue = PlayerMoveExtent;
            boundsProp.FindPropertyRelative("minY").floatValue = -PlayerMoveExtent;
            boundsProp.FindPropertyRelative("maxY").floatValue = PlayerMoveExtent;
            so.ApplyModifiedPropertiesWithoutUndo();

            RobotAnimator animator = GetOrAddComponent<RobotAnimator>(robotGo);
            SerializedObject animSo = new SerializedObject(animator);
            animSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            animSo.FindProperty("visualTransform").objectReferenceValue = visualGo.transform;
            animSo.FindProperty("spriteUp").objectReferenceValue = FindSpriteByName(robotSprites, "robot_up");
            animSo.FindProperty("spriteUpRight").objectReferenceValue = FindSpriteByName(robotSprites, "robot_diag_up_right");
            animSo.FindProperty("spriteRight").objectReferenceValue = FindSpriteByName(robotSprites, "robot_right");
            animSo.FindProperty("spriteDownRight").objectReferenceValue = FindSpriteByName(robotSprites, "robot_diag_down_right");
            animSo.FindProperty("spriteDown").objectReferenceValue = FindSpriteByName(robotSprites, "robot_down") ?? defaultSprite;
            animSo.FindProperty("spriteDownLeft").objectReferenceValue = FindSpriteByName(robotSprites, "robot_diag_down_left");
            animSo.FindProperty("spriteLeft").objectReferenceValue = FindSpriteByName(robotSprites, "robot_left");
            animSo.FindProperty("spriteUpLeft").objectReferenceValue = FindSpriteByName(robotSprites, "robot_diag_up_left");

            Sprite[] collectFrames = new[]
            {
                FindSpriteByName(robotSprites, "robot_collect_0"),
                FindSpriteByName(robotSprites, "robot_collect_1"),
                FindSpriteByName(robotSprites, "robot_collect_2"),
                FindSpriteByName(robotSprites, "robot_collect_3"),
            };
            SetObjectArrayProperty(animSo.FindProperty("collectFrames"), collectFrames);
            animSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(robotGo);
            return controller;
        }

        private static Sprite FindSpriteByName(Sprite[] sprites, string spriteName)
        {
            if (sprites == null)
            {
                return null;
            }

            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null && string.Equals(sprites[i].name, spriteName, StringComparison.OrdinalIgnoreCase))
                {
                    return sprites[i];
                }
            }
            return null;
        }

        private static void FitCircleColliderToWorldRadius(CircleCollider2D collider, Sprite sprite, float visualScale, float radiusFactor)
        {
            if (sprite == null)
            {
                collider.radius = 0.65f;
                return;
            }

            float extent = Mathf.Min(sprite.bounds.extents.x, sprite.bounds.extents.y) * Mathf.Max(0.01f, visualScale);
            collider.radius = Mathf.Max(0.25f, extent * radiusFactor);
        }

        private static void SetupMainCamera(RobotController playerRobot)
        {
            Camera cam = Camera.main;
            GameObject camGo;

            if (cam != null)
            {
                camGo = cam.gameObject;
            }
            else
            {
                camGo = FindOrCreateGameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = GetOrAddComponent<Camera>(camGo);
            }

            camGo.transform.position = new Vector3(0f, 0f, -10f);
            cam.orthographic = true;
            cam.orthographicSize = 7f;

            CameraFollow follow = GetOrAddComponent<CameraFollow>(camGo);
            SerializedObject so = new SerializedObject(follow);
            so.FindProperty("target").objectReferenceValue = playerRobot != null ? playerRobot.transform : null;
            so.FindProperty("fixedZ").floatValue = -10f;
            so.FindProperty("clampToMapBounds").boolValue = true;
            so.FindProperty("syncBoundsWithTarget").boolValue = false;

            SerializedProperty boundsProp = so.FindProperty("mapBounds");
            boundsProp.FindPropertyRelative("minX").floatValue = -MapExtent;
            boundsProp.FindPropertyRelative("maxX").floatValue = MapExtent;
            boundsProp.FindPropertyRelative("minY").floatValue = -MapExtent;
            boundsProp.FindPropertyRelative("maxY").floatValue = MapExtent;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(camGo);
        }

        private static MapGenerator SetupMapGenerator(
            GameObject groundTilePrefab,
            GameObject[] trashPrefabs,
            GameObject[] obstaclePrefabs)
        {
            GameObject genGo = FindOrCreateGameObject("MapGenerator");
            genGo.transform.position = Vector3.zero;

            MapGenerator generator = GetOrAddComponent<MapGenerator>(genGo);
            SerializedObject so = new SerializedObject(generator);
            so.FindProperty("groundPrefab").objectReferenceValue = groundTilePrefab;
            so.FindProperty("mapSize").vector2Value = new Vector2(MapExtent * 2f, MapExtent * 2f);
            so.FindProperty("tileSize").floatValue = TileWorldSize;
            SetObjectArrayProperty(so.FindProperty("trashPrefabs"), trashPrefabs);
            SetObjectArrayProperty(so.FindProperty("obstaclePrefabs"), obstaclePrefabs);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(genGo);
            return generator;
        }

        private static void SetupEventSystem()
        {
            GameObject esGo = FindOrCreateGameObject("EventSystem");
            GetOrAddComponent<EventSystem>(esGo);

            StandaloneInputModule legacyModule = esGo.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                UnityEngine.Object.DestroyImmediate(legacyModule);
            }

            GetOrAddComponent<InputSystemUIInputModule>(esGo);
            EditorUtility.SetDirty(esGo);
        }

        private static UIManager SetupCanvasAndUI(
            RobotController playerRobot,
            Sprite joystickBgSprite,
            Sprite joystickHandleSprite,
            Sprite radarArrowSprite)
        {
            GameObject canvasGo = FindOrCreateGameObject("Canvas");
            Canvas canvas = GetOrAddComponent<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasGo);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GetOrAddComponent<GraphicRaycaster>(canvasGo);

            // --- MenuPanel ---
            GameObject menuPanel = GetOrCreatePanel("MenuPanel", canvasGo.transform, new Color(0.08f, 0.09f, 0.1f, 0.88f));
            TextMeshProUGUI menuTitleText = CreateOrUpdateText(
                "TitleText",
                menuPanel.transform,
                "SCRAP BOT",
                fontSize: 96f,
                alignment: TextAlignmentOptions.Center,
                color: new Color(0.96f, 0.75f, 0.25f),
                anchorMin: new Vector2(0.5f, 0.68f),
                anchorMax: new Vector2(0.5f, 0.68f),
                anchoredPos: Vector2.zero,
                sizeDelta: new Vector2(900f, 180f));
            menuTitleText.fontStyle = FontStyles.Bold;

            Button startButton = CreateOrUpdateButton(
                "StartButton",
                menuPanel.transform,
                "START",
                new Color(0.22f, 0.68f, 0.34f),
                anchorMin: new Vector2(0.5f, 0.38f),
                anchorMax: new Vector2(0.5f, 0.38f),
                anchoredPos: Vector2.zero,
                sizeDelta: new Vector2(460f, 130f));

            // --- HudPanel ---
            GameObject hudPanel = GetOrCreatePanel("HudPanel", canvasGo.transform, Color.clear);
            Image hudBg = hudPanel.GetComponent<Image>();
            if (hudBg != null)
            {
                hudBg.raycastTarget = false;
            }

            TextMeshProUGUI trashCounterText = CreateOrUpdateText(
                "TrashCounterText",
                hudPanel.transform,
                "Śmieci: 0 / 60",
                fontSize: 42f,
                alignment: TextAlignmentOptions.MidlineLeft,
                color: Color.white,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(0f, 1f),
                anchoredPos: new Vector2(210f, -80f),
                sizeDelta: new Vector2(360f, 80f));

            TextMeshProUGUI timerText = CreateOrUpdateText(
                "TimerText",
                hudPanel.transform,
                "00:00",
                fontSize: 48f,
                alignment: TextAlignmentOptions.Center,
                color: new Color(0.95f, 0.85f, 0.4f),
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                anchoredPos: new Vector2(0f, -80f),
                sizeDelta: new Vector2(240f, 80f));

            TextMeshProUGUI healthText = CreateOrUpdateText(
                "HealthText",
                hudPanel.transform,
                "HP: 3 / 3",
                fontSize: 42f,
                alignment: TextAlignmentOptions.MidlineRight,
                color: new Color(0.95f, 0.35f, 0.35f),
                anchorMin: new Vector2(1f, 1f),
                anchorMax: new Vector2(1f, 1f),
                anchoredPos: new Vector2(-180f, -80f),
                sizeDelta: new Vector2(300f, 80f));

            // Strzałka radaru
            GameObject radarGo = GetOrCreateUiChild("TrashRadarArrow", hudPanel.transform);
            RectTransform radarRt = GetOrAddComponent<RectTransform>(radarGo);
            radarRt.anchorMin = new Vector2(0.5f, 1f);
            radarRt.anchorMax = new Vector2(0.5f, 1f);
            radarRt.pivot = new Vector2(0.5f, 0.5f);
            radarRt.anchoredPosition = new Vector2(0f, -200f);
            radarRt.sizeDelta = new Vector2(96f, 96f);
            Image radarImg = GetOrAddComponent<Image>(radarGo);
            radarImg.sprite = radarArrowSprite;
            radarImg.color = new Color(0.35f, 0.95f, 0.45f, 0.95f);
            radarImg.raycastTarget = false;

            // Wirtualny Joystick (lewy dolny róg)
            GameObject joystickGo = GetOrCreateUiChild("VirtualJoystick", hudPanel.transform);
            RectTransform joystickRt = GetOrAddComponent<RectTransform>(joystickGo);
            joystickRt.anchorMin = new Vector2(0f, 0f);
            joystickRt.anchorMax = new Vector2(0f, 0f);
            joystickRt.pivot = new Vector2(0.5f, 0.5f);
            joystickRt.anchoredPosition = new Vector2(220f, 220f);
            joystickRt.sizeDelta = new Vector2(280f, 280f);
            Image joystickBgImg = GetOrAddComponent<Image>(joystickGo);
            joystickBgImg.sprite = joystickBgSprite;
            joystickBgImg.color = Color.white;
            joystickBgImg.raycastTarget = true;

            GameObject handleGo = GetOrCreateUiChild("Handle", joystickGo.transform);
            RectTransform handleRt = GetOrAddComponent<RectTransform>(handleGo);
            handleRt.anchorMin = new Vector2(0.5f, 0.5f);
            handleRt.anchorMax = new Vector2(0.5f, 0.5f);
            handleRt.pivot = new Vector2(0.5f, 0.5f);
            handleRt.anchoredPosition = Vector2.zero;
            handleRt.sizeDelta = new Vector2(115f, 115f);
            Image handleImg = GetOrAddComponent<Image>(handleGo);
            handleImg.sprite = joystickHandleSprite;
            handleImg.color = Color.white;
            handleImg.raycastTarget = false;

            VirtualJoystick virtualJoystick = GetOrAddComponent<VirtualJoystick>(joystickGo);
            SerializedObject joystickSo = new SerializedObject(virtualJoystick);
            joystickSo.FindProperty("background").objectReferenceValue = joystickRt;
            joystickSo.FindProperty("handle").objectReferenceValue = handleRt;
            joystickSo.ApplyModifiedPropertiesWithoutUndo();

            if (playerRobot != null)
            {
                SerializedObject robotSo = new SerializedObject(playerRobot);
                robotSo.FindProperty("virtualJoystick").objectReferenceValue = virtualJoystick;
                robotSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // --- EndPanel ---
            GameObject endPanel = GetOrCreatePanel("EndPanel", canvasGo.transform, new Color(0.06f, 0.07f, 0.08f, 0.9f));
            TextMeshProUGUI endTitleText = CreateOrUpdateText(
                "EndTitleText",
                endPanel.transform,
                "MISJA UKOŃCZONA!",
                fontSize: 56f,
                alignment: TextAlignmentOptions.Center,
                color: Color.white,
                anchorMin: new Vector2(0.5f, 0.7f),
                anchorMax: new Vector2(0.5f, 0.7f),
                anchoredPos: Vector2.zero,
                sizeDelta: new Vector2(920f, 200f));
            endTitleText.fontStyle = FontStyles.Bold;

            TextMeshProUGUI endSummaryText = CreateOrUpdateText(
                "EndSummaryText",
                endPanel.transform,
                "Zebrane śmieci: 0 / 0\nCzas misji: 00:00",
                fontSize: 44f,
                alignment: TextAlignmentOptions.Center,
                color: new Color(0.9f, 0.9f, 0.9f),
                anchorMin: new Vector2(0.5f, 0.54f),
                anchorMax: new Vector2(0.5f, 0.54f),
                anchoredPos: Vector2.zero,
                sizeDelta: new Vector2(860f, 180f));

            Button replayButton = CreateOrUpdateButton(
                "ReplayButton",
                endPanel.transform,
                "ZAGRAJ PONOWNIE",
                new Color(0.22f, 0.68f, 0.34f),
                anchorMin: new Vector2(0.5f, 0.36f),
                anchorMax: new Vector2(0.5f, 0.36f),
                anchoredPos: Vector2.zero,
                sizeDelta: new Vector2(520f, 120f));

            Button menuButton = CreateOrUpdateButton(
                "MenuButton",
                endPanel.transform,
                "MENU",
                new Color(0.32f, 0.36f, 0.42f),
                anchorMin: new Vector2(0.5f, 0.25f),
                anchorMax: new Vector2(0.5f, 0.25f),
                anchoredPos: Vector2.zero,
                sizeDelta: new Vector2(400f, 105f));

            // --- Obiekt UIManager ---
            GameObject uiGo = FindOrCreateGameObject("UIManager");
            UIManager uiManager = GetOrAddComponent<UIManager>(uiGo);
            SerializedObject uiSo = new SerializedObject(uiManager);
            uiSo.FindProperty("menuPanel").objectReferenceValue = menuPanel;
            uiSo.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            uiSo.FindProperty("endPanel").objectReferenceValue = endPanel;
            uiSo.FindProperty("menuTitleText").objectReferenceValue = menuTitleText;
            uiSo.FindProperty("startButton").objectReferenceValue = startButton;
            uiSo.FindProperty("trashCounterText").objectReferenceValue = trashCounterText;
            uiSo.FindProperty("healthText").objectReferenceValue = healthText;
            uiSo.FindProperty("timerText").objectReferenceValue = timerText;
            uiSo.FindProperty("virtualJoystick").objectReferenceValue = virtualJoystick;
            uiSo.FindProperty("trashRadarArrow").objectReferenceValue = radarRt;
            uiSo.FindProperty("endTitleText").objectReferenceValue = endTitleText;
            uiSo.FindProperty("endSummaryText").objectReferenceValue = endSummaryText;
            uiSo.FindProperty("replayButton").objectReferenceValue = replayButton;
            uiSo.FindProperty("menuButton").objectReferenceValue = menuButton;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            menuPanel.SetActive(true);
            hudPanel.SetActive(false);
            endPanel.SetActive(false);

            EditorUtility.SetDirty(canvasGo);
            EditorUtility.SetDirty(uiGo);
            return uiManager;
        }

        private static GameManager SetupGameManager(
            RobotController playerRobot,
            MapGenerator mapGenerator,
            UIManager uiManager)
        {
            GameObject gmGo = FindOrCreateGameObject("GameManager");
            GameManager gm = GetOrAddComponent<GameManager>(gmGo);

            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("playerRobot").objectReferenceValue = playerRobot;
            so.FindProperty("mapGenerator").objectReferenceValue = mapGenerator;
            so.FindProperty("uiManager").objectReferenceValue = uiManager;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(gmGo);
            return gm;
        }

        // ==========================================
        // Metody pomocnicze
        // ==========================================
        private static void EnsureSortingLayer(string layerName)
        {
            UnityEngine.Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayers == null)
            {
                return;
            }

            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                SerializedProperty layer = sortingLayers.GetArrayElementAtIndex(i);
                if (layer.FindPropertyRelative("name").stringValue == layerName)
                {
                    return;
                }
            }

            sortingLayers.InsertArrayElementAtIndex(0);
            SerializedProperty newLayer = sortingLayers.GetArrayElementAtIndex(0);
            newLayer.FindPropertyRelative("name").stringValue = layerName;
            newLayer.FindPropertyRelative("uniqueID").intValue = Math.Abs(layerName.GetHashCode());
            newLayer.FindPropertyRelative("locked").boolValue = false;
            tagManager.ApplyModifiedProperties();
        }

        private static void EnsureFoldersExist()
        {
            if (!AssetDatabase.IsValidFolder(PrefabsRootFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            if (!AssetDatabase.IsValidFolder(PostApoPrefabsFolder))
            {
                AssetDatabase.CreateFolder(PrefabsRootFolder, "PostApo");
            }

            if (!AssetDatabase.IsValidFolder(UiSpritesFolder))
            {
                AssetDatabase.CreateFolder(PostApoPrefabsFolder, "UI");
            }
        }

        private static void EnsureSceneDirectoryExists(string scenePath)
        {
            string dir = Path.GetDirectoryName(scenePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        private static void ApplyWorldSizeScale(Transform target, Sprite sprite, float targetWorldWidth)
        {
            if (sprite == null)
            {
                target.localScale = Vector3.one;
                return;
            }

            float maxDim = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            if (maxDim > 0.001f)
            {
                float scale = targetWorldWidth / maxDim;
                target.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private static void FitCircleColliderToSprite(CircleCollider2D collider, Sprite sprite, float radiusFactor)
        {
            if (sprite == null)
            {
                collider.radius = 0.5f;
                return;
            }

            float extent = Mathf.Min(sprite.bounds.extents.x, sprite.bounds.extents.y);
            collider.radius = Mathf.Max(0.1f, extent * radiusFactor);
        }

        private static GameObject FindOrCreateGameObject(string objectName)
        {
            GameObject existing = GameObject.Find(objectName);
            return existing != null ? existing : new GameObject(objectName);
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static void SetObjectArrayProperty(SerializedProperty arrayProp, UnityEngine.Object[] items)
        {
            arrayProp.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static GameObject GetOrCreateUiChild(string name, Transform parent)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject GetOrCreatePanel(string name, Transform parent, Color backgroundColor)
        {
            GameObject panel = GetOrCreateUiChild(name, parent);
            RectTransform rt = GetOrAddComponent<RectTransform>(panel);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = GetOrAddComponent<Image>(panel);
            img.color = backgroundColor;
            return panel;
        }

        private static TextMeshProUGUI CreateOrUpdateText(
            string name,
            Transform parent,
            string defaultText,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            GameObject go = GetOrCreateUiChild(name, parent);
            RectTransform rt = GetOrAddComponent<RectTransform>(go);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = GetOrAddComponent<TextMeshProUGUI>(go);
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateOrUpdateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            GameObject go = GetOrCreateUiChild(name, parent);
            RectTransform rt = GetOrAddComponent<RectTransform>(go);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = GetOrAddComponent<Image>(go);
            img.color = bgColor;

            Button button = GetOrAddComponent<Button>(go);
            button.targetGraphic = img;

            TextMeshProUGUI tmp = CreateOrUpdateText(
                "Label",
                go.transform,
                label,
                fontSize: 44f,
                alignment: TextAlignmentOptions.Center,
                color: Color.white,
                anchorMin: Vector2.zero,
                anchorMax: Vector2.one,
                anchoredPos: Vector2.zero,
                sizeDelta: Vector2.zero);
            tmp.fontStyle = FontStyles.Bold;

            return button;
        }

        private static Sprite EnsureCircleUiSprite(string assetPath, int size, bool ringOnly, Color color)
        {
            string normalizedPath = assetPath.Replace('\\', '/');
            if (!File.Exists(normalizedPath))
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float outerRadius = size * 0.48f;
                float innerRadius = ringOnly ? size * 0.42f : 0f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                        bool inside = ringOnly
                            ? (dist <= outerRadius && dist >= innerRadius)
                            : dist <= outerRadius;
                        Color pixel = inside ? color : (ringOnly && dist < innerRadius ? new Color(color.r, color.g, color.b, color.a * 0.35f) : Color.clear);
                        tex.SetPixel(x, y, pixel);
                    }
                }

                tex.Apply();
                File.WriteAllBytes(normalizedPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(normalizedPath);
            }

            ConfigureUiSpriteImporter(normalizedPath);
            return AssetDatabase.LoadAssetAtPath<Sprite>(normalizedPath);
        }

        private static Sprite EnsureArrowUiSprite(string assetPath, int size)
        {
            string normalizedPath = assetPath.Replace('\\', '/');
            if (!File.Exists(normalizedPath))
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    float ny = y / (float)(size - 1);
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x / (float)(size - 1)) - 0.5f;
                        bool inHead = ny >= 0.4f && Mathf.Abs(nx) <= (1f - ny) * 0.72f;
                        bool inShaft = ny >= 0.1f && ny < 0.45f && Mathf.Abs(nx) <= 0.14f;
                        tex.SetPixel(x, y, (inHead || inShaft) ? Color.white : Color.clear);
                    }
                }

                tex.Apply();
                File.WriteAllBytes(normalizedPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(normalizedPath);
            }

            ConfigureUiSpriteImporter(normalizedPath);
            return AssetDatabase.LoadAssetAtPath<Sprite>(normalizedPath);
        }

        private static void ConfigureUiSpriteImporter(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }
        }
    }
}
