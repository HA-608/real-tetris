#if UNITY_EDITOR
using System.IO;
using TMPro;
using TetrisLeaderboard.Bootstrap;
using TetrisLeaderboard.Data;
using TetrisLeaderboard.Environment;
using TetrisLeaderboard.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TetrisLeaderboard.Editor
{
    /// <summary>
    /// One-click Editor generator that builds Materials, ThemePalette, Prefabs,
    /// the complete 3D arena, lighting, particles, TextMeshPro UI, wires every reference,
    /// saves Assets/Scenes/MainLeaderboard.unity, and registers it in Build Settings.
    /// Run via: Tools -> Tetris 3D -> Build Scene & Assets
    /// </summary>
    public static class LeaderboardSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainLeaderboard.unity";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string ScenesDir = "Assets/Scenes";

        [MenuItem("Tools/Tetris 3D/Build Scene & Assets")]
        public static void BuildAll()
        {
            EnsureFolders();

            // 1. Theme & Materials
            ThemePalette palette = CreateOrLoadPalette();
            Material floorMat = CreateStandardMaterial(MaterialsDir + "/ArenaFloor.mat", new Color(0.04f, 0.055f, 0.095f), 0.72f, 0.65f, Color.black);
            Material pillarMat = CreateStandardMaterial(MaterialsDir + "/PodiumPillar.mat", new Color(0.08f, 0.10f, 0.18f), 0.55f, 0.70f, Color.black);
            Material emissiveCyan = CreateStandardMaterial(MaterialsDir + "/AccentEmissive.mat", palette.accentCyan, 0.25f, 0.85f, palette.accentCyan * 1.4f);
            Material barMat = CreateStandardMaterial(MaterialsDir + "/ScoreBarMat.mat", palette.accentCyan, 0.35f, 0.75f, palette.accentCyan * 0.65f);
            Material badgeMat = CreateStandardMaterial(MaterialsDir + "/TrophyBadgeMat.mat", palette.accentGold, 0.90f, 0.88f, palette.accentGold * 0.55f);
            Material gridMat = CreateStandardMaterial(MaterialsDir + "/GridLineMat.mat", new Color(0f, 0.75f, 1f, 0.35f), 0.1f, 0.5f, new Color(0f, 0.45f, 0.65f));

            // 2. Prefabs
            PodiumSlotView podiumPrefab = BuildPodiumSlotPrefab(pillarMat, emissiveCyan, badgeMat);
            ScoreBarItem barPrefab = BuildScoreBarPrefab(barMat);
            LeaderboardRowPrefab rowPrefab = BuildLeaderboardRowPrefab(palette);

            // 3. New Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting(palette);

            // 4. Camera Rig
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = palette.backgroundDark;
            cam.fieldOfView = 50f;
            camGo.AddComponent<AudioListener>();
            CameraRigController cameraRig = camGo.AddComponent<CameraRigController>();

            // 5. EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // 6. Arena Floor & Decorative Grid
            BuildArenaFloor(floorMat, gridMat);

            // 7. 3D Podium (Ranks 1, 2, 3)
            GameObject podiumRoot = new GameObject("PodiumRoot");
            PodiumController podiumCtrl = podiumRoot.AddComponent<PodiumController>();
            PodiumSlotView slot1 = (PodiumSlotView)PrefabUtility.InstantiatePrefab(podiumPrefab, podiumRoot.transform);
            slot1.name = "Podium_Rank1";
            slot1.transform.localPosition = new Vector3(-0.9f, 0f, 0f);

            PodiumSlotView slot2 = (PodiumSlotView)PrefabUtility.InstantiatePrefab(podiumPrefab, podiumRoot.transform);
            slot2.name = "Podium_Rank2";
            slot2.transform.localPosition = new Vector3(-3.3f, 0f, 0.6f);

            PodiumSlotView slot3 = (PodiumSlotView)PrefabUtility.InstantiatePrefab(podiumPrefab, podiumRoot.transform);
            slot3.name = "Podium_Rank3";
            slot3.transform.localPosition = new Vector3(1.5f, 0f, 0.6f);
            podiumCtrl.SetSlots(slot1, slot2, slot3);

            // 8. 3D Score Bar Chart Arena (positioned right of podium)
            ScoreBarChart3D chart3D = BuildStatsArena3D(barPrefab, floorMat, gridMat);

            // 9. Ambient Particles
            AmbientParticleController particleCtrl = BuildParticles(palette);

            // 10. UI Canvas
            LeaderboardUIController uiCtrl = BuildUI(palette, rowPrefab);

            // 11. Services & Bootstrap Coordinator
            GameObject sysGo = new GameObject("LeaderboardApp");
            LeaderboardDataService dataService = sysGo.AddComponent<LeaderboardDataService>();
            LeaderboardAppController appCtrl = sysGo.AddComponent<LeaderboardAppController>();
            appCtrl.Configure(dataService, podiumCtrl, chart3D, cameraRig, particleCtrl, uiCtrl);

            EditorUtility.SetDirty(appCtrl);
            EditorUtility.SetDirty(podiumCtrl);
            EditorUtility.SetDirty(uiCtrl);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tetris 3D] Scene, Prefabs, Materials, and ThemePalette generated successfully at " + ScenePath);
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(PrefabsDir);
            Directory.CreateDirectory(ScenesDir);
        }

        private static ThemePalette CreateOrLoadPalette()
        {
            string path = MaterialsDir + "/ThemePalette.asset";
            ThemePalette palette = AssetDatabase.LoadAssetAtPath<ThemePalette>(path);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<ThemePalette>();
                AssetDatabase.CreateAsset(palette, path);
            }
            return palette;
        }

        private static Material CreateStandardMaterial(string path, Color albedo, float metallic, float smoothness, Color emission)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = albedo;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (emission.maxColorComponent > 0.01f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureEnvironmentLighting(ThemePalette palette)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.14f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = palette.backgroundDark;
            RenderSettings.fogDensity = 0.025f;

            GameObject keyLightGo = new GameObject("Directional Key Light");
            Light key = keyLightGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.88f, 0.94f, 1.0f);
            key.intensity = 1.05f;
            key.shadows = LightShadows.Soft;
            keyLightGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            GameObject rimGo = new GameObject("Rim Light");
            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = palette.accentPurple;
            rim.intensity = 3.2f;
            rim.range = 24f;
            rimGo.transform.position = new Vector3(4f, 6.5f, 6f);
        }

        private static void BuildArenaFloor(Material floorMat, Material gridMat)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ArenaFloor";
            floor.transform.position = new Vector3(4f, -0.2f, 0f);
            floor.transform.localScale = new Vector3(42f, 0.4f, 26f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            GameObject gridRoot = new GameObject("ArenaGridLines");
            for (int i = -14; i <= 22; i += 2)
            {
                GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.transform.SetParent(gridRoot.transform, false);
                line.transform.position = new Vector3(i, 0.005f, 0f);
                line.transform.localScale = new Vector3(0.03f, 0.01f, 24f);
                Object.DestroyImmediate(line.GetComponent<Collider>());
                line.GetComponent<Renderer>().sharedMaterial = gridMat;
            }
            for (int j = -10; j <= 10; j += 2)
            {
                GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.transform.SetParent(gridRoot.transform, false);
                line.transform.position = new Vector3(4f, 0.005f, j);
                line.transform.localScale = new Vector3(38f, 0.01f, 0.03f);
                Object.DestroyImmediate(line.GetComponent<Collider>());
                line.GetComponent<Renderer>().sharedMaterial = gridMat;
            }
        }

        private static PodiumSlotView BuildPodiumSlotPrefab(Material pillarMat, Material ringMat, Material badgeMat)
        {
            GameObject root = new GameObject("PodiumSlot");
            PodiumSlotView view = root.AddComponent<PodiumSlotView>();

            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "Pillar";
            pillar.transform.SetParent(root.transform, false);
            pillar.transform.localScale = new Vector3(1.7f, 2.0f, 1.7f);
            pillar.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            pillar.GetComponent<Renderer>().sharedMaterial = pillarMat;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.name = "AccentRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localScale = new Vector3(1.82f, 0.08f, 1.82f);
            ring.transform.localPosition = new Vector3(0f, 2.02f, 0f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;

            GameObject badge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            badge.name = "TrophyBadge";
            badge.transform.SetParent(root.transform, false);
            badge.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            badge.transform.localRotation = Quaternion.Euler(35f, 45f, 0f);
            badge.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            Object.DestroyImmediate(badge.GetComponent<Collider>());
            badge.GetComponent<Renderer>().sharedMaterial = badgeMat;

            TextMeshPro rankTmp = CreateWorldTMP(root.transform, "RankText", "#1", 6f, new Vector3(0f, 0.9f, -0.92f), Color.white);
            TextMeshPro nameTmp = CreateWorldTMP(root.transform, "UsernameText", "—", 3.6f, new Vector3(0f, 2.65f, 0f), Color.white);
            TextMeshPro scoreTmp = CreateWorldTMP(root.transform, "ScoreText", "0", 3.2f, new Vector3(0f, 2.3f, 0f), new Color(1f, 0.84f, 0f));
            AnimatedCounterText counter = scoreTmp.gameObject.AddComponent<AnimatedCounterText>();

            GameObject spotGo = new GameObject("Spotlight");
            spotGo.transform.SetParent(root.transform, false);
            spotGo.transform.localPosition = new Vector3(0f, 5.2f, -1.2f);
            spotGo.transform.localRotation = Quaternion.Euler(74f, 0f, 0f);
            Light spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 10f;
            spot.spotAngle = 42f;
            spot.intensity = 2.8f;

            view.Configure(
                pillar.transform,
                pillar.GetComponent<Renderer>(),
                ring.GetComponent<Renderer>(),
                badge.transform,
                rankTmp,
                nameTmp,
                counter,
                spot,
                1,
                new Color(0f, 0.9f, 1f)
            );

            string path = PrefabsDir + "/PodiumSlot.prefab";
            GameObject prefabGo = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefabGo.GetComponent<PodiumSlotView>();
        }

        private static ScoreBarItem BuildScoreBarPrefab(Material barMat)
        {
            GameObject root = new GameObject("ScoreBar");
            ScoreBarItem item = root.AddComponent<ScoreBarItem>();

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "BarMesh";
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localScale = new Vector3(0.45f, 1.0f, 0.45f);
            mesh.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            mesh.GetComponent<Renderer>().sharedMaterial = barMat;

            TextMeshPro valLbl = CreateWorldTMP(root.transform, "ValueLabel", "0", 2.0f, new Vector3(0f, 1.25f, 0f), Color.white);
            item.Configure(mesh.transform, mesh.GetComponent<Renderer>(), valLbl);

            string path = PrefabsDir + "/ScoreBar.prefab";
            GameObject prefabGo = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefabGo.GetComponent<ScoreBarItem>();
        }

        private static LeaderboardRowPrefab BuildLeaderboardRowPrefab(ThemePalette palette)
        {
            GameObject root = new GameObject("LeaderboardRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 58f);
            LayoutElement le = root.GetComponent<LayoutElement>();
            le.preferredHeight = 58f;
            le.flexibleWidth = 1f;

            Image bg = root.GetComponent<Image>();
            bg.color = palette.cardSurface;

            GameObject stripeGo = new GameObject("AccentStripe", typeof(RectTransform), typeof(Image));
            stripeGo.transform.SetParent(root.transform, false);
            RectTransform sRt = stripeGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(0f, 1f);
            sRt.pivot = new Vector2(0f, 0.5f);
            sRt.sizeDelta = new Vector2(5f, 0f);
            Image stripe = stripeGo.GetComponent<Image>();
            stripe.color = palette.accentCyan;

            TextMeshProUGUI rankLbl = CreateUITMP(root.transform, "Rank", "#1", 19, FontStyles.Bold, palette.accentGold, TextAlignmentOptions.MidlineLeft);
            SetRect(rankLbl.rectTransform, 0f, 0f, 0f, 1f, 16f, 0f, 58f, 0f);

            TextMeshProUGUI userLbl = CreateUITMP(root.transform, "Username", "Player", 18, FontStyles.Bold, palette.textPrimary, TextAlignmentOptions.MidlineLeft);
            SetRect(userLbl.rectTransform, 0f, 0.42f, 0.72f, 1f, 76f, -4f, 0f, -6f);

            TextMeshProUGUI metaLbl = CreateUITMP(root.transform, "Meta", "Name", 13, FontStyles.Normal, palette.textMuted, TextAlignmentOptions.MidlineLeft);
            SetRect(metaLbl.rectTransform, 0f, 0f, 0.72f, 0.48f, 76f, 4f, 0f, 0f);

            TextMeshProUGUI scoreLbl = CreateUITMP(root.transform, "Score", "0", 20, FontStyles.Bold, palette.accentCyan, TextAlignmentOptions.MidlineRight);
            SetRect(scoreLbl.rectTransform, 0.65f, 0f, 1f, 1f, 0f, 0f, -16f, 0f);

            LeaderboardRowPrefab row = root.AddComponent<LeaderboardRowPrefab>();
            row.Configure(bg, stripe, rankLbl, userLbl, metaLbl, scoreLbl);

            string path = PrefabsDir + "/LeaderboardRow.prefab";
            GameObject prefabGo = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefabGo.GetComponent<LeaderboardRowPrefab>();
        }

        private static ScoreBarChart3D BuildStatsArena3D(ScoreBarItem barPrefab, Material floorMat, Material gridMat)
        {
            GameObject root = new GameObject("StatsArena3D");
            root.transform.position = new Vector3(11.5f, 0f, 0f);

            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "ChartPlatform";
            platform.transform.SetParent(root.transform, false);
            platform.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            platform.transform.localScale = new Vector3(7.6f, 0.16f, 2.2f);
            platform.GetComponent<Renderer>().sharedMaterial = floorMat;

            TextMeshPro title = CreateWorldTMP(root.transform, "ChartTitle", "MATCH SCORE PROGRESSION", 2.8f, new Vector3(0f, 4.1f, 0.6f), new Color(0f, 0.9f, 1f));
            title.fontStyle = FontStyles.Bold;

            TextMeshPro empty = CreateWorldTMP(root.transform, "EmptyNotice", "Play matches to record history", 2.3f, new Vector3(0f, 1.8f, 0f), new Color(0.65f, 0.74f, 0.88f));

            GameObject container = new GameObject("BarsContainer");
            container.transform.SetParent(root.transform, false);
            container.transform.localPosition = new Vector3(0f, 0.16f, 0f);

            ScoreBarChart3D chart = root.AddComponent<ScoreBarChart3D>();
            chart.Configure(barPrefab, container.transform, empty);
            return chart;
        }

        private static AmbientParticleController BuildParticles(ThemePalette palette)
        {
            GameObject root = new GameObject("Particles");

            GameObject dustGo = new GameObject("AmbientDust");
            dustGo.transform.SetParent(root.transform, false);
            dustGo.transform.position = new Vector3(2f, 2.5f, 0f);
            ParticleSystem dust = dustGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule dMain = dust.main;
            dMain.startLifetime = 8f;
            dMain.startSpeed = 0.25f;
            dMain.startSize = 0.08f;
            dMain.startColor = new Color(palette.accentCyan.r, palette.accentCyan.g, palette.accentCyan.b, 0.35f);
            dMain.maxParticles = 80;
            ParticleSystem.ShapeModule dShape = dust.shape;
            dShape.shapeType = ParticleSystemShapeType.Box;
            dShape.scale = new Vector3(24f, 6f, 12f);

            GameObject burstGo = new GameObject("SelectionBurst");
            burstGo.transform.SetParent(root.transform, false);
            ParticleSystem burst = burstGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule bMain = burst.main;
            bMain.loop = false;
            bMain.playOnAwake = false;
            bMain.startLifetime = 0.8f;
            bMain.startSpeed = 3.2f;
            bMain.startSize = 0.12f;
            bMain.gravityModifier = 0.45f;
            ParticleSystem.EmissionModule bEm = burst.emission;
            bEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 28) });
            bEm.rateOverTime = 0f;
            ParticleSystem.ShapeModule bShape = burst.shape;
            bShape.shapeType = ParticleSystemShapeType.Sphere;
            bShape.radius = 0.4f;

            AmbientParticleController ctrl = root.AddComponent<AmbientParticleController>();
            ctrl.Configure(dust, burst);
            return ctrl;
        }

        private static LeaderboardUIController BuildUI(ThemePalette palette, LeaderboardRowPrefab rowPrefab)
        {
            GameObject canvasGo = new GameObject("UICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Top Header
            GameObject header = CreatePanel(canvasGo.transform, "HeaderBar", palette.panelSurface);
            SetRect(header.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 0f, -86f, 0f, 0f);

            TextMeshProUGUI title = CreateUITMP(header.transform, "Title", "TETRIS 3D LEADERBOARD", 30, FontStyles.Bold, palette.accentCyan, TextAlignmentOptions.MidlineLeft);
            SetRect(title.rectTransform, 0f, 0f, 0.45f, 1f, 34f, 0f, 0f, 0f);

            TextMeshProUGUI status = CreateUITMP(header.transform, "StatusText", "Waiting for score data...", 15, FontStyles.Normal, palette.textMuted, TextAlignmentOptions.MidlineLeft);
            SetRect(status.rectTransform, 0.30f, 0f, 0.65f, 1f, 0f, 0f, 0f, 0f);

            Button overviewBtn = CreateButton(header.transform, "OverviewBtn", "PODIUM", palette.accentCyan, new Color(0.03f, 0.06f, 0.1f));
            SetRect(overviewBtn.GetComponent<RectTransform>(), 1f, 0.5f, 1f, 0.5f, -490f, -24f, -350f, 24f);

            Button statsBtn = CreateButton(header.transform, "StatsBtn", "PLAYER STATS", palette.accentPurple, Color.white);
            SetRect(statsBtn.GetComponent<RectTransform>(), 1f, 0.5f, 1f, 0.5f, -334f, -24f, -166f, 24f);

            Button refreshBtn = CreateButton(header.transform, "RefreshBtn", "REFRESH", palette.accentGreen, new Color(0.03f, 0.08f, 0.05f));
            SetRect(refreshBtn.GetComponent<RectTransform>(), 1f, 0.5f, 1f, 0.5f, -150f, -24f, -28f, 24f);

            // Bottom Hover Info Bar
            GameObject hoverBar = CreatePanel(canvasGo.transform, "HoverBanner", palette.panelSurface);
            SetRect(hoverBar.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 0f, 0f, 0f, 50f);
            TextMeshProUGUI hoverLbl = CreateUITMP(hoverBar.transform, "HoverText", "", 16, FontStyles.Normal, palette.textPrimary, TextAlignmentOptions.Center);
            SetRect(hoverLbl.rectTransform, 0f, 0f, 1f, 1f, 24f, 0f, -24f, 0f);

            // Right Leaderboard List Panel
            GameObject listPanel = CreatePanel(canvasGo.transform, "LeaderboardPanel", palette.panelSurface);
            SetRect(listPanel.GetComponent<RectTransform>(), 1f, 0f, 1f, 1f, -540f, 70f, -24f, -106f);
            CanvasGroup listGroup = listPanel.AddComponent<CanvasGroup>();

            TextMeshProUGUI listTitle = CreateUITMP(listPanel.transform, "ListTitle", "RANKINGS", 22, FontStyles.Bold, palette.accentGold, TextAlignmentOptions.MidlineLeft);
            SetRect(listTitle.rectTransform, 0f, 1f, 1f, 1f, 22f, -56f, -22f, -14f);

            TMP_InputField search = CreateInputField(listPanel.transform, "SearchInput", "Search player...");
            SetRect(search.GetComponent<RectTransform>(), 0f, 1f, 0.58f, 1f, 20f, -106f, -6f, -64f);

            TMP_Dropdown sort = CreateDropdown(listPanel.transform, "SortDropdown", new string[] { "High Score", "Games Played", "Avg Score", "Username" });
            SetRect(sort.GetComponent<RectTransform>(), 0.58f, 1f, 1f, 1f, 6f, -106f, -20f, -64f);

            // ScrollRect
            GameObject scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(listPanel.transform, false);
            SetRect(scrollGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 18f, 18f, -18f, -120f);
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.08f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = scrollGo.GetComponent<RectTransform>();
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;

            // Right Player Statistics Panel
            GameObject statsPanelGo = CreatePanel(canvasGo.transform, "StatsPanel", palette.panelSurface);
            SetRect(statsPanelGo.GetComponent<RectTransform>(), 0f, 0f, 0.42f, 1f, 24f, 70f, 0f, -106f);
            CanvasGroup statsGroup = statsPanelGo.AddComponent<CanvasGroup>();
            statsGroup.alpha = 0f;
            statsPanelGo.SetActive(false);

            TextMeshProUGUI sUser = CreateUITMP(statsPanelGo.transform, "Username", "Player", 32, FontStyles.Bold, palette.textPrimary, TextAlignmentOptions.MidlineLeft);
            SetRect(sUser.rectTransform, 0f, 1f, 0.7f, 1f, 26f, -64f, 0f, -18f);

            TextMeshProUGUI sName = CreateUITMP(statsPanelGo.transform, "FullName", "Name", 18, FontStyles.Normal, palette.textMuted, TextAlignmentOptions.MidlineLeft);
            SetRect(sName.rectTransform, 0f, 1f, 0.7f, 1f, 26f, -92f, 0f, -62f);

            TextMeshProUGUI sRank = CreateUITMP(statsPanelGo.transform, "RankBadge", "RANK #1", 20, FontStyles.Bold, palette.accentGold, TextAlignmentOptions.MidlineRight);
            SetRect(sRank.rectTransform, 0.65f, 1f, 1f, 1f, 0f, -70f, -26f, -22f);

            TextMeshProUGUI bestHdr = CreateUITMP(statsPanelGo.transform, "BestHdr", "PERSONAL BEST", 14, FontStyles.Bold, palette.textMuted, TextAlignmentOptions.MidlineLeft);
            SetRect(bestHdr.rectTransform, 0f, 1f, 0.5f, 1f, 26f, -128f, 0f, -104f);

            TextMeshProUGUI bestVal = CreateUITMP(statsPanelGo.transform, "BestValue", "0", 42, FontStyles.Bold, palette.accentGold, TextAlignmentOptions.MidlineLeft);
            SetRect(bestVal.rectTransform, 0f, 1f, 0.6f, 1f, 26f, -178f, 0f, -126f);
            AnimatedCounterText bestCounter = bestVal.gameObject.AddComponent<AnimatedCounterText>();

            TextMeshProUGUI pctLbl = CreateUITMP(statsPanelGo.transform, "PercentileLabel", "Top 10%", 16, FontStyles.Bold, palette.accentGreen, TextAlignmentOptions.MidlineRight);
            SetRect(pctLbl.rectTransform, 0.6f, 1f, 1f, 1f, 0f, -162f, -26f, -132f);

            GameObject barBg = CreatePanel(statsPanelGo.transform, "PercentileBg", new Color(1f, 1f, 1f, 0.10f));
            SetRect(barBg.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 26f, -196f, -26f, -184f);
            GameObject barFillGo = new GameObject("PercentileFill", typeof(RectTransform), typeof(Image));
            barFillGo.transform.SetParent(barBg.transform, false);
            SetRect(barFillGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
            Image pctFill = barFillGo.GetComponent<Image>();
            pctFill.color = palette.accentGreen;
            pctFill.type = Image.Type.Filled;
            pctFill.fillMethod = Image.FillMethod.Horizontal;

            TextMeshProUGUI gamesLbl = CreateMiniStat(statsPanelGo.transform, "Games", "GAMES", 26f, -278f, 175f, palette);
            TextMeshProUGUI avgLbl = CreateMiniStat(statsPanelGo.transform, "Avg", "AVG SCORE", 215f, -278f, 175f, palette);
            TextMeshProUGUI linesLbl = CreateMiniStat(statsPanelGo.transform, "Lines", "LINES", 404f, -278f, 175f, palette);
            TextMeshProUGUI lvlLbl = CreateMiniStat(statsPanelGo.transform, "Level", "BEST LVL", 593f, -278f, 175f, palette);

            TextMeshProUGUI trendLbl = CreateUITMP(statsPanelGo.transform, "TrendLabel", "", 16, FontStyles.Bold, palette.accentCyan, TextAlignmentOptions.MidlineLeft);
            SetRect(trendLbl.rectTransform, 0f, 1f, 1f, 1f, 26f, -314f, -26f, -286f);

            GameObject chartBox = CreatePanel(statsPanelGo.transform, "ChartBox", palette.cardSurface);
            SetRect(chartBox.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 26f, -540f, -26f, -326f);

            GameObject lineGo = new GameObject("ScoreLineChart", typeof(RectTransform), typeof(ScoreLineChartUI));
            lineGo.transform.SetParent(chartBox.transform, false);
            SetRect(lineGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 10f, 10f, -10f, -10f);
            ScoreLineChartUI lineChart = lineGo.GetComponent<ScoreLineChartUI>();

            TextMeshProUGUI chartEmpty = CreateUITMP(chartBox.transform, "ChartEmpty", "No match history yet", 16, FontStyles.Normal, palette.textMuted, TextAlignmentOptions.Center);
            SetRect(chartEmpty.rectTransform, 0f, 0f, 1f, 1f, 20f, 10f, -20f, -10f);

            TextMeshProUGUI histTitle = CreateUITMP(statsPanelGo.transform, "HistoryTitle", "RECENT MATCHES", 14, FontStyles.Bold, palette.textMuted, TextAlignmentOptions.MidlineLeft);
            SetRect(histTitle.rectTransform, 0f, 1f, 1f, 1f, 26f, -578f, -26f, -552f);

            TextMeshProUGUI histList = CreateUITMP(statsPanelGo.transform, "HistoryList", "", 15, FontStyles.Normal, palette.textPrimary, TextAlignmentOptions.TopLeft);
            SetRect(histList.rectTransform, 0f, 0f, 1f, 1f, 26f, 20f, -26f, -584f);

            StatsPanelController statsCtrl = statsPanelGo.AddComponent<StatsPanelController>();
            statsCtrl.Configure(sUser, sName, sRank, bestCounter, gamesLbl, avgLbl, linesLbl, lvlLbl, trendLbl, pctFill, pctLbl, lineChart, chartEmpty, histList);

            LeaderboardUIController uiCtrl = canvasGo.AddComponent<LeaderboardUIController>();
            uiCtrl.Configure(listGroup, statsGroup, statsCtrl, status, hoverLbl, search, sort, refreshBtn, overviewBtn, statsBtn, rowPrefab, contentGo.transform);
            return uiCtrl;
        }

        private static void RegisterSceneInBuildSettings()
        {
            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        // ==================== UI Helpers ====================

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static TextMeshPro CreateWorldTMP(Transform parent, string name, string text, float size, Vector3 localPos, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
            return tmp;
        }

        private static TextMeshProUGUI CreateUITMP(Transform parent, string name, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.richText = true;
            return tmp;
        }

        private static TextMeshProUGUI CreateMiniStat(Transform parent, string name, string label, float left, float bottom, float width, ThemePalette palette)
        {
            GameObject card = CreatePanel(parent, name + "Card", palette.cardSurface);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(left, bottom);
            rt.sizeDelta = new Vector2(width, 66f);

            TextMeshProUGUI lbl = CreateUITMP(card.transform, "Lbl", label, 12, FontStyles.Bold, palette.textMuted, TextAlignmentOptions.Center);
            SetRect(lbl.rectTransform, 0f, 0.52f, 1f, 1f, 4f, 0f, -4f, -4f);

            TextMeshProUGUI val = CreateUITMP(card.transform, "Val", "—", 24, FontStyles.Bold, palette.accentCyan, TextAlignmentOptions.Center);
            SetRect(val.rectTransform, 0f, 0f, 1f, 0.58f, 4f, 4f, -4f, 0f);
            return val;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bg, Color fg)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bg;
            TextMeshProUGUI txt = CreateUITMP(go.transform, "Label", label, 15, FontStyles.Bold, fg, TextAlignmentOptions.Center);
            SetRect(txt.rectTransform, 0f, 0f, 1f, 1f, 6f, 0f, -6f, 0f);
            return go.GetComponent<Button>();
        }

        private static TMP_InputField CreateInputField(Transform parent, string name, string placeholderText)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.11f, 0.95f);

            GameObject textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(go.transform, false);
            SetRect(textArea.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 12f, 4f, -12f, -4f);

            TextMeshProUGUI placeholder = CreateUITMP(textArea.transform, "Placeholder", placeholderText, 15, FontStyles.Italic, new Color(0.5f, 0.6f, 0.75f), TextAlignmentOptions.MidlineLeft);
            SetRect(placeholder.rectTransform, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);

            TextMeshProUGUI text = CreateUITMP(textArea.transform, "Text", "", 15, FontStyles.Normal, Color.white, TextAlignmentOptions.MidlineLeft);
            SetRect(text.rectTransform, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);

            TMP_InputField input = go.GetComponent<TMP_InputField>();
            input.textViewport = textArea.GetComponent<RectTransform>();
            input.placeholder = placeholder;
            input.textComponent = text;
            return input;
        }

        private static TMP_Dropdown CreateDropdown(Transform parent, string name, string[] options)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_Dropdown));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.11f, 0.95f);

            TextMeshProUGUI caption = CreateUITMP(go.transform, "Label", options[0], 15, FontStyles.Normal, Color.white, TextAlignmentOptions.MidlineLeft);
            SetRect(caption.rectTransform, 0f, 0f, 1f, 1f, 12f, 0f, -24f, 0f);

            TMP_Dropdown dd = go.GetComponent<TMP_Dropdown>();
            dd.captionText = caption;
            dd.options.Clear();
            foreach (string opt in options)
            {
                dd.options.Add(new TMP_Dropdown.OptionData(opt));
            }
            return dd;
        }

        private static void SetRect(RectTransform rt, float minX, float minY, float maxX, float maxY, float offMinX, float offMinY, float offMaxX, float offMaxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = new Vector2(offMinX, offMinY);
            rt.offsetMax = new Vector2(offMaxX, offMaxY);
        }
    }
}
#endif
