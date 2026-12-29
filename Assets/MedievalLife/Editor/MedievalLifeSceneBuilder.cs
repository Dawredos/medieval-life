using MedievalLife.Unity.Config;
using MedievalLife.Unity.Networking;
using MedievalLife.Unity.Rendering;
using MedievalLife.Unity.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedievalLife.Editor
{
    /// <summary>
    /// Creates a ready-to-run Medieval Life demo scene with bootstrap, graphics applier,
    /// camera, lighting, ground plane, and wired Bahasa Indonesia UI controllers.
    /// </summary>
    public static class MedievalLifeSceneBuilder
    {
        [MenuItem("Medieval Life/Buat Scene Demo (Siap Uji di Editor)")]
        public static void CreateDemoScene()
        {
            const string scenesFolder = "Assets/MedievalLife/Scenes";
            if (!AssetDatabase.IsValidFolder(scenesFolder))
            {
                AssetDatabase.CreateFolder("Assets/MedievalLife", "Scenes");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Ground plane placeholder for world testing
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Tanah_Awal_DesaDamai";
            ground.transform.localScale = new Vector3(12f, 1f, 12f);

            // Bootstrap + Graphics Applier
            GameObject sysObj = new GameObject("MedievalLife_System");
            MedievalLifeNetworkBootstrap bootstrap = sysObj.AddComponent<MedievalLifeNetworkBootstrap>();
            MedievalLifeGraphicsApplier gfxApplier = sysObj.AddComponent<MedievalLifeGraphicsApplier>();

            SerializedObject bootSo = new SerializedObject(bootstrap);
            bootSo.FindProperty("_sessionConfigAsset").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<NetworkSessionConfigSO>("Assets/MedievalLife/Resources/Config/NetworkSessionConfig.asset");
            bootSo.FindProperty("_graphicsConfigAsset").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GraphicsQualityConfigSO>("Assets/MedievalLife/Resources/Config/GraphicsQualityConfig.asset");
            bootSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject gfxSo = new SerializedObject(gfxApplier);
            gfxSo.FindProperty("_config").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GraphicsQualityConfigSO>("Assets/MedievalLife/Resources/Config/GraphicsQualityConfig.asset");
            gfxSo.ApplyModifiedPropertiesWithoutUndo();

            // EventSystem
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();

            // UI Canvas
            GameObject canvasObj = new GameObject("MedievalLife_HUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasObj.AddComponent<GraphicRaycaster>();

            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Header title
            Text title = CreateUiText(canvasObj.transform, "Judul", "MEDIEVAL LIFE — Panel Sosial, Quest & Dunia", defaultFont, 22, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(760f, 40f));
            title.color = new Color(0.96f, 0.88f, 0.62f);

            // Controllers + Summary panels
            GameObject socialObj = CreatePanel(canvasObj.transform, "Panel_Sosial", new Vector2(0f, 0.5f), new Vector2(160f, 0f), new Vector2(300f, 420f));
            SocialHudController socialCtrl = socialObj.AddComponent<SocialHudController>();
            Text friendsTxt = CreateUiText(socialObj.transform, "Ringkasan_Teman", "Daftar Teman", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(270f, 110f));
            Text partyTxt = CreateUiText(socialObj.transform, "Ringkasan_Party", "Party", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(270f, 100f));
            Text allyTxt = CreateUiText(socialObj.transform, "Ringkasan_Aliansi", "Aliansi", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(270f, 120f));
            WireField(socialCtrl, "_friendsSummaryText", friendsTxt);
            WireField(socialCtrl, "_partySummaryText", partyTxt);
            WireField(socialCtrl, "_allianceSummaryText", allyTxt);

            GameObject questObj = CreatePanel(canvasObj.transform, "Panel_Quest_NPC", new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(340f, 420f));
            QuestAndNpcHudController questCtrl = questObj.AddComponent<QuestAndNpcHudController>();
            Text progTxt = CreateUiText(questObj.transform, "Ringkasan_Progres", "Lv 1 | XP: 0 | Koin: 0", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -35f), new Vector2(310f, 40f));
            Text questTxt = CreateUiText(questObj.transform, "Daftar_Quest", "Quest Aktif", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -175f), new Vector2(310f, 220f));
            Text npcTxt = CreateUiText(questObj.transform, "Dialog_NPC", "Dialog NPC", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(310f, 100f));
            WireField(questCtrl, "_progressionSummaryText", progTxt);
            WireField(questCtrl, "_questListText", questTxt);
            WireField(questCtrl, "_npcBodyText", npcTxt);

            GameObject worldObj = CreatePanel(canvasObj.transform, "Panel_Dunia", new Vector2(1f, 0.5f), new Vector2(-160f, 0f), new Vector2(300f, 420f));
            WorldSystemsHudController worldCtrl = worldObj.AddComponent<WorldSystemsHudController>();
            Text facTxt = CreateUiText(worldObj.transform, "Ringkasan_Faksi", "Faksi Dunia", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(270f, 130f));
            Text setTxt = CreateUiText(worldObj.transform, "Ringkasan_Permukiman", "Permukiman", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(270f, 90f));
            Text cbtTxt = CreateUiText(worldObj.transform, "Ringkasan_Tempur", "HP: 100/100 | Stamina: 100/100", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(270f, 40f));
            Text stgTxt = CreateUiText(worldObj.transform, "Ringkasan_Gudang", "Gudang Aliansi", defaultFont, 14, TextAnchor.UpperLeft,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -355f), new Vector2(270f, 90f));
            WireField(worldCtrl, "_factionSummaryText", facTxt);
            WireField(worldCtrl, "_settlementSummaryText", setTxt);
            WireField(worldCtrl, "_combatSummaryText", cbtTxt);
            WireField(worldCtrl, "_storageSummaryText", stgTxt);

            // Demo session helper to immediately populate a local preview player in Play mode
            LocalDemoPlayerInitializer demo = sysObj.AddComponent<LocalDemoPlayerInitializer>();
            WireField(demo, "_socialHud", socialCtrl);
            WireField(demo, "_questHud", questCtrl);
            WireField(demo, "_worldHud", worldCtrl);

            string scenePath = scenesFolder + "/MedievalLife_Demo.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            Debug.Log("[Medieval Life] Scene demo tersimpan di " + scenePath);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.08f, 0.07f, 0.06f, 0.78f);
            return go;
        }

        private static Text CreateUiText(
            Transform parent, string name, string content, Font font, int size, TextAnchor align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 dimensions)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = dimensions;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = Color.white;
            txt.text = content;
            return txt;
        }

        private static void WireField(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
