using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanBloom
{
    /// <summary>
    /// 레벨 안의 메뉴(글자 없음): 일시정지(Esc), 5분 경과(이어하기), 청소 완료.
    /// 버튼은 아이콘 — 재생=계속/이어하기, 둥근 화살표=다시 시작, 집=나가기, 카트=상점.
    /// 다시 시작과 집은 ConfirmDialog로 한 번 더 확인한다.
    /// </summary>
    public class GameMenuUI : MonoBehaviour
    {
        public ConfirmDialog confirm;
        public Sprite restartIcon, homeIcon;

        [Header("일시정지")]
        public GameObject pausePanel;
        public Button resumeButton;
        public Button pauseRestartButton;
        public Button pauseHomeButton;
        [Tooltip("일시정지 창 오른쪽 위 X = 계속하기")]
        public Button pauseCloseButton;
        [Tooltip("화면 오른쪽 위 일시정지 버튼(선택)")]
        public Button pauseOpenButton;

        [Header("5분 경과")]
        public GameObject timeOverPanel;
        public Button continueButton;
        public Button timeOverRestartButton;
        public Button timeOverHomeButton;

        [Header("청소 완료")]
        public GameObject clearPanel;
        public Image clearStampIcon;     // 5분 안에 완료 → 꽃 도장
        public RectTransform clearCoinRow;
        public Image clearCoinTemplate;  // 보상 코인 수만큼 복제
        public GameObject clearUnlockBadge; // 새 장소 열림(별)
        public Button clearRetryButton;
        public Button clearShopButton;
        public Button clearHomeButton;

        LevelManager lm;

        void Start()
        {
            lm = LevelManager.Instance;

            resumeButton.onClick.AddListener(() => lm.Resume());
            pauseRestartButton.onClick.AddListener(AskRestart);
            pauseHomeButton.onClick.AddListener(AskHome);
            if (pauseCloseButton != null) pauseCloseButton.onClick.AddListener(() => lm.Resume());
            if (pauseOpenButton != null) pauseOpenButton.onClick.AddListener(() => lm.Pause());

            continueButton.onClick.AddListener(() => lm.ContinueWithoutTimer());
            timeOverRestartButton.onClick.AddListener(AskRestart);
            timeOverHomeButton.onClick.AddListener(AskHome);

            clearRetryButton.onClick.AddListener(() => lm.Restart());
            clearShopButton.onClick.AddListener(() => lm.GoShop());
            clearHomeButton.onClick.AddListener(() => lm.GoLevelSelect());

            // 새 아트: 일시정지 창 도움말 버튼, 5분 경과·완료 창 팝업 테두리, 완료 창 코인 표시
            AddHelpButton();
            UIArt.ApplyPopup(UIArt.FindBox(timeOverPanel), 1.4f);
            EnsureClearExtras();

            lm.OnStateChanged += Refresh;
            Refresh(lm.State);
        }

        // ───── 도움말 ─────
        void AddHelpButton()
        {
            var box = UIArt.FindBox(pausePanel);
            var s = HelpPopup.ButtonSprite;
            if (box == null || s == null || box.transform.Find("HelpButton") != null) return;
            var size = box.rectTransform.sizeDelta;
            var b = UIArt.NewButton(box.transform, "HelpButton", s, new Vector2(-size.x * 0.5f + 95f, size.y * 0.5f - 95f), new Vector2(110f, 110f)); // 물음표 책
            b.onClick.AddListener(HelpPopup.Open);
        }

        // ───── 완료 표시: 받은 코인 +N, 지갑 합계, 완료 순간 큰 체크 ─────
        Text clearPlusText, clearTotalText;
        RectTransform clearBurst;

        void EnsureClearExtras()
        {
            var box = UIArt.FindBox(clearPanel);
            UIArt.ApplyPopup(box, 1.4f);
            Transform parent = box != null ? box.transform : clearPanel.transform;
            var coinS = UIArt.Get("Shop/icon_coin");
            if (coinS == null) return;

            // 받은 코인: 코인 줄 아래 "+2"
            float rowY = clearCoinRow != null ? clearCoinRow.anchoredPosition.y : 40f;
            clearPlusText = UIArt.NewText(parent, "RewardPlus", "+0", 72, new Vector2(0f, rowY - 100f), new Vector2(300f, 90f),
                new Color(0.95f, 0.6f, 0.1f));
            // 지갑 합계: 오른쪽 위 코인 + 숫자
            var size = box != null ? box.rectTransform.sizeDelta : new Vector2(820f, 640f);
            var wallet = UIArt.NewRect(parent, "Wallet", new Vector2(size.x * 0.5f - 150f, size.y * 0.5f - 80f), new Vector2(200f, 80f));
            UIArt.NewImage(wallet, "Coin", coinS, new Vector2(-55f, 0f), new Vector2(70f, 70f));
            clearTotalText = UIArt.NewText(wallet, "Total", "0", 56, new Vector2(30f, 0f), new Vector2(120f, 80f), UIArt.DarkGreen, TextAnchor.MiddleLeft);

            // 완료 순간 화면 가운데 큰 체크(완료 창이 뜨기 전 연출)
            var check = UIArt.Get("Shop/icon_check");
            if (check != null)
            {
                var img = UIArt.NewImage(transform, "ClearBurst", check, Vector2.zero, new Vector2(320f, 320f));
                clearBurst = img.rectTransform;
                img.gameObject.SetActive(false);
            }
        }

        IEnumerator ClearBurstRoutine()
        {
            if (clearBurst == null) yield break;
            clearBurst.gameObject.SetActive(true);
            clearBurst.SetAsLastSibling();
            float t = 0f;
            while (lm != null && lm.State == PlayState.Clearing)
            {
                t += Time.unscaledDeltaTime * 3f;
                float k = Mathf.Clamp01(t);
                float sc = k < 0.7f ? k / 0.7f * 1.2f : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
                clearBurst.localScale = Vector3.one * sc;
                yield return null;
            }
            clearBurst.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (lm != null) lm.OnStateChanged -= Refresh;
        }

        void Update()
        {
            if (lm == null) return;

            // 도움말: H로 열기(플레이 중이면 일시정지 후), Esc로 닫기
            if (HelpPopup.IsOpen)
            {
                if (GameInput.PauseDown) HelpPopup.Close();
                return;
            }
            if (HelpPopup.HotkeyDown && (lm.State == PlayState.Playing || lm.State == PlayState.Paused))
            {
                if (lm.State == PlayState.Playing) lm.Pause();
                HelpPopup.Open();
                return;
            }

            if (!GameInput.PauseDown) return;

            if (confirm != null && confirm.IsOpen) confirm.Cancel();
            else if (lm.State == PlayState.Playing) lm.Pause();
            else if (lm.State == PlayState.Paused) lm.Resume();
        }

        void Refresh(PlayState s)
        {
            pausePanel.SetActive(s == PlayState.Paused);
            timeOverPanel.SetActive(s == PlayState.TimeOver);
            clearPanel.SetActive(s == PlayState.Cleared);
            if (pauseOpenButton != null) pauseOpenButton.gameObject.SetActive(s == PlayState.Playing);

            if (s == PlayState.Paused)
            {
                if (ShowPauseArt()) StartCoroutine(PopIn(pauseArt, 0.95f)); // 일시정지 아트
                else Select(resumeButton);
            }
            if (s == PlayState.TimeOver)
            {
                if (ShowGameOverArt()) StartCoroutine(PopIn(gameOverArt, 0.95f)); // 게임오버 아트(다시·상점·집)
                else Select(continueButton); // 아트가 없으면 예전 창: 이어하기가 먼저 선택
            }
            if (s == PlayState.Clearing) StartCoroutine(ClearBurstRoutine());
            if (s == PlayState.Cleared) StartCoroutine(FillClear());
            if (s != PlayState.Paused) HelpPopup.Close();
        }

        // ───── 일시정지 창 아트 (Art/Resources/UI/Pause, Layout.csv 1024×720) ─────
        // 판 + 위쪽 일시정지 표시 + 오른쪽 위 물음표 책(도움말) + [다시][계속][집]. 다시·집은 확인 창을 거친다.
        const float PzW = 1024f, PzH = 720f;
        RectTransform pauseArt, pauseResume;
        static Vector2 ZP(float x, float y, float w, float h) => new Vector2(x + w * 0.5f - PzW * 0.5f, PzH * 0.5f - (y + h * 0.5f));
        static Sprite Pz(string n) => UIArt.Get("Pause/" + n);

        bool ShowPauseArt()
        {
            if (pauseArt != null) { Select(pauseResume != null ? pauseResume.GetComponent<Button>() : null); return true; }
            if (Pz("Panel") == null || Pz("Header") == null || Pz("BtnResume") == null || Pz("BtnRetry") == null || Pz("BtnHome") == null) return false;

            foreach (Transform c in pausePanel.transform) c.gameObject.SetActive(false); // 예전 일시정지 창 숨김
            pauseArt = UIArt.NewRect(pausePanel.transform, "ArtPause", Vector2.zero, new Vector2(PzW, PzH));
            UIArt.NewImage(pauseArt, "Panel", Pz("Panel"), ZP(32f, 76f, 960f, 620f), new Vector2(960f, 620f), true);
            UIArt.NewImage(pauseArt, "Header", Pz("Header"), ZP(382f, 12f, 260f, 260f), new Vector2(260f, 260f));

            var help = Pz("BtnHelp");
            if (help != null)
            {
                var hb = UIArt.NewButton(pauseArt, "Help", help, ZP(832f, 12f, 168f, 168f), new Vector2(168f, 168f));
                hb.onClick.AddListener(HelpPopup.Open);
            }
            var retry = UIArt.NewButton(pauseArt, "Retry", Pz("BtnRetry"), ZP(147f, 362f, 190f, 182f), new Vector2(190f, 182f));
            retry.onClick.AddListener(AskRestart);
            var resume = UIArt.NewButton(pauseArt, "Resume", Pz("BtnResume"), ZP(380f, 342f, 264f, 222f), new Vector2(264f, 222f));
            resume.onClick.AddListener(() => lm.Resume());
            pauseResume = resume.GetComponent<RectTransform>();
            var home = UIArt.NewButton(pauseArt, "Home", Pz("BtnHome"), ZP(687f, 362f, 190f, 182f), new Vector2(190f, 182f));
            home.onClick.AddListener(AskHome);

            StartCoroutine(Breathe(pauseResume));
            Select(resume);
            return true;
        }

        IEnumerator Breathe(RectTransform rt)
        {
            while (rt != null)
            {
                rt.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(Time.unscaledTime * 3f));
                yield return null;
            }
        }

        // ───── 게임오버 창 아트 (Art/Resources/UI/GameOver/Panel·RedX·BtnRetry·BtnShop·BtnHome, 960×640) ─────
        // 5분이 지나면 게임오버: 빨간 X + [다시][상점][집]. Layout.csv(WithShop) 좌표 그대로, 버튼은 실제로 눌린다.
        const float GoW = 960f, GoH = 640f;
        RectTransform gameOverArt;
        static Vector2 GP(float x, float y, float w, float h) => new Vector2(x + w * 0.5f - GoW * 0.5f, GoH * 0.5f - (y + h * 0.5f));

        static Sprite G(string n) => UIArt.Get("GameOver/" + n);

        bool ShowGameOverArt()
        {
            if (gameOverArt != null) return true;
            var panel = G("Panel");
            if (panel == null || G("RedX") == null || G("BtnRetry") == null || G("BtnShop") == null || G("BtnHome") == null) return false;

            foreach (Transform c in timeOverPanel.transform) c.gameObject.SetActive(false); // 예전 5분 경과 창 숨김
            gameOverArt = UIArt.NewRect(timeOverPanel.transform, "ArtGameOver", Vector2.zero, new Vector2(GoW, GoH));
            UIArt.NewImage(gameOverArt, "Panel", panel, GP(0f, 132f, 960f, 508f), new Vector2(960f, 508f), true);
            var x = UIArt.NewImage(gameOverArt, "RedX", G("RedX"), GP(350f, 46f, 260f, 260f), new Vector2(260f, 260f));
            StartCoroutine(Wobble(x.rectTransform));

            var retry = UIArt.NewButton(gameOverArt, "Retry", G("BtnRetry"), GP(126f, 342f, 224f, 204f), new Vector2(224f, 204f));
            retry.onClick.AddListener(() => lm.Restart());
            var shop = UIArt.NewButton(gameOverArt, "Shop", G("BtnShop"), GP(390f, 362f, 180f, 164f), new Vector2(180f, 164f));
            shop.onClick.AddListener(() => lm.GoShop());
            var home = UIArt.NewButton(gameOverArt, "Home", G("BtnHome"), GP(632f, 362f, 180f, 164f), new Vector2(180f, 164f));
            home.onClick.AddListener(() => lm.GoLevelSelect());
            Select(retry);
            return true;
        }

        IEnumerator Wobble(RectTransform rt)
        {
            while (rt != null)
            {
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 3f) * 6f);
                yield return null;
            }
        }

        // ───── 완료 창 아트 (Art/Resources/UI/Clear/Clear_{Timed|Normal}_{1|2}.png, 960×912) ─────
        // Timed = 5분 안에 완료(꽃 메달), Normal = 이어하기로 완료(체크). 숫자 = 받은 코인 수.
        // 버튼은 그림에 그려져 있고, Layout.csv 좌표에 투명 버튼을 올린다.
        const float ClearW = 960f, ClearH = 912f;
        RectTransform clearArt;
        Image clearArtImage;

        static Vector2 CP(float x, float y, float w, float h) => new Vector2(x + w * 0.5f - ClearW * 0.5f, ClearH * 0.5f - (y + h * 0.5f));

        bool ShowClearArt()
        {
            int coins = Mathf.Clamp(lm.LastReward, 1, 2);
            var sprite = UIArt.Get("Clear/Clear_" + (lm.LastStamp ? "Timed" : "Normal") + "_" + coins);
            if (sprite == null) return false;

            if (clearArt == null)
            {
                // 기존 완료 창 내용 숨김(어두운 판만 남김)
                foreach (Transform c in clearPanel.transform) c.gameObject.SetActive(false);
                clearArt = UIArt.NewRect(clearPanel.transform, "ArtClear", Vector2.zero, new Vector2(ClearW, ClearH));
                clearArt.localScale = Vector3.one * 0.95f;
                clearArtImage = UIArt.NewImage(clearArt, "Panel", sprite, Vector2.zero, new Vector2(ClearW, ClearH), true);
                clearArtImage.preserveAspect = false;

                ArtButton("Retry", CP(148f, 615f, 180f, 164f), () => lm.Restart());
                ArtButton("Shop", CP(390f, 615f, 180f, 164f), () => lm.GoShop());
                ArtButton("Home", CP(632f, 615f, 180f, 164f), () => lm.GoLevelSelect());
            }
            clearArtImage.sprite = sprite;
            return true;
        }

        void ArtButton(string name, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var img = UIArt.NewImage(clearArt, "Btn" + name, null, pos, new Vector2(180f, 164f), true);
            img.color = new Color(1f, 1f, 1f, 0f); // 그림 위 투명 버튼
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(onClick);
        }

        IEnumerator PopIn(RectTransform rt, float baseScale)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime * 3.5f;
                float k = Mathf.Clamp01(t);
                rt.localScale = Vector3.one * baseScale * (k < 0.7f ? Mathf.Lerp(0.6f, 1.08f, k / 0.7f) : Mathf.Lerp(1.08f, 1f, (k - 0.7f) / 0.3f));
                yield return null;
            }
        }

        IEnumerator FillClear()
        {
            if (ShowClearArt())
            {
                yield return PopIn(clearArt, 0.95f);
                yield break;
            }

            if (clearStampIcon != null) clearStampIcon.gameObject.SetActive(lm.LastStamp);
            if (clearUnlockBadge != null) clearUnlockBadge.SetActive(lm.LastUnlockedLevel >= 0);
            Select(clearRetryButton);

            int total = SaveSystem.Data.coins;
            int before = total - lm.LastReward;
            if (clearPlusText != null) clearPlusText.text = "+" + lm.LastReward;
            if (clearTotalText != null) clearTotalText.text = before.ToString();

            // 코인이 하나씩 튀어나오고 지갑 숫자가 올라감
            if (clearCoinRow != null && clearCoinTemplate != null)
            {
                clearCoinTemplate.gameObject.SetActive(false);
                for (int i = 0; i < lm.LastReward; i++)
                {
                    var c = Instantiate(clearCoinTemplate, clearCoinRow);
                    c.gameObject.SetActive(true);
                    if (clearTotalText != null) clearTotalText.text = (before + i + 1).ToString();
                    float t = 0f;
                    while (t < 1f)
                    {
                        t += Time.unscaledDeltaTime * 4f;
                        float k = Mathf.Clamp01(t);
                        c.rectTransform.localScale = Vector3.one * (k < 0.7f ? k / 0.7f * 1.25f : Mathf.Lerp(1.25f, 1f, (k - 0.7f) / 0.3f));
                        yield return null;
                    }
                }
            }
        }

        void AskRestart() => confirm.Show(restartIcon, () => lm.Restart());
        void AskHome() => confirm.Show(homeIcon, () => lm.GoHome());

        static void Select(Button b)
        {
            if (b != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(b.gameObject);
        }
    }
}
