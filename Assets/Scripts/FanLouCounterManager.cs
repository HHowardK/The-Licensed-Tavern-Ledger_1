using System;
using System.IO.Ports;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class FanLouCounterManager : MonoBehaviour
{
    public enum GameState { Idle, SelectToken, BuyerOrder, AbacusCalc, CollectCoin, Complete }
    public enum BuyerType { None, PaiHu, JiaoDian, BigJiaoDian }

    [Header("狀態檢視")]
    public GameState currentState = GameState.Idle;
    public BuyerType currentBuyer = BuyerType.None;

    [Header("6 大主階段 UI 面板 (S0 ~ S5)")]
    public GameObject panelIdle;            // S0: 待機開市
    public GameObject panelSelectToken;     // S1: 驗酒牌 + 放置教學
    public GameObject panelBuyerOrder;      // S2: 買家報單 + 老掌櫃計價提示
    public GameObject panelOrderAndAbacus;  // S3: 算盤結算 + 算盤教學 + 10秒提示
    public GameObject panelCollectCoin;     // S4: 朱印核帳 + 投幣教學
    public GameObject panelComplete;        // S5: 銀貨兩訖 + 出酒倒數

    [Header("S1: 酒牌放置教學 UI")]
    public TextMeshProUGUI txtTokenTutorial;

    [Header("S2: 買家報單與老掌櫃提點 UI")]
    public TextMeshProUGUI txtBuyerTitle;
    public TextMeshProUGUI txtWineName;
    public TextMeshProUGUI txtDialogue;
    public TextMeshProUGUI txtMasterTip;
    public TextMeshProUGUI txtTrivia;

    [Header("S3: 算盤結算與雙層教學 UI")]
    public TextMeshProUGUI txtS3BuyerHeader;
    public TextMeshProUGUI txtFormula;
    public TextMeshProUGUI txtAbacusRule;
    public Slider sliderHoldProgress;
    public Image imgTenDigitStatus;
    public Image imgOneDigitStatus;
    public GameObject panelAbacusHint10s;
    public TextMeshProUGUI txtAbacusHint10s;

    [Header("S4: 蓋印與收錢教學 UI")]
    public TextMeshProUGUI txtS4Dialogue;
    public TextMeshProUGUI txtCoinProgress;
    public TextMeshProUGUI txtCoinTutorial;
    public int targetCoins = 3;

    [Header("S5: 完成與出酒 UI")]
    public TextMeshProUGUI txtS5Dialogue;
    public TextMeshProUGUI txtS5Countdown;

    [Header("計時與防呆參數")]
    public float requiredHoldTime = 1.5f;
    public float abacusAutoHintDelay = 10f;
    public float buyerOrderAutoAdvance = 5f;
    public float coinDebounceInterval = 0.25f;
    public float completeAutoResetTime = 15f;
    public float inactivityTimeout = 90f;

    [Header("Arduino 實體出液設定 (S5)")]
    public bool enableArduino = false;
    public string portName = "/dev/cu.usbmodem1101"; // macOS 範例；Windows 可改為 "COM3"
    public int baudRate = 9600;
    public string dispenseCommand = "DISPENSE\n";

    private float abacusHoldTimer = 0f;
    private float abacusElapsedTimer = 0f;
    private float buyerOrderElapsedTimer = 0f;
    private float lastCoinTime = -10f;
    private float completeTimer = 0f;
    private float inactivityTimer = 0f;
    private int currentCoins = 0;
    private string currentFormulaSolved = "";

    private SerialPort serialPort;

    private static readonly Color ColorActiveGreen = new Color(0.30f, 0.69f, 0.31f, 1f);
    private static readonly Color ColorInactiveGray = new Color(0.43f, 0.40f, 0.37f, 1f);

    void Start()
    {
        InitStaticTutorialTexts();
        InitArduino();
        ResetToIdle();
    }

    void Update()
    {
        if (Pressed(Key.Escape))
        {
            ResetToIdle();
            return;
        }

        if (AnyPressed())
        {
            inactivityTimer = 0f;
        }
        else if (currentState != GameState.Idle && currentState != GameState.Complete)
        {
            inactivityTimer += Time.deltaTime;
            if (inactivityTimer >= inactivityTimeout)
            {
                ResetToIdle();
                return;
            }
        }

        switch (currentState)
        {
            case GameState.Idle:
                HandleIdleInput();
                break;
            case GameState.SelectToken:
                HandleTokenInput();
                break;
            case GameState.BuyerOrder:
                HandleBuyerOrderInput();
                break;
            case GameState.AbacusCalc:
                HandleAbacusInput();
                break;
            case GameState.CollectCoin:
                HandleCoinInput();
                break;
            case GameState.Complete:
                HandleCompleteInput();
                break;
        }
    }

    private void InitStaticTutorialTexts()
    {
        SetText(txtTokenTutorial,
            "【步驟一：放置酒牌教學】\n1. 從桌面挑選一枚實體酒牌（木牌／竹牌／銅牌）\n2. 將酒牌背面銅箔朝下，對準凹槽平放入櫃枱中央的【驗牌槽】即可導通迎客");

        SetText(txtAbacusRule,
            "【步驟二：算盤撥珠教學】\n• 左檔為【十位】，右檔為【個位】\n• 橫樑上方「上珠」每顆 = 5；下方「下珠」每顆 = 1\n• 將算珠撥向中間橫樑即算數，十位與個位皆亮綠燈並保持 1.5 秒即可過關");

        SetText(txtCoinTutorial,
            "【步驟三：投幣入箱教學】請拿起櫃枱旁的仿古銅錢，對準右側【錢箱口】逐枚投入 3 枚銅錢完成結算。");
    }

    void SwitchState(GameState newState)
    {
        currentState = newState;
        inactivityTimer = 0f;

        if (panelIdle != null) panelIdle.SetActive(newState == GameState.Idle);
        if (panelSelectToken != null) panelSelectToken.SetActive(newState == GameState.SelectToken);
        if (panelBuyerOrder != null) panelBuyerOrder.SetActive(newState == GameState.BuyerOrder);
        if (panelOrderAndAbacus != null) panelOrderAndAbacus.SetActive(newState == GameState.AbacusCalc);
        if (panelCollectCoin != null) panelCollectCoin.SetActive(newState == GameState.CollectCoin);
        if (panelComplete != null) panelComplete.SetActive(newState == GameState.Complete);
    }

    void HandleIdleInput()
    {
        if (Pressed(Key.Space))
        {
            SwitchState(GameState.SelectToken);
        }
    }

    void HandleTokenInput()
    {
        if (Pressed(Key.UpArrow))
        {
            SetupBuyer(BuyerType.PaiHu);
        }
        else if (Pressed(Key.DownArrow))
        {
            SetupBuyer(BuyerType.JiaoDian);
        }
        else if (Pressed(Key.RightArrow))
        {
            SetupBuyer(BuyerType.BigJiaoDian);
        }
    }

    void SetupBuyer(BuyerType buyer)
    {
        currentBuyer = buyer;
        abacusHoldTimer = 0f;
        abacusElapsedTimer = 0f;
        buyerOrderElapsedTimer = 0f;

        if (sliderHoldProgress != null) sliderHoldProgress.value = 0f;
        if (imgTenDigitStatus != null) imgTenDigitStatus.color = ColorInactiveGray;
        if (imgOneDigitStatus != null) imgOneDigitStatus.color = ColorInactiveGray;
        if (panelAbacusHint10s != null) panelAbacusHint10s.SetActive(false);

        switch (buyer)
        {
            case BuyerType.PaiHu:
                SetText(txtBuyerTitle, "張老四・汴河橋頭拍戶（木牌）");
                SetText(txtWineName, "批發酒品：小槽新酒（散裝新釀）");
                SetText(txtDialogue, "「掌櫃早！小人今日在汴河碼頭擺攤，早上先提了 4 斗小槽新酒，午後船工多，想再加提 3 斗，勞煩掌櫃替小人算算今日一共幾斗？」");
                SetText(txtMasterTip, "【老掌櫃提點】拍戶零批採買，將早午兩筆酒數「相加」即可。請輕觸【銅鎮紙】(SPACE) 開始撥算盤！");
                SetText(txtTrivia, "【拍戶】宋代沒有固定大店面的巷弄小酒販稱為「拍戶」，自己不能釀酒，每日清晨須挑擔持木牌到樊樓等「正店」零批鮮酒回攤位叫賣。");
                SetText(txtS3BuyerHeader, "拍戶張老四・小槽新酒計價（目標：07）");
                SetText(txtFormula, "4 + 3 = ?");
                currentFormulaSolved = "4 + 3 = 07 斗";
                SetText(txtAbacusHint10s, "老掌櫃撥珠提示（目標 07）：【十位檔】保持空白不撥；【個位檔】請撥 1 顆上珠（5）＋ 2 顆下珠（2）靠向中間橫樑！");
                SetText(txtS4Dialogue, "「共計七斗小槽新酒！帳目分毫不差，這就將 3 枚銅錢投入櫃枱錢箱！」");
                SetText(txtS5Dialogue, "「銀貨兩訖！領過竹製酒籌，小槽新酒即刻出庫——請於下方出酒口品嚐樊樓鮮釀！」");
                targetCoins = 3;
                break;

            case BuyerType.JiaoDian:
                SetText(txtBuyerTitle, "孫二娘・馬行街孫記腳店掌櫃（竹牌）");
                SetText(txtWineName, "批發酒品：眉壽春（樊樓招牌熟酒）");
                SetText(txtDialogue, "「大掌櫃安好！今晚馬行街有幾桌文人雅集，指名要喝樊樓的『眉壽春』。小店想批 7 壇，每壇定價 3 貫，有勞掌櫃撥算盤核個總數！」");
                SetText(txtMasterTip, "【老掌櫃提點】腳店整壇批貨，請以「單價 × 壇數」結算總額。請輕觸【銅鎮紙】(SPACE) 開始撥算盤！");
                SetText(txtTrivia, "【正店與腳店】《東京夢華錄》記載汴京有七十二家獲准釀酒的「正店」，其餘上千家「腳店」皆須向正店批發酒水轉售。");
                SetText(txtS3BuyerHeader, "孫記腳店・眉壽春批發計價（目標：21）");
                SetText(txtFormula, "3 × 7 = ?");
                currentFormulaSolved = "3 × 7 = 21 貫";
                SetText(txtAbacusHint10s, "老掌櫃撥珠提示（目標 21）：【十位檔】往上撥 2 顆下珠（20）靠樑；【個位檔】往上撥 1 顆下珠（1）靠樑！");
                SetText(txtS4Dialogue, "「三七二十一貫！樊樓量酒博士果然快手，這就將 3 枚銅錢投入錢箱！」");
                SetText(txtS5Dialogue, "「銀貨兩訖！孫記腳店眉壽春七壇裝車完畢——請於下方出酒口接取今日賞酒！」");
                targetCoins = 3;
                break;

            case BuyerType.BigJiaoDian:
                SetText(txtBuyerTitle, "趙員外・潘樓街慶豐大腳店東家（銅牌）");
                SetText(txtWineName, "批發酒品：流香酒（樊樓頂級官釀陳酒）");
                SetText(txtDialogue, "「掌櫃久違！明日敝店包下整座彩棚辦登科喜宴，先訂 8 車頂級『流香酒』，每車 4 貫；另外加購 3 貫封壇花紅酒彩，煩請掌櫃算清總帳！」");
                SetText(txtMasterTip, "【老掌櫃提點】大腳店大單採買，請「先乘後加」算清總額。請輕觸【銅鎮紙】(SPACE) 開始撥算盤！");
                SetText(txtTrivia, "【迎酒與酒籌】宋代大酒樓批發新酒時會將酒車紮上彩綢、樂隊吹奏送貨，稱為「迎酒」；掌櫃核帳後會發給蓋有朱印的「酒籌」作為提貨憑證。");
                SetText(txtS3BuyerHeader, "慶豐大腳店・流香酒大單計價（目標：35）");
                SetText(txtFormula, "(4 × 8) + 3 = ?");
                currentFormulaSolved = "(4 × 8) + 3 = 35 貫";
                SetText(txtAbacusHint10s, "老掌櫃撥珠提示（目標 35）：【十位檔】往上撥 3 顆下珠（30）靠樑；【個位檔】往下撥 1 顆上珠（5）靠樑！");
                SetText(txtS4Dialogue, "「四八三十二，加三共計三十五貫！帳目清楚，這就奉上 3 枚銅錢入箱！」");
                SetText(txtS5Dialogue, "「銀貨兩訖！慶豐大腳店彩棚披紅裝車——頂級『流香』出酒，請於下方出酒口慢用！」");
                targetCoins = 3;
                break;
        }

        SwitchState(GameState.BuyerOrder);
    }

    void HandleBuyerOrderInput()
    {
        buyerOrderElapsedTimer += Time.deltaTime;
        bool autoAdvance = buyerOrderAutoAdvance > 0f && buyerOrderElapsedTimer >= buyerOrderAutoAdvance;
        if (Pressed(Key.Space) || autoAdvance)
        {
            EnterAbacus();
        }
    }

    void EnterAbacus()
    {
        abacusHoldTimer = 0f;
        abacusElapsedTimer = 0f;
        if (panelAbacusHint10s != null) panelAbacusHint10s.SetActive(false);
        SwitchState(GameState.AbacusCalc);
    }

    void HandleAbacusInput()
    {
        abacusElapsedTimer += Time.deltaTime;
        if (abacusElapsedTimer >= abacusAutoHintDelay && panelAbacusHint10s != null && !panelAbacusHint10s.activeSelf)
        {
            panelAbacusHint10s.SetActive(true);
        }

        bool tenCorrect = false;
        bool oneCorrect = false;

        // 依據買家檢測 Makey Makey 按鍵 (十位: A=2, S=3；個位: D=1, F=5, G=7)
        if (currentBuyer == BuyerType.PaiHu) // 目標: 07
        {
            tenCorrect = !Held(Key.A) && !Held(Key.S);
            oneCorrect = Held(Key.G);
        }
        else if (currentBuyer == BuyerType.JiaoDian) // 目標: 21
        {
            tenCorrect = Held(Key.A);
            oneCorrect = Held(Key.D);
        }
        else if (currentBuyer == BuyerType.BigJiaoDian) // 目標: 35
        {
            tenCorrect = Held(Key.S);
            oneCorrect = Held(Key.F);
        }

        if (imgTenDigitStatus != null) imgTenDigitStatus.color = tenCorrect ? ColorActiveGreen : ColorInactiveGray;
        if (imgOneDigitStatus != null) imgOneDigitStatus.color = oneCorrect ? ColorActiveGreen : ColorInactiveGray;

        // 算盤防抖動確認（需維持 1.5 秒）
        if (tenCorrect && oneCorrect)
        {
            abacusHoldTimer += Time.deltaTime;
            if (sliderHoldProgress != null) sliderHoldProgress.value = Mathf.Clamp01(abacusHoldTimer / requiredHoldTime);

            if (abacusHoldTimer >= requiredHoldTime)
            {
                SetText(txtFormula, currentFormulaSolved);
                currentCoins = 0;
                UpdateCoinUI();
                SwitchState(GameState.CollectCoin);
            }
        }
        else
        {
            abacusHoldTimer = 0f;
            if (sliderHoldProgress != null) sliderHoldProgress.value = 0f;
        }
    }

    void HandleCoinInput()
    {
        if (Pressed(Key.W) && (Time.time - lastCoinTime >= coinDebounceInterval))
        {
            lastCoinTime = Time.time;
            currentCoins++;
            UpdateCoinUI();

            if (currentCoins >= targetCoins)
            {
                completeTimer = completeAutoResetTime;
                SwitchState(GameState.Complete);
                TriggerArduinoDispense();
            }
        }
    }

    void HandleCompleteInput()
    {
        completeTimer -= Time.deltaTime;
        SetText(txtS5Countdown, $"{Mathf.CeilToInt(Mathf.Max(0f, completeTimer))} 秒後自動返回開市畫面（或輕觸【銅鎮紙】SPACE 立即返回）");

        if (Pressed(Key.Space) || completeTimer <= 0f)
        {
            ResetToIdle();
        }
    }

    public void ResetToIdle()
    {
        currentBuyer = BuyerType.None;
        abacusHoldTimer = 0f;
        abacusElapsedTimer = 0f;
        buyerOrderElapsedTimer = 0f;
        currentCoins = 0;
        inactivityTimer = 0f;

        if (sliderHoldProgress != null) sliderHoldProgress.value = 0f;
        if (panelAbacusHint10s != null) panelAbacusHint10s.SetActive(false);
        UpdateCoinUI();
        SwitchState(GameState.Idle);
    }

    private void UpdateCoinUI()
    {
        SetText(txtCoinProgress, $"已收銅錢：{currentCoins} / {targetCoins} 枚");
    }

    private void SetText(TextMeshProUGUI target, string content)
    {
        if (target != null) target.text = content;
    }

    private static bool Pressed(Key key)
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard[key].wasPressedThisFrame;
    }

    private static bool Held(Key key)
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard[key].isPressed;
    }

    private static bool AnyPressed()
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard.anyKey.wasPressedThisFrame;
    }

    private void InitArduino()
    {
        if (!enableArduino) return;

        try
        {
            serialPort = new SerialPort(portName, baudRate);
            serialPort.ReadTimeout = 100;
            serialPort.Open();
            Debug.Log($"[FanLou] Arduino 已連接：{portName}");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FanLou] 無法開啟序列埠 {portName}：{ex.Message}");
        }
    }

    private void TriggerArduinoDispense()
    {
        if (!enableArduino || serialPort == null || !serialPort.IsOpen) return;

        try
        {
            serialPort.Write(dispenseCommand);
            Debug.Log($"[FanLou] 已發送出液指令：{dispenseCommand.Trim()}");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FanLou] 發送 Arduino 指令失敗：{ex.Message}");
        }
    }

    void OnApplicationQuit()
    {
        CloseArduino();
    }

    void OnDestroy()
    {
        CloseArduino();
    }

    private void CloseArduino()
    {
        if (serialPort != null && serialPort.IsOpen)
        {
            try
            {
                serialPort.Close();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FanLou] 關閉序列埠失敗：{ex.Message}");
            }
        }
    }
}
