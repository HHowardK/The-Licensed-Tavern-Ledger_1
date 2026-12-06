#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 放到 Assets/Editor/FanLouUISceneBuilder.cs
/// 在 Unity 頂部選單點擊「FanLou > Build Complete Counter UI (1920x1080)」
/// 即可一鍵生成 S0~S5 所有教學與遊戲面板，並自動將所有欄位綁定至 FanLouCounterManager。
/// </summary>
public static class FanLouUISceneBuilder
{
    private const string ScenePath = "Assets/Scenes/FanLouCounter.unity";
    private const string UiFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/NotoSansTC SDF.asset";

    private static readonly Color BgDarkWood = new Color32(0x1E, 0x16, 0x12, 0xFF);
    private static readonly Color PanelLacquer = new Color32(0x2C, 0x20, 0x1B, 0xEB);
    private static readonly Color CardParchment = new Color32(0xF4, 0xE8, 0xD1, 0xFF);
    private static readonly Color BorderBrass = new Color32(0xD4, 0xAF, 0x37, 0xFF);
    private static readonly Color TextCream = new Color32(0xF7, 0xEF, 0xE2, 0xFF);
    private static readonly Color TextInk = new Color32(0x23, 0x19, 0x15, 0xFF);
    private static readonly Color AccentVermilion = new Color32(0xC8, 0x3E, 0x2B, 0xFF);
    private static readonly Color TutorialBlue = new Color32(0x1D, 0x35, 0x57, 0xFF);
    private static readonly Color StatusGray = new Color32(0x6E, 0x65, 0x5F, 0xFF);
    private static readonly Color HardwareGreen = new Color32(0x1E, 0x3A, 0x2F, 0xFF);

    [MenuItem("FanLou/Build Complete Counter UI (1920x1080)")]
    public static void BuildCompleteUI()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgDarkWood;
        cam.orthographic = true;
        camGo.tag = "MainCamera";
        camGo.AddComponent<AudioListener>();

        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();

        var canvasGo = new GameObject("Canvas_FanLou");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        CreateImagePanel(canvasGo.transform, "Bg_FullScreen", Vector2.zero, new Vector2(1920, 1080), BgDarkWood);

