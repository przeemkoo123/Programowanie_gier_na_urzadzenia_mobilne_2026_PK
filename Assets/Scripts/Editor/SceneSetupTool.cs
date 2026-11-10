using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using AppleCatch;

namespace AppleCatch.Editor
{
    /// <summary>
    /// Narzędzie edytora Unity budujące hierarchię sceny oraz tworzące prefaby
    /// za jednym kliknięciem z menu narzędzi: Game -> Setup Apple Catch Scene.
    /// </summary>
    public static class SceneSetupTool
    {
        private const string ScenePath = "Assets/Scenes/apple_game.unity";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string ApplePrefabPath = "Assets/Prefabs/ApplePrefab.prefab";
        private const string PineconePrefabPath = "Assets/Prefabs/PineconePrefab.prefab";

        [MenuItem("Game/Setup Apple Catch Scene")]
        public static void SetupSceneManual()
        {
            SetupScene(showDialog: true);
        }

        public static void SetupScene(bool showDialog = false)
        {
            Debug.Log("[SceneSetupTool] Rozpoczęto pełną konfigurację sceny Apple Catch...");

            try
            {
                // 0. Upewnienie się, że scena apple_game.unity jest otwarta
                EnsureSceneIsOpen();

                // 1. Zapewnienie Sorting Layer "Background"
                EnsureSortingLayer("Background");

                // 2. Automatyczne wykrycie i konfiguracja sprite'ów w Assets/Sprites/
                Sprite appleSprite = FindSprite(new[] { "apple.png", "apple.jpeg", "apple", "jablko" });
                Sprite pineconeSprite = FindSprite(new[] { "szyszka.png", "szyszka.jpeg", "szyszka", "pinecone" });
                Sprite bgSprite = FindSprite(new[] { "background.jpeg", "background.png", "background", "bg" });
                Sprite startSprite = FindSprite(new[] { "start.png", "start.jpeg", "start", "play" });
                Sprite gameOverSprite = FindSprite(new[] { "game_over.png", "game_over.jpeg", "game_over", "gameover" });
                Sprite restartSprite = FindSprite(new[] { "restart.png", "restart.jpeg", "restart", "replay" });
                Sprite titleSprite = FindSprite(new[] { "title.png", "title.jpeg", "title", "logo" });
                Sprite pauseSprite = FindSprite(new[] { "icon_pause.png", "icon_pause", "pause" });
                Sprite resumeSprite = FindSprite(new[] { "icon_resume.png", "icon_resume", "resume", "play" });

                // 3. Utworzenie prefabów w Assets/Prefabs/ z właściwym rozmiarem colliders
                EnsurePrefabsFolder();
                FallingItem applePrefab = CreateOrUpdateApplePrefab(appleSprite);
                FallingItem pineconePrefab = CreateOrUpdatePineconePrefab(pineconeSprite);

                // 4. Usunięcie ewentualnego starego _GameController dla czystości hierarchii
                CleanLegacyObjects();

                // 5. Konfiguracja Main Camera
                Camera mainCam = SetupMainCamera();

                // 6. Konfiguracja GameObject Background
                SetupBackground(bgSprite);

                // 7. Konfiguracja GameObject GameManager, JuiceEffects i SoundManager
                GameManager gameManager = SetupGameManager();

                // 8. Konfiguracja GameObject Spawner
                Spawner spawner = SetupSpawner(applePrefab, pineconePrefab);

                // 9. Konfiguracja EventSystem (Input System)
                SetupEventSystem();

                // 10. Konfiguracja UI Canvas (Canvas Scaler 1080x1920) z panelami Menu, HUD i GameOver
                SetupUICanvas(gameManager, titleSprite, startSprite, gameOverSprite, restartSprite, pauseSprite, resumeSprite);

                // Zapisanie assetów oraz fizyczne zapisanie sceny na dysku
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                var currentScene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(currentScene);
                EditorSceneManager.SaveScene(currentScene);

                Debug.Log($"[SceneSetupTool] SUKCES! Scena '{currentScene.path}' oraz prefaby zostały pomyślnie zapisane!");

                if (showDialog)
                {
                    EditorUtility.DisplayDialog(
                        "Setup Apple Catch Scene",
                        "Konfiguracja sceny zakończona sukcesem!\n\n" +
                        "• Podpięto wszystkie sprite'y z Assets/Sprites/\n" +
                        "• Zaktualizowano prefaby ApplePrefab i PineconePrefab (CircleCollider2D radius 4.8)\n" +
                        "• Skonfigurowano Main Camera (Orthographic 5.0, SolidColor)\n" +
                        "• Skonfigurowano Background na warstwie Sorting Layer 'Background'\n" +
                        "• Skonfigurowano GameManager, Spawner, JuiceEffects i SoundManager\n" +
                        "• Skonfigurowano Canvas Scaler (1080x1920, Match 0.5) z podpiętymi grafikami i przyciskami\n\n" +
                        "Wszystko gotowe - kliknij Play w Unity, aby zagrać!",
                        "OK"
                    );
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SceneSetupTool] Błąd podczas konfiguracji: {ex}");
                if (showDialog)
                {
                    EditorUtility.DisplayDialog("Błąd konfiguracji", $"Wystąpił błąd:\n{ex.Message}", "OK");
                }
            }
        }