        var header = CreateImagePanel(canvasGo.transform, "TopHeaderBar", new Vector2(0, 495), new Vector2(1920, 90), PanelLacquer);
        CreateText(header.transform, "Txt_ShopTitle", "東京樊樓・正店批發櫃枱", new Vector2(-560, 0), new Vector2(720, 70), 34, BorderBrass, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        CreateText(header.transform, "Txt_StepFlow", "① 驗酒牌  ▶  ② 聽報單  ▶  ③ 撥算盤  ▶  ④ 收銅錢  ▶  ⑤ 領賞酒", new Vector2(160, 0), new Vector2(880, 70), 26, TextCream, TextAlignmentOptions.MidlineRight, FontStyles.Normal);
        CreateText(header.transform, "Txt_IdleTimeoutHint", "ESC 重置", new Vector2(820, 0), new Vector2(200, 70), 24, BorderBrass, TextAlignmentOptions.MidlineRight, FontStyles.Normal);

        var gmGo = new GameObject("GameManager");
        var mgr = gmGo.AddComponent<FanLouCounterManager>();

        // S0: Idle
        var pS0 = CreateImagePanel(canvasGo.transform, "Panel_S0_Idle", new Vector2(0, -30), new Vector2(1800, 880), PanelLacquer);
        CreateText(pS0.transform, "Txt_S0_Title", "樊樓晨光・開市迎客", new Vector2(0, 180), new Vector2(1400, 110), 72, BorderBrass, TextAlignmentOptions.Center, FontStyles.Normal);
        CreateText(pS0.transform, "Txt_S0_Subtitle", "北宋宣和年間・東京汴梁七十二正店之首\n玩家身分：樊樓櫃枱掌櫃兼量酒博士", new Vector2(0, 30), new Vector2(1400, 120), 34, TextCream, TextAlignmentOptions.Center, FontStyles.Normal);
        var s0Cue = CreateImagePanel(pS0.transform, "Box_PaperweightCue", new Vector2(0, -180), new Vector2(1200, 150), TutorialBlue);
        CreateText(s0Cue.transform, "Txt_S0_Prompt", "【開市引導】請輕觸櫃枱上的「銅鎮紙」(SPACE) 上崗當值", Vector2.zero, new Vector2(1140, 130), 36, TextCream, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.panelIdle = pS0;

        // S1: SelectToken
        var pS1 = CreateImagePanel(canvasGo.transform, "Panel_S1_SelectToken", new Vector2(0, -30), new Vector2(1800, 880), PanelLacquer);
        CreateText(pS1.transform, "Txt_S1_Title", "步驟一：驗看批發酒牌（酒令）", new Vector2(0, 340), new Vector2(1400, 80), 52, BorderBrass, TextAlignmentOptions.Center, FontStyles.Normal);
        var s1TutBox = CreateImagePanel(pS1.transform, "Box_TokenTutorial", new Vector2(0, 175), new Vector2(1600, 170), TutorialBlue);
        mgr.txtTokenTutorial = CreateText(s1TutBox.transform, "Txt_TokenTutorial", "", Vector2.zero, new Vector2(1520, 150), 28, TextCream, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);

        var c1 = CreateImagePanel(pS1.transform, "Card_Token_PaiHu", new Vector2(-540, -140), new Vector2(480, 360), CardParchment);
        CreateText(c1.transform, "Txt_Card1", "【拍戶・榆木牌】\n\n難度：★☆☆（加法）\n買家：張老四\n\n將木牌放入驗牌槽 (↑)", Vector2.zero, new Vector2(440, 320), 30, TextInk, TextAlignmentOptions.Center, FontStyles.Normal);

        var c2 = CreateImagePanel(pS1.transform, "Card_Token_JiaoDian", new Vector2(0, -140), new Vector2(480, 360), CardParchment);
        CreateText(c2.transform, "Txt_Card2", "【腳店・湘竹牌】\n\n難度：★★☆（乘法）\n買家：孫二娘\n\n將竹牌放入驗牌槽 (↓)", Vector2.zero, new Vector2(440, 320), 30, TextInk, TextAlignmentOptions.Center, FontStyles.Normal);

        var c3 = CreateImagePanel(pS1.transform, "Card_Token_BigJiaoDian", new Vector2(540, -140), new Vector2(480, 360), CardParchment);
        CreateText(c3.transform, "Txt_Card3", "【大腳店・鎏金銅牌】\n\n難度：★★★（乘加混合）\n買家：趙員外\n\n將銅牌放入驗牌槽 (→)", Vector2.zero, new Vector2(440, 320), 30, TextInk, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.panelSelectToken = pS1;

        // S2: BuyerOrder
        var pS2 = CreateImagePanel(canvasGo.transform, "Panel_S2_BuyerOrder", new Vector2(0, -30), new Vector2(1800, 880), PanelLacquer);
        var s2Left = CreateImagePanel(pS2.transform, "Left_BuyerCard", new Vector2(-490, 0), new Vector2(700, 760), BgDarkWood);
        mgr.txtBuyerTitle = CreateText(s2Left.transform, "Txt_BuyerTitle", "買家名稱", new Vector2(0, 260), new Vector2(640, 90), 38, BorderBrass, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.txtWineName = CreateText(s2Left.transform, "Txt_WineName", "批發酒品", new Vector2(0, 160), new Vector2(640, 70), 32, AccentVermilion, TextAlignmentOptions.Center, FontStyles.Normal);
        var triviaBox = CreateImagePanel(s2Left.transform, "Box_TriviaCard", new Vector2(0, -120), new Vector2(620, 360), CardParchment);
        mgr.txtTrivia = CreateText(triviaBox.transform, "Txt_Trivia", "宋代酒文化小知識", Vector2.zero, new Vector2(570, 320), 26, TextInk, TextAlignmentOptions.TopLeft, FontStyles.Normal);

        var s2Right = CreateImagePanel(pS2.transform, "Right_DialogueAndTip", new Vector2(390, 0), new Vector2(960, 760), BgDarkWood);
        mgr.txtDialogue = CreateText(s2Right.transform, "Txt_Dialogue", "買家對白", new Vector2(0, 160), new Vector2(880, 300), 34, TextCream, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        mgr.txtDialogue.lineSpacing = 10f;
        var masterTipBox = CreateImagePanel(s2Right.transform, "Box_MasterTip", new Vector2(0, -100), new Vector2(880, 180), TutorialBlue);
        mgr.txtMasterTip = CreateText(masterTipBox.transform, "Txt_MasterTip", "老掌櫃提點", Vector2.zero, new Vector2(830, 150), 28, TextCream, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        CreateText(s2Right.transform, "Txt_S2_ContinuePrompt", "請輕觸【銅鎮紙】(SPACE) 進入算盤結算 ▶", new Vector2(0, -280), new Vector2(880, 80), 32, BorderBrass, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.panelBuyerOrder = pS2;

        // S3: AbacusCalc
        var pS3 = CreateImagePanel(canvasGo.transform, "Panel_S3_AbacusCalc", new Vector2(0, -30), new Vector2(1800, 880), PanelLacquer);
        var s3Left = CreateImagePanel(pS3.transform, "Left_FormulaPaper", new Vector2(-440, 0), new Vector2(800, 780), CardParchment);
        mgr.txtS3BuyerHeader = CreateText(s3Left.transform, "Txt_S3_BuyerHeader", "買家計價單", new Vector2(0, 290), new Vector2(720, 80), 32, TextInk, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.txtFormula = CreateText(s3Left.transform, "Txt_Formula", "4 + 3 = ?", new Vector2(0, 110), new Vector2(720, 160), 76, AccentVermilion, TextAlignmentOptions.Center, FontStyles.Bold);
        var ruleBox = CreateImagePanel(s3Left.transform, "Box_AbacusRule", new Vector2(0, -170), new Vector2(730, 320), TutorialBlue);
        mgr.txtAbacusRule = CreateText(ruleBox.transform, "Txt_AbacusRule", "", Vector2.zero, new Vector2(680, 290), 26, TextCream, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);

        var s3Right = CreateImagePanel(pS3.transform, "Right_AbacusMonitor", new Vector2(430, 0), new Vector2(860, 780), BgDarkWood);
        var tenBox = CreateImagePanel(s3Right.transform, "Indicator_TenDigit", new Vector2(-200, 190), new Vector2(360, 220), StatusGray);
        mgr.imgTenDigitStatus = tenBox.GetComponent<Image>();
        CreateText(tenBox.transform, "Txt_TenLabel", "【十位檔】\nMakey: A=2, S=3", Vector2.zero, new Vector2(330, 190), 30, TextCream, TextAlignmentOptions.Center, FontStyles.Normal);

        var oneBox = CreateImagePanel(s3Right.transform, "Indicator_OneDigit", new Vector2(200, 190), new Vector2(360, 220), StatusGray);
        mgr.imgOneDigitStatus = oneBox.GetComponent<Image>();
        CreateText(oneBox.transform, "Txt_OneLabel", "【個位檔】\nMakey: D=1, F=5, G=7", Vector2.zero, new Vector2(330, 190), 30, TextCream, TextAlignmentOptions.Center, FontStyles.Normal);

        mgr.sliderHoldProgress = CreateProgressSlider(s3Right.transform, "Slider_HoldProgress", new Vector2(0, -10), new Vector2(760, 50));
        CreateText(s3Right.transform, "Txt_HoldHint", "十位與個位同時亮綠燈後，請保持算珠不動 1.5 秒鎖定帳目", new Vector2(0, -80), new Vector2(780, 60), 24, BorderBrass, TextAlignmentOptions.Center, FontStyles.Normal);

        var hint10sBox = CreateImagePanel(s3Right.transform, "Panel_AbacusHint10s", new Vector2(0, -240), new Vector2(780, 190), AccentVermilion);
        mgr.panelAbacusHint10s = hint10sBox;
        mgr.txtAbacusHint10s = CreateText(hint10sBox.transform, "Txt_AbacusHint10s", "10秒老掌櫃撥珠提示", Vector2.zero, new Vector2(730, 160), 26, TextCream, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        hint10sBox.SetActive(false);
        mgr.panelOrderAndAbacus = pS3;

        // S4: CollectCoin
        var pS4 = CreateImagePanel(canvasGo.transform, "Panel_S4_CollectCoin", new Vector2(0, -30), new Vector2(1800, 880), PanelLacquer);
        var billBox = CreateImagePanel(pS4.transform, "Box_StampedBill", new Vector2(0, 100), new Vector2(1300, 460), CardParchment);
        CreateText(billBox.transform, "Txt_SealStamp", "【樊樓公憑・帳目無誤】", new Vector2(0, 140), new Vector2(1100, 90), 50, AccentVermilion, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.txtS4Dialogue = CreateText(billBox.transform, "Txt_S4_Dialogue", "買家結算台詞", new Vector2(0, 15), new Vector2(1180, 120), 34, TextInk, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.txtCoinProgress = CreateText(billBox.transform, "Txt_CoinProgress", "已收銅錢：0 / 3 枚", new Vector2(0, -130), new Vector2(900, 100), 56, AccentVermilion, TextAlignmentOptions.Center, FontStyles.Bold);

        var coinTutBox = CreateImagePanel(pS4.transform, "Box_CoinTutorial", new Vector2(0, -250), new Vector2(1300, 160), TutorialBlue);
        mgr.txtCoinTutorial = CreateText(coinTutBox.transform, "Txt_CoinTutorial", "", Vector2.zero, new Vector2(1220, 130), 28, TextCream, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.panelCollectCoin = pS4;

        // S5: Complete
        var pS5 = CreateImagePanel(canvasGo.transform, "Panel_S5_Complete", new Vector2(0, -30), new Vector2(1800, 880), PanelLacquer);
        CreateText(pS5.transform, "Txt_S5_Title", "銀貨兩訖・發籌出酒", new Vector2(0, 220), new Vector2(1300, 100), 68, BorderBrass, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.txtS5Dialogue = CreateText(pS5.transform, "Txt_S5_Dialogue", "完成台詞", new Vector2(0, 50), new Vector2(1400, 140), 36, TextCream, TextAlignmentOptions.Center, FontStyles.Normal);
        var dispBox = CreateImagePanel(pS5.transform, "Box_DispenseNotice", new Vector2(0, -120), new Vector2(1200, 150), HardwareGreen);
        CreateText(dispBox.transform, "Txt_DispenseNotice", "實體出酒裝置啟動中：請將酒杯置於出酒口接取樊樓賞酒", Vector2.zero, new Vector2(1120, 120), 32, TextCream, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.txtS5Countdown = CreateText(pS5.transform, "Txt_S5_Countdown", "15 秒後自動返回開市畫面", new Vector2(0, -290), new Vector2(1200, 70), 26, BorderBrass, TextAlignmentOptions.Center, FontStyles.Normal);
        mgr.panelComplete = pS5;

        pS1.SetActive(false);
        pS2.SetActive(false);
        pS3.SetActive(false);
        pS4.SetActive(false);
        pS5.SetActive(false);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildScene(ScenePath);

        Selection.activeGameObject = gmGo;
        Debug.Log("[FanLouUISceneBuilder] 已成功建立 1920x1080 樊樓互動系統 UI 並完成所有欄位綁定！");
    }

    private static void EnsureBuildScene(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(entry => entry.path == scenePath)) return;
        scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static GameObject CreateImagePanel(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        return go;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string content, Vector2 anchoredPos, Vector2 size, int fontSize, Color color, TextAlignmentOptions align, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        var uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontPath);
        if (uiFont != null)
            tmp.font = uiFont;
        return tmp;
    }

    private static Slider CreateProgressSlider(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
    {
        var sliderGo = CreateImagePanel(parent, name, anchoredPos, size, new Color32(0x14, 0x0F, 0x0D, 0xFF));
        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        var faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.offsetMin = new Vector2(6, 6);
        faRt.offsetMax = new Vector2(-6, -6);

        var fillGo = CreateImagePanel(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, BorderBrass);
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        var slider = sliderGo.AddComponent<Slider>();
        slider.interactable = false;
        slider.fillRect = fillRt;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        return slider;
    }
}
#endif