        // ==========================================
        // 0. Upewnienie się o otwartej scenie
        // ==========================================
        private static void EnsureSceneIsOpen()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path == ScenePath)
            {
                return;
            }

            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                string dir = Path.GetDirectoryName(ScenePath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(newScene, ScenePath);
            }
        }

        // ==========================================
        // 1. Zapewnienie Sorting Layer "Background"
        // ==========================================
        private static void EnsureSortingLayer(string layerName)
        {
            var tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAsset == null || tagManagerAsset.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(tagManagerAsset[0]);
            SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayers == null) return;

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
            Debug.Log($"[SceneSetupTool] Utworzono warstwę Sorting Layer: '{layerName}'.");
        }

        // ==========================================
        // 2. Wyszukiwanie sprite'ów w Assets/Sprites/
        // ==========================================
        private static Sprite FindSprite(string[] nameCandidates)
        {
            string[] searchFolders = { "Assets/Sprites", "Assets" };

            foreach (string folder in searchFolders)
            {
                if (!Directory.Exists(folder)) continue;

                // Dokładne dopasowanie
                foreach (string candidate in nameCandidates)
                {
                    string directPath = Path.Combine(folder, candidate);
                    if (File.Exists(directPath))
                    {
                        EnsureTextureIsSprite(directPath);
                        Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(directPath);
                        if (spr != null) return spr;
                    }
                }

                // Dopasowanie cząstkowe
                string[] files = Directory.GetFiles(folder, "*.*", SearchOption.TopDirectoryOnly);
                foreach (string file in files)
                {
                    if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;

                    string fileName = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                    foreach (string candidate in nameCandidates)
                    {
                        string candClean = Path.GetFileNameWithoutExtension(candidate).ToLowerInvariant();
                        if (fileName == candClean || fileName.Contains(candClean))
                        {
                            EnsureTextureIsSprite(file);
                            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(file);
                            if (spr != null) return spr;
                        }
                    }
                }
            }

            Debug.LogWarning($"[SceneSetupTool] Nie odnaleziono grafiki dla: {string.Join(", ", nameCandidates)}");
            return null;
        }

        private static void EnsureTextureIsSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool needReimport = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    needReimport = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    needReimport = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    needReimport = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    needReimport = true;
                }
                if (needReimport)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        // ==========================================
        // 3. Tworzenie Prefabów
        // ==========================================
        private static void EnsurePrefabsFolder()
        {
            if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }
        }

        private static FallingItem CreateOrUpdateApplePrefab(Sprite appleSprite)
        {
            GameObject go = new GameObject("ApplePrefab");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (appleSprite != null) sr.sprite = appleSprite;
            sr.sortingOrder = 1;

            go.transform.localScale = new Vector3(0.12f, 0.12f, 1f);

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            // Promień 4.8 przy skali 0.12 daje 0.58 jednostki w świecie gry (idealne dopasowanie do sprite'a 1024x1024)
            col.radius = 4.8f;
            col.isTrigger = false;

            FallingItem item = go.AddComponent<FallingItem>();
            SerializedObject so = new SerializedObject(item);
            so.FindProperty("itemType").enumValueIndex = (int)ItemType.Apple;
            so.FindProperty("scoreGain").intValue = 1;
            so.FindProperty("speedMultiplier").floatValue = 1.0f;
            so.FindProperty("rotationSpeed").floatValue = 25f;
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(go, ApplePrefabPath);
            UnityEngine.Object.DestroyImmediate(go);

            GameObject loaded = AssetDatabase.LoadAssetAtPath<GameObject>(ApplePrefabPath);
            return loaded != null ? loaded.GetComponent<FallingItem>() : null;
        }

        private static FallingItem CreateOrUpdatePineconePrefab(Sprite pineconeSprite)
        {
            GameObject go = new GameObject("PineconePrefab");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (pineconeSprite != null) sr.sprite = pineconeSprite;
            sr.sortingOrder = 1;

            go.transform.localScale = new Vector3(0.12f, 0.12f, 1f);

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 4.8f;
            col.isTrigger = false;

            FallingItem item = go.AddComponent<FallingItem>();
            SerializedObject so = new SerializedObject(item);
            so.FindProperty("itemType").enumValueIndex = (int)ItemType.Pinecone;
            so.FindProperty("lifeLossOnHit").intValue = 1;
            so.FindProperty("scoreLossOnHit").intValue = 0;
            so.FindProperty("speedMultiplier").floatValue = 1.05f;
            so.FindProperty("rotationSpeed").floatValue = -35f;
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(go, PineconePrefabPath);
            UnityEngine.Object.DestroyImmediate(go);

            GameObject loaded = AssetDatabase.LoadAssetAtPath<GameObject>(PineconePrefabPath);
            return loaded != null ? loaded.GetComponent<FallingItem>() : null;
        }

        // ==========================================
        // 4. Czyszczenie starych obiektów
        // ==========================================
        private static void CleanLegacyObjects()
        {
            GameObject legacyController = GameObject.Find("_GameController");
            if (legacyController != null)
            {
                UnityEngine.Object.DestroyImmediate(legacyController);
            }
        }

        // ==========================================
        // 5. Main Camera
        // ==========================================
        private static Camera SetupMainCamera()
        {
            Camera cam = Camera.main;
            GameObject camGo = (cam != null) ? cam.gameObject : null;

            if (camGo == null)
            {
                camGo = GameObject.Find("Main Camera");
                if (camGo == null)
                {
                    camGo = new GameObject("Main Camera");
                    camGo.tag = "MainCamera";
                }
                cam = camGo.GetComponent<Camera>();
                if (cam == null) cam = camGo.AddComponent<Camera>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.18f, 0.14f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            if (camGo.GetComponent<AudioListener>() == null)
            {
                camGo.AddComponent<AudioListener>();
            }

            if (camGo.GetComponent<UnityEngine.EventSystems.Physics2DRaycaster>() == null)
            {
                camGo.AddComponent<UnityEngine.EventSystems.Physics2DRaycaster>();
            }

            if (camGo.GetComponent<UniversalAdditionalCameraData>() == null)
            {
                camGo.AddComponent<UniversalAdditionalCameraData>();
            }

            return cam;
        }

        // ==========================================
        // 6. Background
        // ==========================================
        private static void SetupBackground(Sprite bgSprite)
        {
            GameObject bgGo = GameObject.Find("Background");
            if (bgGo == null)
            {
                bgGo = new GameObject("Background");
            }

            SpriteRenderer sr = bgGo.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = bgGo.AddComponent<SpriteRenderer>();
            }

            if (bgSprite != null)
            {
                sr.sprite = bgSprite;
                float spriteHeight = bgSprite.rect.height / bgSprite.pixelsPerUnit;
                float scale = 10.2f / Mathf.Max(0.1f, spriteHeight);
                bgGo.transform.localScale = new Vector3(scale, scale, 1f);
            }

            sr.sortingLayerName = "Background";
            sr.sortingOrder = -10;
            bgGo.transform.position = new Vector3(0f, 0f, 0f);
        }

        // ==========================================
        // 7. GameManager, JuiceEffects & SoundManager
        // ==========================================
        private static GameManager SetupGameManager()
        {
            GameObject gmGo = GameObject.Find("GameManager");
            if (gmGo == null)
            {
                gmGo = new GameObject("GameManager");
            }

            GameManager gm = gmGo.GetComponent<GameManager>();
            if (gm == null) gm = gmGo.AddComponent<GameManager>();

            if (gmGo.GetComponent<TouchRaycastHandler>() == null)
            {
                gmGo.AddComponent<TouchRaycastHandler>();
            }

            if (gmGo.GetComponent<JuiceEffects>() == null)
            {
                gmGo.AddComponent<JuiceEffects>();
            }

            if (gmGo.GetComponent<SoundManager>() == null)
            {
                gmGo.AddComponent<SoundManager>();
            }

            return gm;
        }

        // ==========================================
        // 8. Spawner
        // ==========================================
        private static Spawner SetupSpawner(FallingItem applePrefab, FallingItem pineconePrefab)
        {
            GameObject spawnerGo = GameObject.Find("Spawner");
            if (spawnerGo == null)
            {
                spawnerGo = new GameObject("Spawner");
            }

            Spawner spawner = spawnerGo.GetComponent<Spawner>();
            if (spawner == null) spawner = spawnerGo.AddComponent<Spawner>();

            SerializedObject spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("applePrefab").objectReferenceValue = applePrefab;
            spawnerSo.FindProperty("pineconePrefab").objectReferenceValue = pineconePrefab;
            spawnerSo.FindProperty("pineconeChancePercent").floatValue = 25f;
            spawnerSo.FindProperty("autoCalculateCameraBounds").boolValue = true;
            spawnerSo.FindProperty("horizontalPadding").floatValue = 0.6f;
            spawnerSo.FindProperty("spawnYOffset").floatValue = 1.2f;
            spawnerSo.ApplyModifiedProperties();

            return spawner;
        }

        // ==========================================
        // 9. EventSystem
        // ==========================================
        private static void SetupEventSystem()
        {
            GameObject esGo = GameObject.Find("EventSystem");
            if (esGo == null)
            {
                esGo = new GameObject("EventSystem");
            }

            if (esGo.GetComponent<UnityEngine.EventSystems.EventSystem>() == null)
            {
                esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            }

            // Usunięcie starszego modułu StandaloneInputModule w razie obecności
            var legacyModule = esGo.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            if (legacyModule != null)
            {
                UnityEngine.Object.DestroyImmediate(legacyModule);
            }

            if (esGo.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            {
                esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        // ==========================================
        // 10. UI Canvas (Canvas Scaler 1080x1920)
        // ==========================================
        private static void SetupUICanvas(GameManager gm, Sprite titleSprite, Sprite startSprite, Sprite gameOverSprite, Sprite restartSprite, Sprite pauseSprite, Sprite resumeSprite)
        {
            GameObject canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null)
            {
                canvasGo = new GameObject("Canvas");
            }

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            if (canvas == null) canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (canvasGo.GetComponent<GraphicRaycaster>() == null)
            {
                canvasGo.AddComponent<GraphicRaycaster>();
            }

            UIManager ui = canvasGo.GetComponent<UIManager>();
            if (ui == null)
            {
                ui = canvasGo.AddComponent<UIManager>();
            }

            // --- Panel Start (Menu) ---
            GameObject startPanel = GetOrCreatePanel("StartPanel", canvasGo.transform);
            EnsureCanvasGroup(startPanel);

            // Logo Gry (Image)
            GameObject logoGo = GetOrCreateChild("GameLogo", startPanel.transform);
            RectTransform logoRt = GetOrAddRectTransform(logoGo);
            logoRt.anchorMin = new Vector2(0.5f, 0.72f);
            logoRt.anchorMax = new Vector2(0.5f, 0.72f);
            logoRt.pivot = new Vector2(0.5f, 0.5f);
            logoRt.sizeDelta = new Vector2(850f, 480f);
            logoRt.anchoredPosition = Vector2.zero;
            Image logoImg = GetOrAddImage(logoGo);
            logoImg.raycastTarget = false;
            if (titleSprite != null)
            {
                logoImg.sprite = titleSprite;
                logoImg.preserveAspect = true;
                logoImg.color = Color.white;
            }

            // Przycisk Start (Image + Button)
            GameObject startBtnGo = GetOrCreateChild("StartButton", startPanel.transform);
            RectTransform startBtnRt = GetOrAddRectTransform(startBtnGo);
            startBtnRt.anchorMin = new Vector2(0.5f, 0.32f);
            startBtnRt.anchorMax = new Vector2(0.5f, 0.32f);
            startBtnRt.pivot = new Vector2(0.5f, 0.5f);
            startBtnRt.sizeDelta = new Vector2(460f, 300f);
            startBtnRt.anchoredPosition = Vector2.zero;
            Image startBtnImg = GetOrAddImage(startBtnGo);
            if (startSprite != null)
            {
                startBtnImg.sprite = startSprite;
                startBtnImg.preserveAspect = true;
                startBtnImg.color = Color.white;
            }
            else
            {
                startBtnImg.color = new Color(0.2f, 0.75f, 0.3f);
            }
            Button startBtn = GetOrAddButton(startBtnGo);
            startBtn.targetGraphic = startBtnImg;
            SetupButtonText(startBtnGo, startSprite == null ? "GRAJ" : "");

            // Podpięcie UnityEvent do GameManager.StartGame
            if (gm != null)
            {
                ClearPersistentListeners(startBtn);
                UnityEventTools.AddPersistentListener(startBtn.onClick, gm.StartGame);
            }

            // --- Wczytanie materiałów z poświatą i cieniem oraz sprite'a kapsułki ---
            Material scoreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - HUD Score.mat");
            if (scoreMat == null)
            {
                scoreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - HUD Glow & Shadow.mat");
            }
            if (scoreMat == null)
            {
                scoreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Drop Shadow.mat");
            }

            Material livesMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - HUD Lives.mat");
            if (livesMat == null)
            {
                livesMat = scoreMat;
            }

            Sprite badgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/ui_badge.png");

            // --- Panel HUD ---
            GameObject hudPanel = GetOrCreatePanel("HUDPanel", canvasGo.transform);
            EnsureCanvasGroup(hudPanel);

            // 1. Kapsułka / Badge pod licznik punktów (ScoreBadge)
            GameObject scoreBadgeGo = GetOrCreateChild("ScoreBadge", hudPanel.transform);
            RectTransform scoreBadgeRt = GetOrAddRectTransform(scoreBadgeGo);
            scoreBadgeRt.anchorMin = new Vector2(0f, 1f);
            scoreBadgeRt.anchorMax = new Vector2(0f, 1f);
            scoreBadgeRt.pivot = new Vector2(0f, 1f);
            scoreBadgeRt.anchoredPosition = new Vector2(40f, -40f);
            scoreBadgeRt.sizeDelta = new Vector2(360f, 96f);
            Image scoreBadgeImg = GetOrAddImage(scoreBadgeGo);
            if (badgeSprite != null)
            {
                scoreBadgeImg.sprite = badgeSprite;
                scoreBadgeImg.type = Image.Type.Sliced;
            }
            scoreBadgeImg.color = new Color(0.04f, 0.08f, 0.05f, 0.72f);
            scoreBadgeImg.raycastTarget = false;

            // Przeniesienie ewentualnego starego ScoreText bezpośrednio z HUD do wnętrza badge'a
            Transform oldScoreOnHud = hudPanel.transform.Find("ScoreText");
            if (oldScoreOnHud != null && oldScoreOnHud.parent == hudPanel.transform)
            {
                oldScoreOnHud.SetParent(scoreBadgeGo.transform, false);
            }

            // Tekst Wyniku z poświatą i cieniem
            GameObject scoreGo = GetOrCreateChild("ScoreText", scoreBadgeGo.transform);
            RectTransform scoreRt = GetOrAddRectTransform(scoreGo);
            scoreRt.anchorMin = Vector2.zero;
            scoreRt.anchorMax = Vector2.one;
            scoreRt.offsetMin = new Vector2(16f, 0f);
            scoreRt.offsetMax = new Vector2(-16f, 0f);
            TextMeshProUGUI scoreTmp = GetOrAddTMP(scoreGo);
            scoreTmp.text = "Wynik: 0";
            scoreTmp.fontSize = 54;
            scoreTmp.fontStyle = FontStyles.Bold;
            scoreTmp.alignment = TextAlignmentOptions.Center;
            scoreTmp.color = new Color(1f, 0.94f, 0.35f, 1f); // Promienny, złocisty żółty
            if (scoreMat != null)
            {
                scoreTmp.fontSharedMaterial = scoreMat;
            }
            scoreTmp.raycastTarget = false;

            // 2. Kapsułka / Badge pod licznik żyć (LivesBadge)
            GameObject livesBadgeGo = GetOrCreateChild("LivesBadge", hudPanel.transform);
            RectTransform livesBadgeRt = GetOrAddRectTransform(livesBadgeGo);
            livesBadgeRt.anchorMin = new Vector2(1f, 1f);
            livesBadgeRt.anchorMax = new Vector2(1f, 1f);
            livesBadgeRt.pivot = new Vector2(1f, 1f);
            livesBadgeRt.anchoredPosition = new Vector2(-40f, -40f);
            livesBadgeRt.sizeDelta = new Vector2(320f, 96f);
            Image livesBadgeImg = GetOrAddImage(livesBadgeGo);
            if (badgeSprite != null)
            {
                livesBadgeImg.sprite = badgeSprite;
                livesBadgeImg.type = Image.Type.Sliced;
            }
            livesBadgeImg.color = new Color(0.12f, 0.04f, 0.04f, 0.72f);
            livesBadgeImg.raycastTarget = false;

            // Przeniesienie ewentualnego starego LivesText bezpośrednio z HUD do wnętrza badge'a
            Transform oldLivesOnHud = hudPanel.transform.Find("LivesText");
            if (oldLivesOnHud != null && oldLivesOnHud.parent == hudPanel.transform)
            {
                oldLivesOnHud.SetParent(livesBadgeGo.transform, false);
            }

            // Tekst Żyć z poświatą i cieniem
            GameObject livesGo = GetOrCreateChild("LivesText", livesBadgeGo.transform);
            RectTransform livesRt = GetOrAddRectTransform(livesGo);
            livesRt.anchorMin = Vector2.zero;
            livesRt.anchorMax = Vector2.one;
            livesRt.offsetMin = new Vector2(16f, 0f);
            livesRt.offsetMax = new Vector2(-16f, 0f);
            TextMeshProUGUI livesTmp = GetOrAddTMP(livesGo);
            livesTmp.text = "Życia: 3";
            livesTmp.fontSize = 54;
            livesTmp.fontStyle = FontStyles.Bold;
            livesTmp.alignment = TextAlignmentOptions.Center;
            livesTmp.color = new Color(1f, 0.35f, 0.35f, 1f); // Nasycona, kontrastowa czerwień serca
            if (livesMat != null)
            {
                livesTmp.fontSharedMaterial = livesMat;
            }
            livesTmp.raycastTarget = false;

            // 3. Nakładka Pauzy (PauseOverlay)
            GameObject pauseOverlayGo = GetOrCreateChild("PauseOverlay", hudPanel.transform);
            RectTransform pauseOverlayRt = GetOrAddRectTransform(pauseOverlayGo);
            pauseOverlayRt.anchorMin = Vector2.zero;
            pauseOverlayRt.anchorMax = Vector2.one;
            pauseOverlayRt.offsetMin = Vector2.zero;
            pauseOverlayRt.offsetMax = Vector2.zero;
            Image pauseOverlayBg = GetOrAddImage(pauseOverlayGo);
            pauseOverlayBg.color = new Color(0f, 0f, 0f, 0.65f);
            pauseOverlayBg.raycastTarget = true; // Blokuje dotyk w spadające elementy podczas pauzy

            // Tekst "PAUZA"
            GameObject pauseTitleGo = GetOrCreateChild("PauseTitle", pauseOverlayGo.transform);
            RectTransform pauseTitleRt = GetOrAddRectTransform(pauseTitleGo);
            pauseTitleRt.anchorMin = new Vector2(0.5f, 0.58f);
            pauseTitleRt.anchorMax = new Vector2(0.5f, 0.58f);
            pauseTitleRt.pivot = new Vector2(0.5f, 0.5f);
            pauseTitleRt.sizeDelta = new Vector2(700f, 120f);
            pauseTitleRt.anchoredPosition = Vector2.zero;
            TextMeshProUGUI pauseTitleTmp = GetOrAddTMP(pauseTitleGo);
            pauseTitleTmp.text = "PAUZA";
            pauseTitleTmp.fontSize = 72;
            pauseTitleTmp.fontStyle = FontStyles.Bold;
            pauseTitleTmp.alignment = TextAlignmentOptions.Center;
            pauseTitleTmp.color = Color.white;
            if (scoreMat != null)
            {
                pauseTitleTmp.fontSharedMaterial = scoreMat;
            }
            pauseTitleTmp.raycastTarget = false;

            // Duży przycisk "WZNÓW GRĘ" na nakładce
            GameObject overlayResumeBtnGo = GetOrCreateChild("OverlayResumeButton", pauseOverlayGo.transform);
            RectTransform orbRt = GetOrAddRectTransform(overlayResumeBtnGo);
            orbRt.anchorMin = new Vector2(0.5f, 0.44f);
            orbRt.anchorMax = new Vector2(0.5f, 0.44f);
            orbRt.pivot = new Vector2(0.5f, 0.5f);
            orbRt.sizeDelta = new Vector2(460f, 110f);
            orbRt.anchoredPosition = Vector2.zero;
            Image orbImg = GetOrAddImage(overlayResumeBtnGo);
            if (badgeSprite != null)
            {
                orbImg.sprite = badgeSprite;
                orbImg.type = Image.Type.Sliced;
            }
            orbImg.color = new Color(0.18f, 0.65f, 0.28f, 1f);
            Button overlayResumeBtn = GetOrAddButton(overlayResumeBtnGo);
            overlayResumeBtn.targetGraphic = orbImg;
            SetupButtonText(overlayResumeBtnGo, "WZNÓW GRĘ");

            if (gm != null)
            {
                ClearPersistentListeners(overlayResumeBtn);
                UnityEventTools.AddPersistentListener(overlayResumeBtn.onClick, gm.ResumeGame);
            }

            // Domyślnie nakładka pauzy jest ukryta
            pauseOverlayGo.SetActive(false);

            // 4. Mały przycisk Pauzy w lewym dolnym rogu ekranu (PauseButton)
            // Umieszczony jako ostatnie dziecko hudPanel, aby był na wierzchu i klikalny
            GameObject pauseBtnGo = GetOrCreateChild("PauseButton", hudPanel.transform);
            pauseBtnGo.transform.SetAsLastSibling();
            RectTransform pauseBtnRt = GetOrAddRectTransform(pauseBtnGo);
            pauseBtnRt.anchorMin = new Vector2(0f, 0f);
            pauseBtnRt.anchorMax = new Vector2(0f, 0f);
            pauseBtnRt.pivot = new Vector2(0f, 0f);
            pauseBtnRt.anchoredPosition = new Vector2(40f, 40f);
            pauseBtnRt.sizeDelta = new Vector2(110f, 110f);
            Image pauseBtnImg = GetOrAddImage(pauseBtnGo);
            if (badgeSprite != null)
            {
                pauseBtnImg.sprite = badgeSprite;
                pauseBtnImg.type = Image.Type.Sliced;
            }
            pauseBtnImg.color = new Color(0.06f, 0.10f, 0.08f, 0.85f);
            Button pauseBtn = GetOrAddButton(pauseBtnGo);
            pauseBtn.targetGraphic = pauseBtnImg;

            // Ikona wewnątrz przycisku pauzy
            GameObject pauseIconGo = GetOrCreateChild("Icon", pauseBtnGo.transform);
            RectTransform pauseIconRt = GetOrAddRectTransform(pauseIconGo);
            pauseIconRt.anchorMin = new Vector2(0.5f, 0.5f);
            pauseIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            pauseIconRt.pivot = new Vector2(0.5f, 0.5f);
            pauseIconRt.anchoredPosition = Vector2.zero;
            pauseIconRt.sizeDelta = new Vector2(56f, 56f);
            Image pauseIconImg = GetOrAddImage(pauseIconGo);
            pauseIconImg.raycastTarget = false;
            if (pauseSprite != null)
            {
                pauseIconImg.sprite = pauseSprite;
                pauseIconImg.preserveAspect = true;
                pauseIconImg.color = Color.white;
            }

            if (gm != null)
            {
                ClearPersistentListeners(pauseBtn);
                UnityEventTools.AddPersistentListener(pauseBtn.onClick, gm.TogglePause);
            }

            // --- Panel Game Over ---
            GameObject gameOverPanel = GetOrCreatePanel("GameOverPanel", canvasGo.transform);
            EnsureCanvasGroup(gameOverPanel);
            Image goBgDim = GetOrAddImage(gameOverPanel);
            goBgDim.color = new Color(0f, 0f, 0f, 0.85f);
            goBgDim.raycastTarget = true; // Blokuje kliknięcia w tle w stanie Game Over

            // Grafika Game Over (Image)
            GameObject goGraphic = GetOrCreateChild("GameOverGraphic", gameOverPanel.transform);
            RectTransform goGraphicRt = GetOrAddRectTransform(goGraphic);
            goGraphicRt.anchorMin = new Vector2(0.5f, 0.74f);
            goGraphicRt.anchorMax = new Vector2(0.5f, 0.74f);
            goGraphicRt.pivot = new Vector2(0.5f, 0.5f);
            goGraphicRt.sizeDelta = new Vector2(620f, 620f);
            goGraphicRt.anchoredPosition = Vector2.zero;
            Image goImg = GetOrAddImage(goGraphic);
            goImg.raycastTarget = false;
            if (gameOverSprite != null)
            {
                goImg.sprite = gameOverSprite;
                goImg.preserveAspect = true;
                goImg.color = Color.white;
            }

            // Tekst końcowy (podsumowanie wyniku)
            GameObject finalScoreGo = GetOrCreateChild("FinalScoreText", gameOverPanel.transform);
            RectTransform fsRt = GetOrAddRectTransform(finalScoreGo);
            fsRt.anchorMin = new Vector2(0.5f, 0.48f);
            fsRt.anchorMax = new Vector2(0.5f, 0.48f);
            fsRt.pivot = new Vector2(0.5f, 0.5f);
            fsRt.sizeDelta = new Vector2(900f, 110f);
            fsRt.anchoredPosition = Vector2.zero;
            TextMeshProUGUI finalScoreTmp = GetOrAddTMP(finalScoreGo);
            finalScoreTmp.text = "Zebrane jabłka: 0";
            finalScoreTmp.fontSize = 58;
            finalScoreTmp.fontStyle = FontStyles.Bold;
            finalScoreTmp.alignment = TextAlignmentOptions.Center;
            finalScoreTmp.color = Color.white;
            if (scoreMat != null)
            {
                finalScoreTmp.fontSharedMaterial = scoreMat;
            }
            finalScoreTmp.raycastTarget = false;

            // Tekst najlepszego wyniku
            GameObject bestScoreGo = GetOrCreateChild("BestScoreText", gameOverPanel.transform);
            RectTransform bsRt = GetOrAddRectTransform(bestScoreGo);
            bsRt.anchorMin = new Vector2(0.5f, 0.40f);
            bsRt.anchorMax = new Vector2(0.5f, 0.40f);
            bsRt.pivot = new Vector2(0.5f, 0.5f);
            bsRt.sizeDelta = new Vector2(900f, 90f);
            bsRt.anchoredPosition = Vector2.zero;
            TextMeshProUGUI bestScoreTmp = GetOrAddTMP(bestScoreGo);
            bestScoreTmp.text = "Najlepszy Wynik: 0";
            bestScoreTmp.fontSize = 44;
            bestScoreTmp.alignment = TextAlignmentOptions.Center;
            bestScoreTmp.color = new Color(1f, 0.85f, 0.3f);
            if (scoreMat != null)
            {
                bestScoreTmp.fontSharedMaterial = scoreMat;
            }
            bestScoreTmp.raycastTarget = false;

            // Przycisk Restart (Image + Button)
            GameObject restartBtnGo = GetOrCreateChild("RestartButton", gameOverPanel.transform);
            RectTransform rRt = GetOrAddRectTransform(restartBtnGo);
            rRt.anchorMin = new Vector2(0.5f, 0.28f);
            rRt.anchorMax = new Vector2(0.5f, 0.28f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.sizeDelta = new Vector2(280f, 280f);
            rRt.anchoredPosition = Vector2.zero;
            Image rImg = GetOrAddImage(restartBtnGo);
            if (restartSprite != null)
            {
                rImg.sprite = restartSprite;
                rImg.preserveAspect = true;
                rImg.color = Color.white;
            }
            else
            {
                rImg.color = new Color(0.18f, 0.65f, 0.28f);
            }
            Button restartBtn = GetOrAddButton(restartBtnGo);
            restartBtn.targetGraphic = rImg;
            SetupButtonText(restartBtnGo, restartSprite == null ? "ZAGRAJ PONOWNIE" : "");

            if (gm != null)
            {
                ClearPersistentListeners(restartBtn);
                UnityEventTools.AddPersistentListener(restartBtn.onClick, gm.RestartGame);
            }

            // Przycisk Menu
            GameObject menuBtnGo = GetOrCreateChild("MenuButton", gameOverPanel.transform);
            RectTransform mRt = GetOrAddRectTransform(menuBtnGo);
            mRt.anchorMin = new Vector2(0.5f, 0.14f);
            mRt.anchorMax = new Vector2(0.5f, 0.14f);
            mRt.pivot = new Vector2(0.5f, 0.5f);
            mRt.sizeDelta = new Vector2(460f, 95f);
            mRt.anchoredPosition = Vector2.zero;
            Image mImg = GetOrAddImage(menuBtnGo);
            mImg.color = new Color(0.22f, 0.44f, 0.72f);
            Button menuBtn = GetOrAddButton(menuBtnGo);
            menuBtn.targetGraphic = mImg;
            SetupButtonText(menuBtnGo, "MENU GŁÓWNE");

            if (gm != null)
            {
                ClearPersistentListeners(menuBtn);
                UnityEventTools.AddPersistentListener(menuBtn.onClick, gm.GoToMenu);
            }

            // Podpięcie do UIManager
            SerializedObject uiSo = new SerializedObject(ui);
            uiSo.FindProperty("startPanel").objectReferenceValue = startPanel;
            uiSo.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            uiSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            uiSo.FindProperty("scoreText").objectReferenceValue = scoreTmp;
            uiSo.FindProperty("livesText").objectReferenceValue = livesTmp;
            uiSo.FindProperty("startButton").objectReferenceValue = startBtn;
            uiSo.FindProperty("gameLogo").objectReferenceValue = logoImg;
            uiSo.FindProperty("finalScoreText").objectReferenceValue = finalScoreTmp;
            uiSo.FindProperty("bestScoreText").objectReferenceValue = bestScoreTmp;
            uiSo.FindProperty("restartButton").objectReferenceValue = restartBtn;
            uiSo.FindProperty("menuButton").objectReferenceValue = menuBtn;
            uiSo.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            uiSo.FindProperty("pauseButtonIcon").objectReferenceValue = pauseIconImg;
            uiSo.FindProperty("pauseSprite").objectReferenceValue = pauseSprite;
            uiSo.FindProperty("resumeSprite").objectReferenceValue = resumeSprite;
            uiSo.FindProperty("pauseOverlay").objectReferenceValue = pauseOverlayGo;
            uiSo.FindProperty("overlayResumeButton").objectReferenceValue = overlayResumeBtn;
            uiSo.FindProperty("targetCanvas").objectReferenceValue = canvas;
            uiSo.FindProperty("autoConfigureCanvasScaler").boolValue = true;
            uiSo.ApplyModifiedProperties();

            // Ustawienie początkowej widoczności
            startPanel.SetActive(true);
            hudPanel.SetActive(false);
            gameOverPanel.SetActive(false);
        }

        // ==========================================
        // Metody pomocnicze dla UI
        // ==========================================
        private static GameObject GetOrCreatePanel(string name, Transform parent)
        {
            Transform existing = parent.Find(name);
            GameObject go = (existing != null) ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = GetOrAddRectTransform(go);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject GetOrCreateChild(string name, Transform parent)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static RectTransform GetOrAddRectTransform(GameObject go)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            return rt;
        }

        private static Image GetOrAddImage(GameObject go)
        {
            Image img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            return img;
        }

        private static Button GetOrAddButton(GameObject go)
        {
            Button btn = go.GetComponent<Button>();
            if (btn == null) btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            btn.colors = cb;
            return btn;
        }

        private static TextMeshProUGUI GetOrAddTMP(GameObject go)
        {
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
            return tmp;
        }

        private static void EnsureCanvasGroup(GameObject go)
        {
            if (go.GetComponent<CanvasGroup>() == null)
            {
                go.AddComponent<CanvasGroup>();
            }
        }

        private static void SetupButtonText(GameObject btnGo, string text)
        {
            Transform existing = btnGo.transform.Find("Text (TMP)");
            if (string.IsNullOrEmpty(text))
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            GameObject txtGo = (existing != null) ? existing.gameObject : new GameObject("Text (TMP)");
            txtGo.SetActive(true);
            txtGo.transform.SetParent(btnGo.transform, false);
            RectTransform rt = GetOrAddRectTransform(txtGo);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = GetOrAddTMP(txtGo);
            tmp.text = text;
            tmp.fontSize = 42;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
        }

        private static void ClearPersistentListeners(Button btn)
        {
            if (btn == null) return;
            int count = btn.onClick.GetPersistentEventCount();
            for (int i = count - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(btn.onClick, i);
            }
        }
    }
}
